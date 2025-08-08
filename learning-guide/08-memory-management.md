# Memory Management and Garbage Collection

## Overview

Understanding .NET's memory management is crucial for building efficient applications. This guide covers garbage collection, memory allocation patterns, and optimization techniques - areas where .NET differs significantly from Java.

## .NET Memory Model

### Managed vs Unmanaged Memory

```csharp
public class MemoryBasics
{
    // Value types - stored on stack (if local) or inline in objects
    public void ValueTypeExample()
    {
        int number = 42;           // Stack allocated
        DateTime now = DateTime.Now; // Stack allocated

        // Custom value type
        Point point = new Point(10, 20); // Stack allocated
    }

    // Reference types - stored on managed heap
    public void ReferenceTypeExample()
    {
        string text = "Hello";     // Heap allocated
        List<int> numbers = new(); // Heap allocated
        Person person = new();     // Heap allocated
    }

    // Unmanaged resources
    public void UnmanagedResourceExample()
    {
        // File handle - needs manual cleanup
        using var fileStream = new FileStream("file.txt", FileMode.Open);

        // Database connection - needs manual cleanup
        using var connection = new SqlConnection("connection string");

        // Custom unmanaged resource
        using var resource = new UnmanagedResource();
    }
}

public struct Point // Value type
{
    public int X { get; set; }
    public int Y { get; set; }

    public Point(int x, int y)
    {
        X = x;
        Y = y;
    }
}

public class Person // Reference type
{
    public string Name { get; set; }
    public int Age { get; set; }
}
```

### Heap Generations

```csharp
public class GenerationExample
{
    public static void DemonstrateGenerations()
    {
        // Generation 0 - newly allocated objects
        var youngObject = new List<int>();
        Console.WriteLine($"Young object generation: {GC.GetGeneration(youngObject)}");

        // Force garbage collection
        GC.Collect();

        // Object might be promoted to generation 1
        Console.WriteLine($"After GC, generation: {GC.GetGeneration(youngObject)}");

        // Large objects (>85KB) go to Large Object Heap
        var largeArray = new byte[100_000]; // Goes to LOH
        Console.WriteLine($"Large object generation: {GC.GetGeneration(largeArray)}");

        // Memory info
        Console.WriteLine($"Gen 0 collections: {GC.CollectionCount(0)}");
        Console.WriteLine($"Gen 1 collections: {GC.CollectionCount(1)}");
        Console.WriteLine($"Gen 2 collections: {GC.CollectionCount(2)}");
        Console.WriteLine($"Total memory: {GC.GetTotalMemory(false)} bytes");
    }
}
```

## IDisposable Pattern

### Basic IDisposable Implementation

```csharp
public class BasicDisposable : IDisposable
{
    private bool _disposed = false;
    private FileStream _fileStream;
    private UnmanagedResource _unmanagedResource;

    public BasicDisposable(string filePath)
    {
        _fileStream = new FileStream(filePath, FileMode.Open);
        _unmanagedResource = new UnmanagedResource();
    }

    // Public Dispose method
    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this); // Don't call finalizer
    }

    // Protected virtual Dispose method
    protected virtual void Dispose(bool disposing)
    {
        if (!_disposed)
        {
            if (disposing)
            {
                // Dispose managed resources
                _fileStream?.Dispose();
            }

            // Dispose unmanaged resources
            _unmanagedResource?.Dispose();

            _disposed = true;
        }
    }

    // Finalizer (destructor) - only if you have unmanaged resources
    ~BasicDisposable()
    {
        Dispose(disposing: false);
    }

    // Helper method to check if disposed
    protected void ThrowIfDisposed()
    {
        if (_disposed)
            throw new ObjectDisposedException(GetType().Name);
    }

    public void DoSomething()
    {
        ThrowIfDisposed();
        // Use resources...
    }
}
```

### Modern IDisposable with IAsyncDisposable

```csharp
public class ModernDisposable : IDisposable, IAsyncDisposable
{
    private readonly Stream _stream;
    private readonly Timer _timer;
    private bool _disposed;

    public ModernDisposable(Stream stream)
    {
        _stream = stream;
        _timer = new Timer(OnTimer, null, TimeSpan.Zero, TimeSpan.FromSeconds(1));
    }

    // Synchronous dispose
    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }

    // Asynchronous dispose
    public async ValueTask DisposeAsync()
    {
        await DisposeAsyncCore().ConfigureAwait(false);
        Dispose(disposing: false);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (!_disposed && disposing)
        {
            _timer?.Dispose();
            _stream?.Dispose();
            _disposed = true;
        }
    }

    protected virtual async ValueTask DisposeAsyncCore()
    {
        if (_stream != null)
        {
            await _stream.DisposeAsync().ConfigureAwait(false);
        }

        _timer?.Dispose();
        _disposed = true;
    }

    private void OnTimer(object state)
    {
        // Timer callback
    }
}
```

