# Asynchronous Programming in C#

## Overview

Asynchronous programming in C# uses the async/await pattern, which is more elegant and easier to use than Java's traditional approaches. This guide covers async/await, Task-based programming, and concurrent patterns.

## Introduction to Async/Await

### Basic Async/Await Syntax

```csharp
// Java Future/CompletableFuture equivalent in C#
public class AsyncBasics
{
    // Async method returning Task
    public async Task<string> GetDataAsync()
    {
        // Simulate async operation
        await Task.Delay(1000);
        return "Data retrieved";
    }

    // Async method returning void (avoid except for event handlers)
    public async void EventHandler_AvoidThis()
    {
        await Task.Delay(500);
        Console.WriteLine("Event handled");
    }

    // Async method returning Task (no return value)
    public async Task ProcessDataAsync()
    {
        await Task.Delay(500);
        Console.WriteLine("Data processed");
    }

    // Calling async methods
    public async Task CallAsyncMethodsAsync()
    {
        // Sequential execution
        string data = await GetDataAsync();
        await ProcessDataAsync();

        // Parallel execution
        Task<string> dataTask = GetDataAsync();
        Task processTask = ProcessDataAsync();

        // Wait for both to complete
        string result = await dataTask;
        await processTask;
    }
}
```

### Comparison with Java

| Java                      | C#                          | Notes                                        |
| ------------------------- | --------------------------- | -------------------------------------------- |
| `CompletableFuture<T>`    | `Task<T>`                   | Represents async operation with result       |
| `CompletableFuture<Void>` | `Task`                      | Represents async operation without result    |
| `.thenApply()`            | `await` then process        | Chain async operations                       |
| `.thenCompose()`          | `await` then async call     | Flatten nested async calls                   |
| `.join()`                 | `.Result`                   | Block until completion (avoid in async code) |
| `.get()`                  | `.GetAwaiter().GetResult()` | Block with exception unwrapping              |

## Task-Based Programming

### Creating and Running Tasks

```csharp
public class TaskExamples
{
    public static async Task DemonstrateTaskCreation()
    {
        // Task.Run - run on thread pool
        Task<int> calculationTask = Task.Run(() =>
        {
            // CPU-intensive work
            return CalculateSum(1000000);
        });

        // Task.FromResult - already completed task
        Task<string> immediateTask = Task.FromResult("Immediate result");

        // Task.Delay - timer-based task
        Task delayTask = Task.Delay(TimeSpan.FromSeconds(2));

        // Task.CompletedTask - pre-completed task
        Task completedTask = Task.CompletedTask;

        // Await the results
        int sum = await calculationTask;
        string immediate = await immediateTask;
        await delayTask;

        Console.WriteLine($"Sum: {sum}, Immediate: {immediate}");
    }

    private static int CalculateSum(int n)
    {
        int sum = 0;
        for (int i = 1; i <= n; i++)
        {
            sum += i;
        }
        return sum;
    }
}
```

### Task Composition and Coordination

```csharp
public class TaskComposition
{
    public async Task DemonstrateTaskComposition()
    {
        // Task.WhenAll - wait for all tasks to complete
        Task<string>[] downloadTasks = {
            DownloadStringAsync("https://api1.example.com"),
            DownloadStringAsync("https://api2.example.com"),
            DownloadStringAsync("https://api3.example.com")
        };

        string[] results = await Task.WhenAll(downloadTasks);

        // Task.WhenAny - wait for first task to complete
        Task<string> firstCompleted = await Task.WhenAny(downloadTasks);
        string firstResult = await firstCompleted;

        // Task.WaitAll (blocking - avoid in async code)
        // Task.WaitAll(downloadTasks); // DON'T DO THIS

        // Task continuation
        Task<int> lengthTask = DownloadStringAsync("https://api.example.com")
            .ContinueWith(task => task.Result.Length);

        int length = await lengthTask;
    }

    public async Task<string> DownloadStringAsync(string url)
    {
        using var httpClient = new HttpClient();
        return await httpClient.GetStringAsync(url);
    }
}
```

## Exception Handling in Async Code

### Async Exception Patterns

