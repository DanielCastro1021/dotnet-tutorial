# Performance and Diagnostics

## Overview

Performance optimization and diagnostics are crucial for building efficient .NET applications. This guide covers profiling tools, performance monitoring, memory management, and optimization techniques specific to .NET applications.

## Performance Profiling Tools

### dotnet-trace and dotnet-counters

```bash
# Install global tools
dotnet tool install --global dotnet-trace
dotnet tool install --global dotnet-counters
dotnet tool install --global dotnet-dump
dotnet tool install --global dotnet-gcdump

# Monitor real-time performance counters
dotnet-counters monitor --process-id 1234
dotnet-counters monitor -n "MyApplication"

# Collect specific counters
dotnet-counters monitor --counters System.Runtime,Microsoft.AspNetCore.Hosting --process-id 1234

# Collect performance traces
dotnet-trace collect --process-id 1234 --duration 00:01:00
dotnet-trace collect -n "MyApplication" --providers Microsoft-Extensions-Logging

# Collect garbage collection dumps
dotnet-gcdump collect --process-id 1234
```

### Application Performance Monitoring

```csharp
// Program.cs - Add performance monitoring
using System.Diagnostics;
using System.Diagnostics.Metrics;

var builder = WebApplication.CreateBuilder(args);

// Add application insights or other monitoring
builder.Services.AddApplicationInsightsTelemetry();

// Configure custom metrics
builder.Services.AddSingleton<ApplicationMetrics>();
builder.Services.AddSingleton<PerformanceTracker>();

var app = builder.Build();

// Configure custom performance middleware
app.UseMiddleware<PerformanceMiddleware>();

// Custom metrics service
public class ApplicationMetrics
{
    private readonly Meter _meter;
    private readonly Counter<long> _requestCounter;
    private readonly Histogram<double> _requestDuration;
    private readonly Gauge<int> _activeConnections;

    public ApplicationMetrics()
    {
        _meter = new Meter("MyApplication.Metrics", "1.0.0");
        _requestCounter = _meter.CreateCounter<long>("requests_total", "Total number of requests");
        _requestDuration = _meter.CreateHistogram<double>("request_duration_ms", "Request duration in milliseconds");
        _activeConnections = _meter.CreateGauge<int>("active_connections", "Number of active connections");
    }

    public void IncrementRequestCount(string method, string endpoint, int statusCode)
    {
        _requestCounter.Add(1, new KeyValuePair<string, object?>("method", method),
                               new KeyValuePair<string, object?>("endpoint", endpoint),
                               new KeyValuePair<string, object?>("status_code", statusCode));
    }

    public void RecordRequestDuration(double durationMs, string method, string endpoint)
    {
        _requestDuration.Record(durationMs, new KeyValuePair<string, object?>("method", method),
                                           new KeyValuePair<string, object?>("endpoint", endpoint));
    }

    public void SetActiveConnections(int count)
    {
        _activeConnections.Record(count);
    }
}

// Performance tracking middleware
public class PerformanceMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ApplicationMetrics _metrics;
    private readonly ILogger<PerformanceMiddleware> _logger;

    public PerformanceMiddleware(RequestDelegate next, ApplicationMetrics metrics, ILogger<PerformanceMiddleware> logger)
    {
        _next = next;
        _metrics = metrics;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var stopwatch = Stopwatch.StartNew();
        var method = context.Request.Method;
        var path = context.Request.Path.Value ?? "";

        try
        {
            await _next(context);
        }
        finally
        {
            stopwatch.Stop();
            var statusCode = context.Response.StatusCode;
            var duration = stopwatch.Elapsed.TotalMilliseconds;

            // Record metrics
            _metrics.IncrementRequestCount(method, path, statusCode);
            _metrics.RecordRequestDuration(duration, method, path);

            // Log slow requests
            if (duration > 1000) // Log requests taking more than 1 second
            {
                _logger.LogWarning("Slow request detected: {Method} {Path} took {Duration}ms",
                                 method, path, duration);
            }
        }
    }
}

// Performance tracker service
public class PerformanceTracker
{
    private readonly ILogger<PerformanceTracker> _logger;
    private readonly ConcurrentDictionary<string, PerformanceStats> _stats = new();

    public PerformanceTracker(ILogger<PerformanceTracker> logger)
    {
        _logger = logger;
    }

    public IDisposable TrackOperation(string operationName)
    {
        return new OperationTracker(_stats, operationName, _logger);
    }

    public PerformanceStats GetStats(string operationName)
    {
        return _stats.GetValueOrDefault(operationName, new PerformanceStats());
    }

    public Dictionary<string, PerformanceStats> GetAllStats()
    {
        return new Dictionary<string, PerformanceStats>(_stats);
    }
}

public class OperationTracker : IDisposable
{
    private readonly ConcurrentDictionary<string, PerformanceStats> _stats;
    private readonly string _operationName;
    private readonly ILogger _logger;
    private readonly Stopwatch _stopwatch;
    private readonly long _initialMemory;

    public OperationTracker(ConcurrentDictionary<string, PerformanceStats> stats, string operationName, ILogger logger)
    {
        _stats = stats;
        _operationName = operationName;
        _logger = logger;
        _stopwatch = Stopwatch.StartNew();
        _initialMemory = GC.GetTotalMemory(false);
    }

    public void Dispose()
    {
        _stopwatch.Stop();
        var finalMemory = GC.GetTotalMemory(false);
        var memoryUsed = finalMemory - _initialMemory;

        _stats.AddOrUpdate(_operationName,
            new PerformanceStats(_stopwatch.ElapsedMilliseconds, memoryUsed),
            (key, existing) => existing.AddSample(_stopwatch.ElapsedMilliseconds, memoryUsed));

        if (_stopwatch.ElapsedMilliseconds > 100) // Log operations taking more than 100ms
        {
            _logger.LogDebug("Operation {OperationName} completed in {Duration}ms, Memory: {Memory} bytes",
                           _operationName, _stopwatch.ElapsedMilliseconds, memoryUsed);
        }
    }
}

public class PerformanceStats
{
    private readonly object _lock = new object();
    private long _totalDuration;
    private long _totalMemory;
    private long _count;
    private long _minDuration = long.MaxValue;
    private long _maxDuration = long.MinValue;

    public PerformanceStats(long duration = 0, long memory = 0)
    {
        if (duration > 0)
        {
            AddSample(duration, memory);
        }
    }

    public PerformanceStats AddSample(long duration, long memory)
    {
        lock (_lock)
        {
            _totalDuration += duration;
            _totalMemory += memory;
            _count++;
            _minDuration = Math.Min(_minDuration, duration);
            _maxDuration = Math.Max(_maxDuration, duration);
        }
        return this;
    }

    public long Count => _count;
    public double AverageDuration => _count > 0 ? (double)_totalDuration / _count : 0;
    public double AverageMemory => _count > 0 ? (double)_totalMemory / _count : 0;
    public long MinDuration => _minDuration == long.MaxValue ? 0 : _minDuration;
    public long MaxDuration => _maxDuration == long.MinValue ? 0 : _maxDuration;
    public long TotalDuration => _totalDuration;
    public long TotalMemory => _totalMemory;
}

// Usage in services
public class ProductService
{
    private readonly PerformanceTracker _performanceTracker;
    private readonly IProductRepository _repository;

    public ProductService(PerformanceTracker performanceTracker, IProductRepository repository)
    {
        _performanceTracker = performanceTracker;
        _repository = repository;
    }

    public async Task<IEnumerable<Product>> GetProductsAsync()
    {
        using var tracker = _performanceTracker.TrackOperation("GetProducts");
        return await _repository.GetAllAsync();
    }

    public async Task<Product> CreateProductAsync(CreateProductDto dto)
    {
        using var tracker = _performanceTracker.TrackOperation("CreateProduct");
        // Implementation
        return await _repository.CreateAsync(new Product());
    }
}
```