## Memory Optimization Techniques

### Object Pooling

```csharp
using Microsoft.Extensions.ObjectPool;

// Custom object pool
public class StringBuilderPool
{
    private readonly ConcurrentQueue<StringBuilder> _pool = new();
    private readonly int _maxPoolSize;

    public StringBuilderPool(int maxPoolSize = 10)
    {
        _maxPoolSize = maxPoolSize;
    }

    public StringBuilder Get()
    {
        if (_pool.TryDequeue(out StringBuilder sb))
        {
            return sb;
        }

        return new StringBuilder();
    }

    public void Return(StringBuilder sb)
    {
        if (_pool.Count < _maxPoolSize)
        {
            sb.Clear(); // Reset state
            _pool.Enqueue(sb);
        }
    }
}

// Using Microsoft.Extensions.ObjectPool
public class PoolingExample
{
    private readonly ObjectPool<StringBuilder> _stringBuilderPool;

    public PoolingExample(ObjectPool<StringBuilder> stringBuilderPool)
    {
        _stringBuilderPool = stringBuilderPool;
    }

    public string ProcessData(IEnumerable<string> items)
    {
        var sb = _stringBuilderPool.Get();
        try
        {
            foreach (var item in items)
            {
                sb.AppendLine(item.ToUpper());
            }

            return sb.ToString();
        }
        finally
        {
            _stringBuilderPool.Return(sb);
        }
    }
}

// DI Configuration
public void ConfigureServices(IServiceCollection services)
{
    services.AddSingleton<ObjectPoolProvider, DefaultObjectPoolProvider>();
    services.AddSingleton(serviceProvider =>
    {
        var provider = serviceProvider.GetService<ObjectPoolProvider>();
        return provider.Create(new StringBuilderPooledObjectPolicy());
    });
}
```

### ArrayPool Usage

```csharp
using System.Buffers;

public class ArrayPoolExample
{
    public void ProcessLargeData()
    {
        const int bufferSize = 4096;

        // Rent array from pool
        byte[] buffer = ArrayPool<byte>.Shared.Rent(bufferSize);

        try
        {
            // Use the buffer
            ProcessBuffer(buffer.AsSpan(0, bufferSize));
        }
        finally
        {
            // Return to pool
            ArrayPool<byte>.Shared.Return(buffer, clearArray: true);
        }
    }

    // Using Span<T> for stack-allocated arrays
    public void UseStackAllocation()
    {
        Span<int> numbers = stackalloc int[100]; // Stack allocated

        for (int i = 0; i < numbers.Length; i++)
        {
            numbers[i] = i * i;
        }

        ProcessNumbers(numbers);
    }

    // Memory<T> for async scenarios
    public async Task ProcessDataAsync(ReadOnlyMemory<byte> data)
    {
        // Memory<T> can be passed to async methods
        await WriteDataAsync(data);
    }

    private void ProcessBuffer(Span<byte> buffer)
    {
        // Process buffer data
        for (int i = 0; i < buffer.Length; i++)
        {
            buffer[i] = (byte)(buffer[i] ^ 0xFF);
        }
    }

    private void ProcessNumbers(ReadOnlySpan<int> numbers)
    {
        int sum = 0;
        foreach (int number in numbers)
        {
            sum += number;
        }
        Console.WriteLine($"Sum: {sum}");
    }

    private async Task WriteDataAsync(ReadOnlyMemory<byte> data)
    {
        using var stream = new MemoryStream();
        await stream.WriteAsync(data);
    }
}
```

### String Optimization

```csharp
public class StringOptimization
{
    // ❌ Inefficient string concatenation
    public string BadStringConcatenation(IEnumerable<string> items)
    {
        string result = "";
        foreach (string item in items)
        {
            result += item + ", "; // Creates new string each time
        }
        return result;
    }

    // ✅ Efficient string building
    public string GoodStringBuilding(IEnumerable<string> items)
    {
        var sb = new StringBuilder();
        foreach (string item in items)
        {
            sb.Append(item).Append(", ");
        }
        return sb.ToString();
    }

    // ✅ Even better with string.Join
    public string BestStringJoining(IEnumerable<string> items)
    {
        return string.Join(", ", items);
    }

    // String interning
    public void StringInterning()
    {
        string str1 = "Hello World";
        string str2 = "Hello World";

        // These reference the same string in memory
        bool sameReference = ReferenceEquals(str1, str2); // True

        // Explicit interning
        string str3 = new string("Hello World".ToCharArray());
        string interned = string.Intern(str3);

        bool sameAfterInterning = ReferenceEquals(str1, interned); // True
    }

    // ReadOnlySpan<char> for string slicing
    public void StringSlicing(string input)
    {
        ReadOnlySpan<char> span = input.AsSpan();

        // No allocation for substring
        ReadOnlySpan<char> firstPart = span[0..5];
        ReadOnlySpan<char> lastPart = span[^5..];

        // Convert back to string only when needed
        string result = firstPart.ToString();
    }
}
```