```csharp
public class AsyncExceptionHandling
{
    public async Task<string> RiskyOperationAsync()
    {
        await Task.Delay(100);
        throw new InvalidOperationException("Something went wrong");
    }

    public async Task DemonstrateExceptionHandling()
    {
        try
        {
            string result = await RiskyOperationAsync();
        }
        catch (InvalidOperationException ex)
        {
            Console.WriteLine($"Caught exception: {ex.Message}");
        }

        // Multiple async operations with exception handling
        var tasks = new List<Task<string>>();
        for (int i = 0; i < 5; i++)
        {
            tasks.Add(SafeOperationAsync(i));
        }

        string[] results = await Task.WhenAll(tasks);

        // Handle exceptions from multiple tasks
        await HandleMultipleTaskExceptions();
    }

    private async Task<string> SafeOperationAsync(int id)
    {
        try
        {
            if (id % 2 == 0)
                throw new ArgumentException($"Invalid id: {id}");

            await Task.Delay(100);
            return $"Result {id}";
        }
        catch (Exception ex)
        {
            return $"Error for {id}: {ex.Message}";
        }
    }

    private async Task HandleMultipleTaskExceptions()
    {
        var tasks = new List<Task>
        {
            Task.Run(() => throw new ArgumentException("Arg error")),
            Task.Run(() => throw new InvalidOperationException("Op error")),
            Task.Run(() => Task.Delay(100)) // Successful task
        };

        try
        {
            await Task.WhenAll(tasks);
        }
        catch (Exception)
        {
            // Only the first exception is thrown
            // To get all exceptions, examine the tasks individually
            foreach (var task in tasks)
            {
                if (task.IsFaulted)
                {
                    Console.WriteLine($"Task exception: {task.Exception?.GetBaseException().Message}");
                }
            }
        }
    }
}
```

## Cancellation and Timeouts

### CancellationToken Usage

```csharp
public class CancellationExample
{
    public async Task<string> LongRunningOperationAsync(CancellationToken cancellationToken = default)
    {
        for (int i = 0; i < 10; i++)
        {
            // Check for cancellation
            cancellationToken.ThrowIfCancellationRequested();

            // Simulate work
            await Task.Delay(1000, cancellationToken);

            Console.WriteLine($"Step {i + 1} completed");
        }

        return "Operation completed";
    }

    public async Task DemonstrateCancellation()
    {
        // Create cancellation token source
        using var cts = new CancellationTokenSource();

        // Cancel after 3 seconds
        cts.CancelAfter(TimeSpan.FromSeconds(3));

        try
        {
            string result = await LongRunningOperationAsync(cts.Token);
            Console.WriteLine(result);
        }
        catch (OperationCanceledException)
        {
            Console.WriteLine("Operation was cancelled");
        }

        // Manual cancellation
        using var manualCts = new CancellationTokenSource();

        Task operationTask = LongRunningOperationAsync(manualCts.Token);

        // Cancel after 2 seconds
        await Task.Delay(2000);
        manualCts.Cancel();

        try
        {
            await operationTask;
        }
        catch (OperationCanceledException)
        {
            Console.WriteLine("Manually cancelled operation");
        }
    }

    // Timeout pattern
    public async Task<T> WithTimeout<T>(Task<T> task, TimeSpan timeout)
    {
        using var cts = new CancellationTokenSource(timeout);

        try
        {
            return await task.WithCancellation(cts.Token);
        }
        catch (OperationCanceledException)
        {
            throw new TimeoutException($"Operation timed out after {timeout}");
        }
    }
}

// Extension method for adding cancellation to tasks
public static class TaskExtensions
{
    public static async Task<T> WithCancellation<T>(this Task<T> task, CancellationToken cancellationToken)
    {
        var tcs = new TaskCompletionSource<bool>();
        using (cancellationToken.Register(() => tcs.TrySetCanceled()))
        {
            if (task != await Task.WhenAny(task, tcs.Task))
            {
                throw new OperationCanceledException(cancellationToken);
            }
        }
        return await task;
    }
}
```

## Parallel Programming

### Parallel.ForEach and PLINQ