## Memory Management and Optimization

### Memory Profiling and Analysis

```csharp
// Memory diagnostic tools and helpers
public static class MemoryDiagnostics
{
    public static void PrintMemoryUsage(string operation)
    {
        var totalMemory = GC.GetTotalMemory(false);
        var gen0Collections = GC.CollectionCount(0);
        var gen1Collections = GC.CollectionCount(1);
        var gen2Collections = GC.CollectionCount(2);

        Console.WriteLine($"[{operation}] Memory: {totalMemory:N0} bytes, " +
                         $"GC Gen0: {gen0Collections}, Gen1: {gen1Collections}, Gen2: {gen2Collections}");
    }

    public static void ForceGarbageCollection()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
    }

    public static MemorySnapshot TakeSnapshot()
    {
        return new MemorySnapshot
        {
            TotalMemory = GC.GetTotalMemory(false),
            Gen0Collections = GC.CollectionCount(0),
            Gen1Collections = GC.CollectionCount(1),
            Gen2Collections = GC.CollectionCount(2),
            Timestamp = DateTime.UtcNow
        };
    }
}

public class MemorySnapshot
{
    public long TotalMemory { get; set; }
    public int Gen0Collections { get; set; }
    public int Gen1Collections { get; set; }
    public int Gen2Collections { get; set; }
    public DateTime Timestamp { get; set; }

    public MemorySnapshot Diff(MemorySnapshot previous)
    {
        return new MemorySnapshot
        {
            TotalMemory = TotalMemory - previous.TotalMemory,
            Gen0Collections = Gen0Collections - previous.Gen0Collections,
            Gen1Collections = Gen1Collections - previous.Gen1Collections,
            Gen2Collections = Gen2Collections - previous.Gen2Collections,
            Timestamp = Timestamp
        };
    }

    public override string ToString()
    {
        return $"Memory: {TotalMemory:N0} bytes, GC: Gen0={Gen0Collections}, Gen1={Gen1Collections}, Gen2={Gen2Collections}";
    }
}

// Object pooling for frequently allocated objects
public class ObjectPool<T> where T : class, new()
{
    private readonly ConcurrentQueue<T> _objects = new();
    private readonly Func<T> _objectGenerator;
    private readonly Action<T>? _resetAction;
    private int _objectCount;
    private readonly int _maxSize;

    public ObjectPool(int maxSize = 100, Func<T>? objectGenerator = null, Action<T>? resetAction = null)
    {
        _maxSize = maxSize;
        _objectGenerator = objectGenerator ?? (() => new T());
        _resetAction = resetAction;
    }

    public T Get()
    {
        if (_objects.TryDequeue(out var item))
        {
            Interlocked.Decrement(ref _objectCount);
            return item;
        }

        return _objectGenerator();
    }

    public void Return(T item)
    {
        if (_objectCount < _maxSize)
        {
            _resetAction?.Invoke(item);
            _objects.Enqueue(item);
            Interlocked.Increment(ref _objectCount);
        }
    }
}

// Usage example
public class StringBuilderPool
{
    private static readonly ObjectPool<StringBuilder> Pool = new(
        maxSize: 50,
        objectGenerator: () => new StringBuilder(256),
        resetAction: sb => sb.Clear()
    );

    public static StringBuilder Get() => Pool.Get();
    public static void Return(StringBuilder sb) => Pool.Return(sb);
}

public class EfficientStringProcessor
{
    public string ProcessStrings(IEnumerable<string> strings)
    {
        var sb = StringBuilderPool.Get();
        try
        {
            foreach (var str in strings)
            {
                sb.AppendLine(str.ToUpper());
            }
            return sb.ToString();
        }
        finally
        {
            StringBuilderPool.Return(sb);
        }
    }
}

// Memory-efficient data processing
public class LargeDataProcessor
{
    public async Task ProcessLargeFileAsync(string filePath)
    {
        // Use streaming instead of loading entire file into memory
        using var fileStream = File.OpenRead(filePath);
        using var reader = new StreamReader(fileStream, bufferSize: 8192);

        var buffer = new char[4096];
        int bytesRead;

        while ((bytesRead = await reader.ReadAsync(buffer, 0, buffer.Length)) > 0)
        {
            // Process chunk
            var chunk = new string(buffer, 0, bytesRead);
            await ProcessChunkAsync(chunk);
        }
    }

    public async IAsyncEnumerable<T> ProcessDataStreamAsync<T>(IAsyncEnumerable<T> data)
    {
        await foreach (var item in data)
        {
            // Process one item at a time without loading all into memory
            var processedItem = await ProcessItemAsync(item);
            yield return processedItem;
        }
    }

    private async Task ProcessChunkAsync(string chunk)
    {
        // Simulate processing
        await Task.Delay(1);
    }

    private async Task<T> ProcessItemAsync<T>(T item)
    {
        // Simulate processing
        await Task.Delay(1);
        return item;
    }
}
```