## Memory Diagnostics

### Measuring Memory Usage

```csharp
public class MemoryDiagnostics
{
    public void MeasureMemoryUsage()
    {
        // Get current memory usage
        long memoryBefore = GC.GetTotalMemory(forceFullCollection: false);

        // Allocate objects
        var objects = new List<LargeObject>();
        for (int i = 0; i < 1000; i++)
        {
            objects.Add(new LargeObject());
        }

        long memoryAfter = GC.GetTotalMemory(forceFullCollection: false);
        long allocated = memoryAfter - memoryBefore;

        Console.WriteLine($"Memory allocated: {allocated} bytes");

        // Force collection and measure
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        long memoryAfterGC = GC.GetTotalMemory(forceFullCollection: false);
        Console.WriteLine($"Memory after GC: {memoryAfterGC} bytes");

        // Clear references
        objects.Clear();
        objects = null;

        GC.Collect();
        long memoryFinal = GC.GetTotalMemory(forceFullCollection: true);
        Console.WriteLine($"Memory final: {memoryFinal} bytes");
    }

    public void MonitorGCNotifications()
    {
        // Register for GC notifications
        GC.RegisterForFullGCNotification(10, 10);

        Task.Run(() =>
        {
            while (true)
            {
                GCNotificationStatus status = GC.WaitForFullGCApproach();
                if (status == GCNotificationStatus.Succeeded)
                {
                    Console.WriteLine("Full GC is approaching");
                    // Perform cleanup if needed
                }

                status = GC.WaitForFullGCComplete();
                if (status == GCNotificationStatus.Succeeded)
                {
                    Console.WriteLine("Full GC completed");
                }
            }
        });
    }
}

public class LargeObject
{
    private readonly byte[] _data = new byte[1024]; // 1KB per object
}
```

### Memory Profiling

```csharp
public class MemoryLeakDetection
{
    private static readonly List<WeakReference> _weakReferences = new();
    private static readonly List<object> _strongReferences = new(); // This will cause leaks

    public static void CreateObjects()
    {
        for (int i = 0; i < 1000; i++)
        {
            var obj = new ExpensiveObject(i);

            // Track with weak reference (won't prevent GC)
            _weakReferences.Add(new WeakReference(obj));

            // This would cause a memory leak:
            // _strongReferences.Add(obj);
        }
    }

    public static void CheckLeaks()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        int aliveObjects = _weakReferences.Count(wr => wr.IsAlive);
        Console.WriteLine($"Objects still alive: {aliveObjects}");

        // Clean up dead references
        _weakReferences.RemoveAll(wr => !wr.IsAlive);
    }
}

public class ExpensiveObject
{
    private readonly int _id;
    private readonly byte[] _data;

    public ExpensiveObject(int id)
    {
        _id = id;
        _data = new byte[10_000]; // 10KB
    }

    ~ExpensiveObject()
    {
        Console.WriteLine($"Finalizing object {_id}");
    }
}
```

## Advanced Memory Techniques

### Unsafe Code and Pointers

```csharp
public unsafe class UnsafeExample
{
    // Unsafe method with pointers
    public static void UnsafeArrayProcessing()
    {
        int[] array = new int[1000];

        // Fill array
        for (int i = 0; i < array.Length; i++)
        {
            array[i] = i;
        }

        // Use fixed to pin memory
        fixed (int* ptr = array)
        {
            // Direct memory access
            for (int i = 0; i < array.Length; i++)
            {
                *(ptr + i) *= 2; // Double each value
            }
        }
    }

    // Stackalloc for stack allocation
    public static void StackAllocExample()
    {
        const int size = 100;

        // Allocate on stack
        int* numbers = stackalloc int[size];

        // Initialize
        for (int i = 0; i < size; i++)
        {
            numbers[i] = i * i;
        }

        // Use the data
        long sum = 0;
        for (int i = 0; i < size; i++)
        {
            sum += numbers[i];
        }

        Console.WriteLine($"Sum: {sum}");
    }
}
```

### Custom Memory Management