```csharp
public class ParallelProgramming
{
    public void DemonstrateParallelForEach()
    {
        var numbers = Enumerable.Range(1, 1000000).ToList();

        // Sequential processing
        var sw = Stopwatch.StartNew();
        var sequentialResults = numbers.Where(IsPrime).ToList();
        sw.Stop();
        Console.WriteLine($"Sequential: {sw.ElapsedMilliseconds}ms, Found: {sequentialResults.Count}");

        // Parallel LINQ
        sw.Restart();
        var parallelResults = numbers.AsParallel().Where(IsPrime).ToList();
        sw.Stop();
        Console.WriteLine($"PLINQ: {sw.ElapsedMilliseconds}ms, Found: {parallelResults.Count}");

        // Parallel.ForEach
        var parallelPrimes = new ConcurrentBag<int>();
        sw.Restart();
        Parallel.ForEach(numbers, number =>
        {
            if (IsPrime(number))
            {
                parallelPrimes.Add(number);
            }
        });
        sw.Stop();
        Console.WriteLine($"Parallel.ForEach: {sw.ElapsedMilliseconds}ms, Found: {parallelPrimes.Count}");
    }

    private bool IsPrime(int number)
    {
        if (number < 2) return false;
        for (int i = 2; i <= Math.Sqrt(number); i++)
        {
            if (number % i == 0) return false;
        }
        return true;
    }

    // Parallel async operations
    public async Task<List<string>> ProcessUrlsAsync(IEnumerable<string> urls)
    {
        var semaphore = new SemaphoreSlim(5); // Limit concurrency to 5
        var tasks = urls.Select(async url =>
        {
            await semaphore.WaitAsync();
            try
            {
                return await DownloadStringAsync(url);
            }
            finally
            {
                semaphore.Release();
            }
        });

        return (await Task.WhenAll(tasks)).ToList();
    }

    private async Task<string> DownloadStringAsync(string url)
    {
        using var httpClient = new HttpClient();
        return await httpClient.GetStringAsync(url);
    }
}
```

## Producer-Consumer Pattern

### Using Channels

```csharp
using System.Threading.Channels;

public class ProducerConsumerExample
{
    public async Task DemonstrateProducerConsumer()
    {
        // Create channel
        var channel = Channel.CreateUnbounded<string>();
        var reader = channel.Reader;
        var writer = channel.Writer;

        // Producer task
        var producerTask = Task.Run(async () =>
        {
            for (int i = 1; i <= 10; i++)
            {
                await writer.WriteAsync($"Message {i}");
                await Task.Delay(500); // Simulate work
            }
            writer.Complete();
        });

        // Consumer task
        var consumerTask = Task.Run(async () =>
        {
            await foreach (var message in reader.ReadAllAsync())
            {
                Console.WriteLine($"Consumed: {message}");
                await Task.Delay(200); // Simulate processing
            }
        });

        // Wait for both to complete
        await Task.WhenAll(producerTask, consumerTask);
    }

    // Multiple producers, single consumer
    public async Task DemonstrateMultipleProducers()
    {
        var channel = Channel.CreateBounded<WorkItem>(100);
        var reader = channel.Reader;
        var writer = channel.Writer;

        // Multiple producer tasks
        var producerTasks = Enumerable.Range(1, 3).Select(producerId =>
            Task.Run(async () =>
            {
                for (int i = 1; i <= 5; i++)
                {
                    var workItem = new WorkItem
                    {
                        Id = $"P{producerId}-{i}",
                        Data = $"Data from producer {producerId}, item {i}"
                    };

                    await writer.WriteAsync(workItem);
                    await Task.Delay(Random.Shared.Next(100, 500));
                }
            }));

        // Consumer task
        var consumerTask = Task.Run(async () =>
        {
            await foreach (var workItem in reader.ReadAllAsync())
            {
                Console.WriteLine($"Processing: {workItem.Id} - {workItem.Data}");
                await Task.Delay(100); // Simulate processing
            }
        });

        // Wait for all producers to finish
        await Task.WhenAll(producerTasks);
        writer.Complete();

        // Wait for consumer to finish
        await consumerTask;
    }
}

public class WorkItem
{
    public string Id { get; set; }
    public string Data { get; set; }
}
```

## Async Best Practices

### ConfigureAwait and SynchronizationContext

```csharp
public class AsyncBestPractices
{
    // Library method - use ConfigureAwait(false)
    public async Task<string> LibraryMethodAsync()
    {
        using var httpClient = new HttpClient();

        // ConfigureAwait(false) for library code
        string content = await httpClient.GetStringAsync("https://api.example.com")
            .ConfigureAwait(false);

        // More async work
        await ProcessContentAsync(content).ConfigureAwait(false);

        return content;
    }

    // UI method - don't use ConfigureAwait(false)
    public async Task UpdateUIAsync()
    {
        string data = await GetDataAsync(); // Need to return to UI thread

        // This runs on UI thread
        UpdateUserInterface(data);
    }

    private async Task<string> GetDataAsync()
    {
        await Task.Delay(1000);
        return "Data";
    }

    private async Task ProcessContentAsync(string content)
    {
        await Task.Delay(100);
    }

    private void UpdateUserInterface(string data)
    {
        // UI update code
        Console.WriteLine($"UI Updated with: {data}");
    }
}
```