### Span<T> and Memory<T> for High Performance

```csharp
// High-performance string operations using Span<T>
public static class HighPerformanceStringOperations
{
    public static int CountVowels(ReadOnlySpan<char> text)
    {
        var vowels = "aeiouAEIOU".AsSpan();
        int count = 0;

        foreach (var character in text)
        {
            if (vowels.Contains(character))
            {
                count++;
            }
        }

        return count;
    }

    public static void ReverseString(Span<char> text)
    {
        int left = 0;
        int right = text.Length - 1;

        while (left < right)
        {
            (text[left], text[right]) = (text[right], text[left]);
            left++;
            right--;
        }
    }

    public static bool TryParseCustomFormat(ReadOnlySpan<char> input, out int result)
    {
        result = 0;

        if (input.Length < 3 || !input.StartsWith("N:"))
        {
            return false;
        }

        var numberPart = input.Slice(2);
        return int.TryParse(numberPart, out result);
    }

    public static void SplitAndProcess(ReadOnlySpan<char> text, char delimiter, Action<ReadOnlySpan<char>> processor)
    {
        int start = 0;
        int delimiterIndex;

        while ((delimiterIndex = text.Slice(start).IndexOf(delimiter)) >= 0)
        {
            delimiterIndex += start;
            var segment = text.Slice(start, delimiterIndex - start);
            processor(segment);
            start = delimiterIndex + 1;
        }

        // Process the last segment
        if (start < text.Length)
        {
            processor(text.Slice(start));
        }
    }
}

// Memory-efficient buffer management
public class BufferManager
{
    private readonly ArrayPool<byte> _arrayPool;

    public BufferManager()
    {
        _arrayPool = ArrayPool<byte>.Shared;
    }

    public async Task<byte[]> ProcessDataAsync(Stream inputStream)
    {
        var buffer = _arrayPool.Rent(8192);

        try
        {
            using var outputStream = new MemoryStream();
            int bytesRead;

            while ((bytesRead = await inputStream.ReadAsync(buffer.AsMemory(0, buffer.Length))) > 0)
            {
                // Process the data in the buffer
                var processedData = ProcessBuffer(buffer.AsSpan(0, bytesRead));
                await outputStream.WriteAsync(processedData);
            }

            return outputStream.ToArray();
        }
        finally
        {
            _arrayPool.Return(buffer);
        }
    }

    private byte[] ProcessBuffer(ReadOnlySpan<byte> buffer)
    {
        // Example: simple transformation
        var result = new byte[buffer.Length];
        for (int i = 0; i < buffer.Length; i++)
        {
            result[i] = (byte)(buffer[i] ^ 0xFF); // XOR transformation
        }
        return result;
    }
}

// Vectorized operations for performance
public static class VectorizedOperations
{
    public static void AddArrays(ReadOnlySpan<float> left, ReadOnlySpan<float> right, Span<float> result)
    {
        if (left.Length != right.Length || left.Length != result.Length)
        {
            throw new ArgumentException("Arrays must have the same length");
        }

        if (Vector.IsHardwareAccelerated && left.Length >= Vector<float>.Count)
        {
            // Use vectorized operations for better performance
            var vectorSize = Vector<float>.Count;
            int i = 0;

            for (; i <= left.Length - vectorSize; i += vectorSize)
            {
                var leftVector = new Vector<float>(left.Slice(i, vectorSize));
                var rightVector = new Vector<float>(right.Slice(i, vectorSize));
                var resultVector = leftVector + rightVector;
                resultVector.CopyTo(result.Slice(i, vectorSize));
            }

            // Handle remaining elements
            for (; i < left.Length; i++)
            {
                result[i] = left[i] + right[i];
            }
        }
        else
        {
            // Fallback to scalar operations
            for (int i = 0; i < left.Length; i++)
            {
                result[i] = left[i] + right[i];
            }
        }
    }

    public static float DotProduct(ReadOnlySpan<float> left, ReadOnlySpan<float> right)
    {
        if (left.Length != right.Length)
        {
            throw new ArgumentException("Arrays must have the same length");
        }

        if (Vector.IsHardwareAccelerated && left.Length >= Vector<float>.Count)
        {
            var vectorSize = Vector<float>.Count;
            var sum = Vector<float>.Zero;
            int i = 0;

            for (; i <= left.Length - vectorSize; i += vectorSize)
            {
                var leftVector = new Vector<float>(left.Slice(i, vectorSize));
                var rightVector = new Vector<float>(right.Slice(i, vectorSize));
                sum += leftVector * rightVector;
            }

            float result = Vector.Dot(sum, Vector<float>.One);

            // Handle remaining elements
            for (; i < left.Length; i++)
            {
                result += left[i] * right[i];
            }

            return result;
        }
        else
        {
            float result = 0;
            for (int i = 0; i < left.Length; i++)
            {
                result += left[i] * right[i];
            }
            return result;
        }
    }
}
```