```csharp
public class MemoryManager<T> : MemoryManager<T>
{
    private readonly T[] _array;
    private readonly int _start;
    private readonly int _length;

    public MemoryManager(T[] array, int start, int length)
    {
        _array = array;
        _start = start;
        _length = length;
    }

    public override Span<T> GetSpan()
    {
        return new Span<T>(_array, _start, _length);
    }

    public override MemoryHandle Pin(int elementIndex = 0)
    {
        if (elementIndex < 0 || elementIndex >= _length)
            throw new ArgumentOutOfRangeException(nameof(elementIndex));

        // Pin the array
        var handle = GCHandle.Alloc(_array, GCHandleType.Pinned);

        unsafe
        {
            void* pointer = Unsafe.Add<T>((void*)handle.AddrOfPinnedObject(), _start + elementIndex);
            return new MemoryHandle(pointer, handle);
        }
    }

    public override void Unpin()
    {
        // Handle is automatically freed when MemoryHandle is disposed
    }

    protected override void Dispose(bool disposing)
    {
        // Cleanup if needed
    }
}
```

## Performance Best Practices

### Avoiding Common Pitfalls

```csharp
public class PerformanceBestPractices
{
    // ❌ Boxing value types
    public void AvoidBoxing()
    {
        List<object> objects = new();

        // Boxing - avoid this
        int number = 42;
        objects.Add(number); // Boxing occurs here

        // Better - use generic collections
        List<int> numbers = new();
        numbers.Add(number); // No boxing
    }

    // ❌ Excessive allocations in loops
    public void AvoidAllocationsInLoops()
    {
        // Bad - creates new list each iteration
        for (int i = 0; i < 1000; i++)
        {
            var tempList = new List<int>(); // Allocation
            tempList.Add(i);
            ProcessList(tempList);
        }

        // Better - reuse list
        var reusableList = new List<int>();
        for (int i = 0; i < 1000; i++)
        {
            reusableList.Clear();
            reusableList.Add(i);
            ProcessList(reusableList);
        }
    }

    // ✅ Struct optimization
    public readonly struct OptimizedPoint : IEquatable<OptimizedPoint>
    {
        public readonly double X;
        public readonly double Y;

        public OptimizedPoint(double x, double y)
        {
            X = x;
            Y = y;
        }

        public bool Equals(OptimizedPoint other)
        {
            return X.Equals(other.X) && Y.Equals(other.Y);
        }

        public override bool Equals(object obj)
        {
            return obj is OptimizedPoint other && Equals(other);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(X, Y);
        }
    }

    private void ProcessList(List<int> list)
    {
        // Process the list
    }
}
```

### Memory-Efficient Collections

```csharp
public class EfficientCollections
{
    // Use appropriate collection sizes
    public void ChooseRightCollections()
    {
        // Pre-size collections when possible
        var knownSizeList = new List<int>(1000); // Avoids resizing

        // Use HashSet for unique items
        var uniqueItems = new HashSet<string>();

        // Use Dictionary for key-value lookups
        var lookupTable = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        // Use concurrent collections for thread-safety
        var concurrentData = new ConcurrentDictionary<string, int>();

        // Use ReadOnlyCollection for immutable data
        var readOnlyData = new ReadOnlyCollection<int>(new[] { 1, 2, 3, 4, 5 });
    }

    // Custom struct-based collection
    public struct LightweightList<T> where T : struct
    {
        private T[] _items;
        private int _count;

        public LightweightList(int capacity)
        {
            _items = new T[capacity];
            _count = 0;
        }

        public void Add(T item)
        {
            if (_count >= _items.Length)
            {
                Array.Resize(ref _items, _items.Length * 2);
            }

            _items[_count++] = item;
        }

        public readonly T this[int index] => _items[index];
        public readonly int Count => _count;

        public readonly Span<T> AsSpan() => _items.AsSpan(0, _count);
    }
}
```

## Comparison with Java

| Java                 | C#                     | Notes                            |
| -------------------- | ---------------------- | -------------------------------- |
| `finalize()`         | `~Destructor()`        | Finalizers (avoid when possible) |
| `WeakReference`      | `WeakReference`        | Similar concept                  |
| `try-with-resources` | `using` statement      | Automatic disposal               |
| `DirectByteBuffer`   | `Span<T>`, `Memory<T>` | Low-level memory access          |
| `System.gc()`        | `GC.Collect()`         | Force garbage collection         |
| `OutOfMemoryError`   | `OutOfMemoryException` | Memory exhaustion                |

## Key Takeaways

1. **Use `using` statements**: Automatic resource disposal
2. **Prefer value types**: For small, immutable data
3. **Implement IDisposable**: For classes with unmanaged resources
4. **Use object pooling**: For frequently allocated objects
5. **Leverage Span<T>**: For high-performance scenarios
6. **Avoid finalizers**: Unless absolutely necessary
7. **Monitor memory usage**: Use profilers and diagnostics
8. **Size collections appropriately**: Avoid unnecessary resizing

## Next Steps

Continue to [.NET Framework vs .NET Core vs .NET 5+](09-dotnet-versions.md) to understand the evolution and differences in the .NET ecosystem.