### Async Anti-Patterns

```csharp
public class AsyncAntiPatterns
{
    // ❌ DON'T: Async void (except for event handlers)
    public async void BadAsyncVoid()
    {
        await Task.Delay(1000);
        // Exceptions can't be caught by caller
    }

    // ✅ DO: Return Task
    public async Task GoodAsyncMethod()
    {
        await Task.Delay(1000);
    }

    // ❌ DON'T: Blocking on async code
    public string BadBlockingCall()
    {
        return GetDataAsync().Result; // Can cause deadlocks
    }

    // ✅ DO: Async all the way
    public async Task<string> GoodAsyncCall()
    {
        return await GetDataAsync();
    }

    // ❌ DON'T: Fire and forget without proper handling
    public void BadFireAndForget()
    {
        DoSomethingAsync(); // Exception will be lost
    }

    // ✅ DO: Proper fire and forget
    public void GoodFireAndForget()
    {
        _ = Task.Run(async () =>
        {
            try
            {
                await DoSomethingAsync();
            }
            catch (Exception ex)
            {
                // Log exception
                Console.WriteLine($"Fire and forget error: {ex}");
            }
        });
    }

    private async Task<string> GetDataAsync()
    {
        await Task.Delay(100);
        return "Data";
    }

    private async Task DoSomethingAsync()
    {
        await Task.Delay(100);
    }
}
```

## Real-World Example: Web API Client

```csharp
public class ApiClient
{
    private readonly HttpClient _httpClient;
    private readonly SemaphoreSlim _semaphore;

    public ApiClient()
    {
        _httpClient = new HttpClient();
        _semaphore = new SemaphoreSlim(5); // Limit concurrent requests
    }

    public async Task<T> GetAsync<T>(string endpoint, CancellationToken cancellationToken = default)
    {
        await _semaphore.WaitAsync(cancellationToken);
        try
        {
            using var response = await _httpClient.GetAsync(endpoint, cancellationToken);
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<T>(json);
        }
        finally
        {
            _semaphore.Release();
        }
    }

    public async Task<List<T>> GetMultipleAsync<T>(IEnumerable<string> endpoints,
        CancellationToken cancellationToken = default)
    {
        var tasks = endpoints.Select(endpoint => GetAsync<T>(endpoint, cancellationToken));
        return (await Task.WhenAll(tasks)).ToList();
    }

    public async Task<T> GetWithRetryAsync<T>(string endpoint, int maxRetries = 3,
        CancellationToken cancellationToken = default)
    {
        Exception lastException = null;

        for (int attempt = 1; attempt <= maxRetries; attempt++)
        {
            try
            {
                return await GetAsync<T>(endpoint, cancellationToken);
            }
            catch (HttpRequestException ex) when (attempt < maxRetries)
            {
                lastException = ex;
                var delay = TimeSpan.FromSeconds(Math.Pow(2, attempt)); // Exponential backoff
                await Task.Delay(delay, cancellationToken);
            }
        }

        throw lastException ?? new InvalidOperationException("Retry failed");
    }

    public void Dispose()
    {
        _httpClient?.Dispose();
        _semaphore?.Dispose();
    }
}
```

## Performance Considerations

1. **Use ConfigureAwait(false)** in library code
2. **Avoid Task.Result and .Wait()** - can cause deadlocks
3. **Use TaskCompletionSource** for converting callback-based APIs
4. **Limit concurrency** with SemaphoreSlim
5. **Use CancellationToken** for cancellation support
6. **Cache HttpClient instances** - don't create new ones for each request
7. **Use Task.WhenAll** for parallel operations
8. **Avoid async void** except for event handlers

## Key Differences from Java

1. **async/await keywords**: More readable than Future chaining
2. **No checked exceptions**: AsyncOperationException patterns
3. **CancellationToken**: Built-in cancellation support
4. **ConfigureAwait**: Control synchronization context
5. **Task vs CompletableFuture**: Similar concepts, different APIs
6. **ValueTask**: Stack-allocated tasks for performance

## Next Steps

Continue to [Memory Management and GC](08-memory-management.md) to learn about garbage collection and memory optimization in .NET.