## Database Performance Optimization

### Query Optimization and Caching

```csharp
// Optimized data access patterns
public class OptimizedProductService
{
    private readonly ApplicationDbContext _context;
    private readonly IMemoryCache _cache;
    private readonly ILogger<OptimizedProductService> _logger;

    public OptimizedProductService(ApplicationDbContext context, IMemoryCache cache, ILogger<OptimizedProductService> logger)
    {
        _context = context;
        _cache = cache;
        _logger = logger;
    }

    public async Task<IEnumerable<Product>> GetProductsAsync(ProductQueryOptions options)
    {
        var cacheKey = GenerateCacheKey(options);

        if (_cache.TryGetValue(cacheKey, out IEnumerable<Product> cachedProducts))
        {
            _logger.LogDebug("Products retrieved from cache with key: {CacheKey}", cacheKey);
            return cachedProducts;
        }

        using var activity = _logger.BeginScope("GetProducts");
        var stopwatch = Stopwatch.StartNew();

        var query = _context.Products.AsNoTracking();

        // Apply filters efficiently
        if (options.CategoryId.HasValue)
        {
            query = query.Where(p => p.CategoryId == options.CategoryId.Value);
        }

        if (!string.IsNullOrWhiteSpace(options.SearchTerm))
        {
            query = query.Where(p => EF.Functions.Contains(p.Name, options.SearchTerm) ||
                                   EF.Functions.Contains(p.Description, options.SearchTerm));
        }

        if (options.MinPrice.HasValue)
        {
            query = query.Where(p => p.Price >= options.MinPrice.Value);
        }

        if (options.MaxPrice.HasValue)
        {
            query = query.Where(p => p.Price <= options.MaxPrice.Value);
        }

        if (options.IsActive.HasValue)
        {
            query = query.Where(p => p.IsActive == options.IsActive.Value);
        }

        // Apply sorting
        query = options.SortBy?.ToLower() switch
        {
            "name" => options.SortDesc ? query.OrderByDescending(p => p.Name) : query.OrderBy(p => p.Name),
            "price" => options.SortDesc ? query.OrderByDescending(p => p.Price) : query.OrderBy(p => p.Price),
            "created" => options.SortDesc ? query.OrderByDescending(p => p.CreatedAt) : query.OrderBy(p => p.CreatedAt),
            _ => query.OrderBy(p => p.Id)
        };

        // Apply pagination
        if (options.Skip > 0)
        {
            query = query.Skip(options.Skip);
        }

        if (options.Take > 0)
        {
            query = query.Take(options.Take);
        }

        // Include related data efficiently
        if (options.IncludeCategory)
        {
            query = query.Include(p => p.Category);
        }

        var products = await query.ToListAsync();

        stopwatch.Stop();
        _logger.LogInformation("Query executed in {Duration}ms, returned {Count} products",
                             stopwatch.ElapsedMilliseconds, products.Count);

        // Cache the results
        var cacheOptions = new MemoryCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(15),
            SlidingExpiration = TimeSpan.FromMinutes(5),
            Priority = CacheItemPriority.Normal
        };

        _cache.Set(cacheKey, products, cacheOptions);

        return products;
    }

    public async Task<ProductStatistics> GetProductStatisticsAsync()
    {
        const string cacheKey = "product_statistics";

        if (_cache.TryGetValue(cacheKey, out ProductStatistics cachedStats))
        {
            return cachedStats;
        }

        // Use efficient aggregation query
        var stats = await _context.Products
            .Where(p => p.IsActive)
            .GroupBy(p => 1) // Group all products together
            .Select(g => new ProductStatistics
            {
                TotalCount = g.Count(),
                AveragePrice = g.Average(p => p.Price),
                MinPrice = g.Min(p => p.Price),
                MaxPrice = g.Max(p => p.Price),
                TotalValue = g.Sum(p => p.Price)
            })
            .FirstOrDefaultAsync() ?? new ProductStatistics();

        _cache.Set(cacheKey, stats, TimeSpan.FromHours(1));

        return stats;
    }

    public async Task<IEnumerable<Product>> GetProductsBatchAsync(IEnumerable<int> productIds)
    {
        var ids = productIds.ToList();

        if (!ids.Any())
        {
            return Enumerable.Empty<Product>();
        }

        // Use efficient batch loading
        return await _context.Products
            .AsNoTracking()
            .Where(p => ids.Contains(p.Id))
            .ToListAsync();
    }

    private string GenerateCacheKey(ProductQueryOptions options)
    {
        var keyBuilder = new StringBuilder("products");

        if (options.CategoryId.HasValue)
            keyBuilder.Append($"_cat{options.CategoryId}");

        if (!string.IsNullOrWhiteSpace(options.SearchTerm))
            keyBuilder.Append($"_search{options.SearchTerm.GetHashCode()}");

        if (options.MinPrice.HasValue)
            keyBuilder.Append($"_minp{options.MinPrice}");

        if (options.MaxPrice.HasValue)
            keyBuilder.Append($"_maxp{options.MaxPrice}");

        if (options.IsActive.HasValue)
            keyBuilder.Append($"_active{options.IsActive}");

        keyBuilder.Append($"_sort{options.SortBy}_{options.SortDesc}");
        keyBuilder.Append($"_skip{options.Skip}_take{options.Take}");
        keyBuilder.Append($"_inc{options.IncludeCategory}");

        return keyBuilder.ToString();
    }
}

public class ProductQueryOptions
{
    public int? CategoryId { get; set; }
    public string? SearchTerm { get; set; }
    public decimal? MinPrice { get; set; }
    public decimal? MaxPrice { get; set; }
    public bool? IsActive { get; set; }
    public string? SortBy { get; set; }
    public bool SortDesc { get; set; }
    public int Skip { get; set; }
    public int Take { get; set; } = 50;
    public bool IncludeCategory { get; set; }
}

public class ProductStatistics
{
    public int TotalCount { get; set; }
    public decimal AveragePrice { get; set; }
    public decimal MinPrice { get; set; }
    public decimal MaxPrice { get; set; }
    public decimal TotalValue { get; set; }
}

// Bulk operations for better performance
public class BulkOperations
{
    private readonly ApplicationDbContext _context;

    public BulkOperations(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task BulkInsertProductsAsync(IEnumerable<Product> products)
    {
        const int batchSize = 1000;
        var productList = products.ToList();

        for (int i = 0; i < productList.Count; i += batchSize)
        {
            var batch = productList.Skip(i).Take(batchSize);
            _context.Products.AddRange(batch);
            await _context.SaveChangesAsync();

            // Clear change tracker to prevent memory issues
            _context.ChangeTracker.Clear();
        }
    }

    public async Task BulkUpdatePricesAsync(Dictionary<int, decimal> priceUpdates)
    {
        const int batchSize = 500;
        var updates = priceUpdates.ToList();

        for (int i = 0; i < updates.Count; i += batchSize)
        {
            var batch = updates.Skip(i).Take(batchSize);
            var productIds = batch.Select(u => u.Key).ToList();

            var products = await _context.Products
                .Where(p => productIds.Contains(p.Id))
                .ToListAsync();

            foreach (var product in products)
            {
                if (priceUpdates.TryGetValue(product.Id, out var newPrice))
                {
                    product.Price = newPrice;
                    product.UpdatedAt = DateTime.UtcNow;
                }
            }

            await _context.SaveChangesAsync();
            _context.ChangeTracker.Clear();
        }
    }
}
```

## HTTP Client Performance

### Optimized HTTP Client Usage

```csharp
// Efficient HTTP client patterns
public class HttpClientService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<HttpClientService> _logger;
    private readonly SemaphoreSlim _semaphore;

    public HttpClientService(HttpClient httpClient, ILogger<HttpClientService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
        _semaphore = new SemaphoreSlim(10, 10); // Limit concurrent requests
    }

    public async Task<TResponse?> GetAsync<TResponse>(string endpoint, CancellationToken cancellationToken = default)
        where TResponse : class
    {
        await _semaphore.WaitAsync(cancellationToken);

        try
        {
            using var activity = _logger.BeginScope("HTTP GET {Endpoint}", endpoint);
            var stopwatch = Stopwatch.StartNew();

            var response = await _httpClient.GetAsync(endpoint, cancellationToken);

            stopwatch.Stop();
            _logger.LogDebug("HTTP GET {Endpoint} completed in {Duration}ms with status {StatusCode}",
                           endpoint, stopwatch.ElapsedMilliseconds, response.StatusCode);

            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync(cancellationToken);
                return JsonSerializer.Deserialize<TResponse>(content, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });
            }

            _logger.LogWarning("HTTP GET {Endpoint} failed with status {StatusCode}", endpoint, response.StatusCode);
            return null;
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "HTTP request failed for {Endpoint}", endpoint);
            throw;
        }
        catch (TaskCanceledException ex) when (ex.InnerException is TimeoutException)
        {
            _logger.LogError(ex, "HTTP request timeout for {Endpoint}", endpoint);
            throw;
        }
        finally
        {
            _semaphore.Release();
        }
    }

    public async Task<TResponse?> PostAsync<TRequest, TResponse>(string endpoint, TRequest request, CancellationToken cancellationToken = default)
        where TRequest : class
        where TResponse : class
    {
        await _semaphore.WaitAsync(cancellationToken);

        try
        {
            var json = JsonSerializer.Serialize(request);
            using var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await _httpClient.PostAsync(endpoint, content, cancellationToken);

            if (response.IsSuccessStatusCode)
            {
                var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);
                return JsonSerializer.Deserialize<TResponse>(responseContent, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });
            }

            return null;
        }
        finally
        {
            _semaphore.Release();
        }
    }

    public async Task<Stream> GetStreamAsync(string endpoint, CancellationToken cancellationToken = default)
    {
        await _semaphore.WaitAsync(cancellationToken);

        try
        {
            var response = await _httpClient.GetAsync(endpoint, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            response.EnsureSuccessStatusCode();

            return await response.Content.ReadAsStreamAsync(cancellationToken);
        }
        catch
        {
            _semaphore.Release();
            throw;
        }
        // Note: Don't release semaphore here as the stream is still being used
    }
}

// HTTP client configuration in Program.cs
builder.Services.AddHttpClient<HttpClientService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(30);
    client.DefaultRequestHeaders.Add("User-Agent", "MyApplication/1.0");
})
.ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
{
    PooledConnectionLifetime = TimeSpan.FromMinutes(15),
    PooledConnectionIdleTimeout = TimeSpan.FromMinutes(2),
    MaxConnectionsPerServer = 10
})
.AddPolicyHandler(GetRetryPolicy())
.AddPolicyHandler(GetCircuitBreakerPolicy());

static IAsyncPolicy<HttpResponseMessage> GetRetryPolicy()
{
    return HttpPolicyExtensions
        .HandleTransientHttpError()
        .WaitAndRetryAsync(
            retryCount: 3,
            sleepDurationProvider: retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)),
            onRetry: (outcome, timespan, retryCount, context) =>
            {
                Console.WriteLine($"Retry {retryCount} in {timespan} seconds");
            });
}

static IAsyncPolicy<HttpResponseMessage> GetCircuitBreakerPolicy()
{
    return HttpPolicyExtensions
        .HandleTransientHttpError()
        .CircuitBreakerAsync(
            handledEventsAllowedBeforeBreaking: 3,
            durationOfBreak: TimeSpan.FromSeconds(30));
}
```

## Application Startup Performance

### Startup Optimization Techniques

```csharp
// Optimized application startup
public class Program
{
    public static async Task Main(string[] args)
    {
        var stopwatch = Stopwatch.StartNew();

        var builder = WebApplication.CreateBuilder(args);

        // Configure services efficiently
        ConfigureServices(builder.Services, builder.Configuration);

        var app = builder.Build();

        // Configure pipeline efficiently
        ConfigurePipeline(app);

        // Warm up services
        await WarmUpServicesAsync(app.Services);

        stopwatch.Stop();
        app.Logger.LogInformation("Application started in {StartupTime}ms", stopwatch.ElapsedMilliseconds);

        await app.RunAsync();
    }

    private static void ConfigureServices(IServiceCollection services, IConfiguration configuration)
    {
        // Use singleton registration where appropriate
        services.AddSingleton<ApplicationMetrics>();
        services.AddSingleton<PerformanceTracker>();

        // Configure database with optimizations
        services.AddDbContext<ApplicationDbContext>(options =>
        {
            options.UseSqlServer(configuration.GetConnectionString("DefaultConnection"), sqlOptions =>
            {
                sqlOptions.CommandTimeout(30);
                sqlOptions.EnableRetryOnFailure(maxRetryCount: 3);
            });

            // Only enable these in development
            if (configuration.GetValue<bool>("EnableSensitiveDataLogging"))
            {
                options.EnableSensitiveDataLogging();
                options.EnableDetailedErrors();
            }
        });

        // Configure memory cache
        services.AddMemoryCache(options =>
        {
            options.SizeLimit = 100_000; // Limit cache size
            options.CompactionPercentage = 0.25; // Compact when 75% full
        });

        // Configure HTTP clients with pooling
        services.AddHttpClient();

        // Add health checks
        services.AddHealthChecks()
            .AddDbContextCheck<ApplicationDbContext>()
            .AddCheck<CustomHealthCheck>("custom");

        // Configure JSON options for performance
        services.ConfigureHttpJsonOptions(options =>
        {
            options.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
            options.SerializerOptions.WriteIndented = false; // Reduce response size
            options.SerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
        });
    }

    private static void ConfigurePipeline(WebApplication app)
    {
        // Order middleware for optimal performance
        if (app.Environment.IsDevelopment())
        {
            app.UseDeveloperExceptionPage();
        }
        else
        {
            app.UseExceptionHandler("/Error");
            app.UseHsts();
        }

        // Performance middleware early in pipeline
        app.UseMiddleware<PerformanceMiddleware>();

        // Compression before static files
        app.UseResponseCompression();

        // Static files with caching
        app.UseStaticFiles(new StaticFileOptions
        {
            OnPrepareResponse = ctx =>
            {
                ctx.Context.Response.Headers.CacheControl = "public,max-age=31536000"; // 1 year
            }
        });

        app.UseRouting();
        app.UseAuthentication();
        app.UseAuthorization();

        app.MapControllers();
        app.MapHealthChecks("/health");
    }

    private static async Task WarmUpServicesAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();

        try
        {
            // Warm up database connection
            var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            await dbContext.Database.CanConnectAsync();

            // Warm up other services
            var httpClientFactory = scope.ServiceProvider.GetRequiredService<IHttpClientFactory>();
            var httpClient = httpClientFactory.CreateClient();
            // Dispose immediately as we just wanted to initialize the factory
            httpClient.Dispose();

            logger.LogInformation("Services warmed up successfully");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error during service warm-up");
        }
    }
}

public class CustomHealthCheck : IHealthCheck
{
    private readonly ILogger<CustomHealthCheck> _logger;

    public CustomHealthCheck(ILogger<CustomHealthCheck> logger)
    {
        _logger = logger;
    }

    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            // Perform custom health checks
            var memoryUsage = GC.GetTotalMemory(false);
            var maxMemory = 500_000_000; // 500MB threshold

            if (memoryUsage > maxMemory)
            {
                return Task.FromResult(HealthCheckResult.Degraded($"High memory usage: {memoryUsage:N0} bytes"));
            }

            return Task.FromResult(HealthCheckResult.Healthy($"Memory usage: {memoryUsage:N0} bytes"));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Health check failed");
            return Task.FromResult(HealthCheckResult.Unhealthy("Health check failed", ex));
        }
    }
}
```

## Best Practices Summary

### Performance Best Practices

1. **Profile First** - Always measure before optimizing
2. **Use Appropriate Data Structures** - Choose the right collection types
3. **Minimize Allocations** - Use object pooling and Span<T>
4. **Optimize Database Queries** - Use proper indexing and query patterns
5. **Cache Strategically** - Cache expensive operations with appropriate invalidation
6. **Use Async/Await Properly** - Avoid blocking calls in async contexts
7. **Monitor Continuously** - Set up metrics and alerting
8. **Optimize Startup Time** - Lazy load services and warm up critical paths
9. **Use Compression** - Enable gzip/brotli for responses
10. **Connection Pooling** - Reuse database and HTTP connections

### Memory Management Best Practices

1. **Understand Garbage Collection** - Know the generations and collection triggers
2. **Avoid Large Object Heap** - Keep objects under 85KB
3. **Dispose Resources** - Implement IDisposable for unmanaged resources
4. **Use Weak References** - For caches that shouldn't prevent GC
5. **Monitor Memory Usage** - Track memory leaks and growth patterns
6. **Use Streaming** - For large data processing
7. **Limit Object Lifetime** - Keep objects in the youngest generation possible

This comprehensive guide provides the tools and techniques needed to build high-performance .NET applications with proper monitoring and optimization strategies.

## Next Steps

Continue to [Deployment and DevOps](18-deployment-devops.md) to learn about deploying .NET applications to various environments and setting up CI/CD pipelines.
