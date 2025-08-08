# Delegates, Events, and Lambda Expressions

## Overview

Delegates and events are fundamental concepts in C# that enable functional programming patterns and event-driven programming. This guide covers these concepts which are quite different from Java's approach to function pointers and event handling.

## Understanding Delegates

### What are Delegates?

Delegates in C# are type-safe function pointers that can hold references to both static and instance methods. They're similar to function interfaces in Java but more flexible.

### Basic Delegate Declaration and Usage

```csharp
// Declare a delegate type
public delegate int MathOperation(int x, int y);
public delegate void Logger(string message);
public delegate bool Predicate<T>(T item);

public class DelegateExample
{
    // Methods that match the delegate signature
    public static int Add(int x, int y) => x + y;
    public static int Multiply(int x, int y) => x * y;
    public static void ConsoleLogger(string message) => Console.WriteLine($"Log: {message}");
    public static void FileLogger(string message) => File.AppendAllText("log.txt", message);

    public static void DemonstrateBasicDelegates()
    {
        // Create delegate instances
        MathOperation operation = Add;
        Logger logger = ConsoleLogger;

        // Invoke delegates
        int result = operation(5, 3); // 8
        logger("Operation completed");

        // Change delegate target
        operation = Multiply;
        result = operation(5, 3); // 15

        // Using lambda expressions
        operation = (x, y) => x - y;
        result = operation(5, 3); // 2
    }
}
```

### Multicast Delegates

```csharp
public class MulticastExample
{
    public static void Method1() => Console.WriteLine("Method 1");
    public static void Method2() => Console.WriteLine("Method 2");
    public static void Method3() => Console.WriteLine("Method 3");

    public static void DemonstrateMulticast()
    {
        Action multiAction = Method1;
        multiAction += Method2; // Add another method
        multiAction += Method3; // Add another method

        // Invoke all methods in sequence
        multiAction(); // Calls Method1, then Method2, then Method3

        // Remove a method
        multiAction -= Method2;
        multiAction(); // Calls Method1, then Method3

        // Null check before invoke
        multiAction?.Invoke();
    }
}
```

## Built-in Delegate Types

### Action, Func, and Predicate

```csharp
public class BuiltInDelegates
{
    public static void DemonstrateBuiltInDelegates()
    {
        // Action - void return type
        Action simpleAction = () => Console.WriteLine("Simple action");
        Action<string> actionWithParam = message => Console.WriteLine(message);
        Action<int, string> actionWithTwoParams = (id, name) =>
            Console.WriteLine($"ID: {id}, Name: {name}");

        // Func - with return type
        Func<int> getRandomNumber = () => new Random().Next(1, 100);
        Func<int, int> square = x => x * x;
        Func<int, int, int> add = (x, y) => x + y;
        Func<string, bool> isNullOrEmpty = input => string.IsNullOrEmpty(input);

        // Predicate - specialized Func<T, bool>
        Predicate<int> isEven = x => x % 2 == 0;
        Predicate<string> isLongString = s => s.Length > 10;

        // Usage
        simpleAction();
        actionWithParam("Hello World");
        actionWithTwoParams(1, "John");

        int randomNum = getRandomNumber();
        int squared = square(5);
        int sum = add(3, 4);
        bool isEmpty = isNullOrEmpty("");
        bool evenNumber = isEven(4);
    }
}
```

### Generic Delegates

```csharp
// Custom generic delegates
public delegate TResult Converter<TInput, TResult>(TInput input);
public delegate void EventHandler<TEventArgs>(object sender, TEventArgs e);
public delegate bool Validator<T>(T item, ValidationContext context);

public class GenericDelegateExample
{
    public static void DemonstrateGenericDelegates()
    {
        // String to int converter
        Converter<string, int> stringToInt = s => int.Parse(s);

        // Person to string converter
        Converter<Person, string> personToString = p => $"{p.Name} ({p.Age})";

        // Complex validator
        Validator<string> emailValidator = (email, context) =>
        {
            return !string.IsNullOrEmpty(email) &&
                   email.Contains("@") &&
                   email.Contains(".");
        };

        // Usage
        int number = stringToInt("42");
        string personInfo = personToString(new Person("John", 30));
        bool isValidEmail = emailValidator("test@example.com", new ValidationContext());
    }
}
```

## Events

### Basic Event Declaration and Usage

```csharp
public class Publisher
{
    // Event declaration
    public event Action<string> SomethingHappened;
    public event EventHandler<CustomEventArgs> CustomEvent;

    // Method to raise events
    public void DoSomething()
    {
        Console.WriteLine("Doing something...");

        // Raise event (null-conditional operator for safety)
        SomethingHappened?.Invoke("Something happened!");

        // Raise event with custom args
        OnCustomEvent(new CustomEventArgs { Message = "Custom event occurred", Timestamp = DateTime.Now });
    }

    // Protected virtual method for raising events (convention)
    protected virtual void OnCustomEvent(CustomEventArgs e)
    {
        CustomEvent?.Invoke(this, e);
    }
}

public class CustomEventArgs : EventArgs
{
    public string Message { get; set; }
    public DateTime Timestamp { get; set; }
}

public class Subscriber
{
    public void Subscribe(Publisher publisher)
    {
        // Subscribe to events
        publisher.SomethingHappened += HandleSomething;
        publisher.CustomEvent += HandleCustomEvent;
    }

    public void Unsubscribe(Publisher publisher)
    {
        // Unsubscribe from events
        publisher.SomethingHappened -= HandleSomething;
        publisher.CustomEvent -= HandleCustomEvent;
    }

    private void HandleSomething(string message)
    {
        Console.WriteLine($"Subscriber received: {message}");
    }

    private void HandleCustomEvent(object sender, CustomEventArgs e)
    {
        Console.WriteLine($"Custom event from {sender.GetType().Name}: {e.Message} at {e.Timestamp}");
    }
}
```

### Event Patterns and Best Practices

```csharp
public class BankAccount
{
    private decimal _balance;

    // Standard event pattern
    public event EventHandler<AccountEventArgs> MoneyDeposited;
    public event EventHandler<AccountEventArgs> MoneyWithdrawn;
    public event EventHandler<AccountEventArgs> LowBalanceWarning;

    public decimal Balance
    {
        get => _balance;
        private set
        {
            _balance = value;
            if (_balance < 100)
            {
                OnLowBalanceWarning(new AccountEventArgs
                {
                    Amount = _balance,
                    TransactionType = "Balance Check"
                });
            }
        }
    }

    public void Deposit(decimal amount)
    {
        if (amount <= 0)
            throw new ArgumentException("Amount must be positive");

        Balance += amount;
        OnMoneyDeposited(new AccountEventArgs
        {
            Amount = amount,
            TransactionType = "Deposit",
            NewBalance = Balance
        });
    }

    public void Withdraw(decimal amount)
    {
        if (amount <= 0)
            throw new ArgumentException("Amount must be positive");

        if (amount > Balance)
            throw new InvalidOperationException("Insufficient funds");

        Balance -= amount;
        OnMoneyWithdrawn(new AccountEventArgs
        {
            Amount = amount,
            TransactionType = "Withdrawal",
            NewBalance = Balance
        });
    }

    // Event raising methods
    protected virtual void OnMoneyDeposited(AccountEventArgs e)
    {
        MoneyDeposited?.Invoke(this, e);
    }

    protected virtual void OnMoneyWithdrawn(AccountEventArgs e)
    {
        MoneyWithdrawn?.Invoke(this, e);
    }

    protected virtual void OnLowBalanceWarning(AccountEventArgs e)
    {
        LowBalanceWarning?.Invoke(this, e);
    }
}

public class AccountEventArgs : EventArgs
{
    public decimal Amount { get; set; }
    public string TransactionType { get; set; }
    public decimal NewBalance { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.Now;
}

// Event subscriber
public class AccountLogger
{
    public void AttachToAccount(BankAccount account)
    {
        account.MoneyDeposited += LogTransaction;
        account.MoneyWithdrawn += LogTransaction;
        account.LowBalanceWarning += LogWarning;
    }

    private void LogTransaction(object sender, AccountEventArgs e)
    {
        Console.WriteLine($"[{e.Timestamp:yyyy-MM-dd HH:mm:ss}] {e.TransactionType}: ${e.Amount:F2}, New Balance: ${e.NewBalance:F2}");
    }

    private void LogWarning(object sender, AccountEventArgs e)
    {
        Console.WriteLine($"⚠️ WARNING: Low balance detected: ${e.Amount:F2}");
    }
}
```

## Advanced Lambda Expressions

### Expression Trees

```csharp
using System.Linq.Expressions;

public class ExpressionTreeExample
{
    public static void DemonstrateExpressionTrees()
    {
        // Lambda expression
        Func<int, bool> isEvenFunc = x => x % 2 == 0;

        // Expression tree
        Expression<Func<int, bool>> isEvenExpression = x => x % 2 == 0;

        // Compile expression to delegate
        Func<int, bool> compiledFunc = isEvenExpression.Compile();

        // Analyze expression structure
        AnalyzeExpression(isEvenExpression);

        // Build expression programmatically
        var parameter = Expression.Parameter(typeof(int), "x");
        var constant = Expression.Constant(2);
        var modulo = Expression.Modulo(parameter, constant);
        var zero = Expression.Constant(0);
        var equal = Expression.Equal(modulo, zero);

        var builtExpression = Expression.Lambda<Func<int, bool>>(equal, parameter);
        var builtFunc = builtExpression.Compile();

        Console.WriteLine(builtFunc(4)); // True
        Console.WriteLine(builtFunc(5)); // False
    }

    private static void AnalyzeExpression(Expression<Func<int, bool>> expression)
    {
        Console.WriteLine($"Expression: {expression}");
        Console.WriteLine($"Body Type: {expression.Body.GetType()}");
        Console.WriteLine($"Parameters: {string.Join(", ", expression.Parameters)}");

        if (expression.Body is BinaryExpression binary)
        {
            Console.WriteLine($"Left: {binary.Left}");
            Console.WriteLine($"Right: {binary.Right}");
            Console.WriteLine($"Operator: {binary.NodeType}");
        }
    }
}
```

### Closures and Captured Variables

```csharp
public class ClosureExample
{
    public static void DemonstrateClosure()
    {
        var multipliers = new List<Func<int, int>>();

        // ❌ Common mistake - all delegates will use the final value of i
        for (int i = 1; i <= 5; i++)
        {
            multipliers.Add(x => x * i); // i is captured by reference
        }

        foreach (var multiplier in multipliers)
        {
            Console.WriteLine(multiplier(10)); // All print 60 (6 * 10)
        }

        // ✅ Correct way - capture the value, not the variable
        var correctMultipliers = new List<Func<int, int>>();
        for (int i = 1; i <= 5; i++)
        {
            int localI = i; // Create local copy
            correctMultipliers.Add(x => x * localI);
        }

        foreach (var multiplier in correctMultipliers)
        {
            Console.WriteLine(multiplier(10)); // Prints 10, 20, 30, 40, 50
        }
    }

    public static Func<int, int> CreateMultiplier(int factor)
    {
        // factor is captured in the closure
        return x => x * factor;
    }

    public static void DemonstrateClosureWithState()
    {
        int counter = 0;

        Action incrementCounter = () => counter++;
        Func<int> getCounter = () => counter;

        incrementCounter();
        incrementCounter();
        Console.WriteLine(getCounter()); // 2

        incrementCounter();
        Console.WriteLine(getCounter()); // 3
    }
}
```

## Functional Programming Patterns

### Higher-Order Functions

```csharp
public class HigherOrderFunctions
{
    // Function that takes another function as parameter
    public static IEnumerable<TResult> Map<T, TResult>(
        IEnumerable<T> source,
        Func<T, TResult> mapper)
    {
        foreach (var item in source)
        {
            yield return mapper(item);
        }
    }

    // Function that returns a function
    public static Func<T, bool> CreateFilter<T>(Func<T, object> selector, object value)
    {
        return item => selector(item).Equals(value);
    }

    // Function composition
    public static Func<T, TResult> Compose<T, TIntermediate, TResult>(
        Func<T, TIntermediate> first,
        Func<TIntermediate, TResult> second)
    {
        return input => second(first(input));
    }

    // Memoization
    public static Func<T, TResult> Memoize<T, TResult>(Func<T, TResult> func)
    {
        var cache = new Dictionary<T, TResult>();
        return input =>
        {
            if (cache.TryGetValue(input, out TResult result))
                return result;

            result = func(input);
            cache[input] = result;
            return result;
        };
    }

    public static void Demonstrate()
    {
        var numbers = new[] { 1, 2, 3, 4, 5 };

        // Using Map
        var squares = Map(numbers, x => x * x);

        // Using filter creator
        var isEven = CreateFilter<int>(x => x % 2, 0);
        var evenNumbers = numbers.Where(isEven);

        // Function composition
        var addOne = new Func<int, int>(x => x + 1);
        var multiplyByTwo = new Func<int, int>(x => x * 2);
        var addOneThenMultiplyByTwo = Compose(addOne, multiplyByTwo);

        Console.WriteLine(addOneThenMultiplyByTwo(5)); // (5 + 1) * 2 = 12

        // Memoization
        var expensiveFunction = Memoize<int, int>(x =>
        {
            Console.WriteLine($"Computing for {x}");
            Thread.Sleep(1000); // Simulate expensive operation
            return x * x;
        });

        Console.WriteLine(expensiveFunction(5)); // Takes 1 second, prints "Computing for 5"
        Console.WriteLine(expensiveFunction(5)); // Instant, uses cached result
    }
}
```

### Event Aggregator Pattern

```csharp
public interface IEventAggregator
{
    void Subscribe<T>(Action<T> handler) where T : class;
    void Unsubscribe<T>(Action<T> handler) where T : class;
    void Publish<T>(T eventData) where T : class;
}

public class EventAggregator : IEventAggregator
{
    private readonly Dictionary<Type, List<Delegate>> _handlers = new();

    public void Subscribe<T>(Action<T> handler) where T : class
    {
        var eventType = typeof(T);
        if (!_handlers.ContainsKey(eventType))
        {
            _handlers[eventType] = new List<Delegate>();
        }

        _handlers[eventType].Add(handler);
    }

    public void Unsubscribe<T>(Action<T> handler) where T : class
    {
        var eventType = typeof(T);
        if (_handlers.ContainsKey(eventType))
        {
            _handlers[eventType].Remove(handler);
        }
    }

    public void Publish<T>(T eventData) where T : class
    {
        var eventType = typeof(T);
        if (_handlers.ContainsKey(eventType))
        {
            foreach (var handler in _handlers[eventType].Cast<Action<T>>())
            {
                handler(eventData);
            }
        }
    }
}

// Event classes
public class OrderCreated
{
    public string OrderId { get; set; }
    public decimal Amount { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class UserRegistered
{
    public string UserId { get; set; }
    public string Email { get; set; }
    public DateTime RegisteredAt { get; set; }
}

// Event handlers
public class OrderEmailService
{
    public OrderEmailService(IEventAggregator eventAggregator)
    {
        eventAggregator.Subscribe<OrderCreated>(SendOrderConfirmation);
    }

    private void SendOrderConfirmation(OrderCreated orderCreated)
    {
        Console.WriteLine($"Sending order confirmation for {orderCreated.OrderId}");
    }
}

public class AnalyticsService
{
    public AnalyticsService(IEventAggregator eventAggregator)
    {
        eventAggregator.Subscribe<OrderCreated>(TrackOrder);
        eventAggregator.Subscribe<UserRegistered>(TrackRegistration);
    }

    private void TrackOrder(OrderCreated orderCreated)
    {
        Console.WriteLine($"Tracking order: {orderCreated.OrderId} for ${orderCreated.Amount}");
    }

    private void TrackRegistration(UserRegistered userRegistered)
    {
        Console.WriteLine($"Tracking user registration: {userRegistered.Email}");
    }
}
```

## Async Delegates and Events

### Async Event Handling

```csharp
public class AsyncEventExample
{
    // Async event handler delegate
    public event Func<string, Task> AsyncEventOccurred;

    // Synchronous event for comparison
    public event Action<string> SyncEventOccurred;

    public async Task TriggerEventsAsync()
    {
        // Trigger synchronous event
        SyncEventOccurred?.Invoke("Sync event data");

        // Trigger async event
        if (AsyncEventOccurred != null)
        {
            var tasks = AsyncEventOccurred
                .GetInvocationList()
                .Cast<Func<string, Task>>()
                .Select(handler => handler("Async event data"));

            await Task.WhenAll(tasks);
        }
    }
}

public class AsyncEventSubscriber
{
    public void Subscribe(AsyncEventExample publisher)
    {
        publisher.SyncEventOccurred += HandleSyncEvent;
        publisher.AsyncEventOccurred += HandleAsyncEventAsync;
    }

    private void HandleSyncEvent(string data)
    {
        Console.WriteLine($"Sync handler: {data}");
    }

    private async Task HandleAsyncEventAsync(string data)
    {
        Console.WriteLine($"Async handler started: {data}");
        await Task.Delay(1000); // Simulate async work
        Console.WriteLine($"Async handler completed: {data}");
    }
}
```

## Performance Considerations

### Delegate Performance Tips

```csharp
public class DelegatePerformance
{
    private static readonly Action<string> CachedAction = message => Console.WriteLine(message);

    public static void PerformanceComparison()
    {
        const int iterations = 1_000_000;

        // Direct method call - fastest
        var sw = Stopwatch.StartNew();
        for (int i = 0; i < iterations; i++)
        {
            DirectMethod("test");
        }
        sw.Stop();
        Console.WriteLine($"Direct call: {sw.ElapsedMilliseconds}ms");

        // Cached delegate - good performance
        sw.Restart();
        for (int i = 0; i < iterations; i++)
        {
            CachedAction("test");
        }
        sw.Stop();
        Console.WriteLine($"Cached delegate: {sw.ElapsedMilliseconds}ms");

        // New delegate each time - slower
        sw.Restart();
        for (int i = 0; i < iterations; i++)
        {
            Action<string> newAction = message => Console.WriteLine(message);
            newAction("test");
        }
        sw.Stop();
        Console.WriteLine($"New delegate: {sw.ElapsedMilliseconds}ms");
    }

    private static void DirectMethod(string message)
    {
        // Console.WriteLine(message); // Commented to avoid spam
    }
}
```

## Best Practices

1. **Use built-in delegates**: Prefer `Action`, `Func`, and `Predicate` over custom delegates
2. **Event safety**: Always use null-conditional operator (`?.`) when raising events
3. **Unsubscribe from events**: Prevent memory leaks by unsubscribing
4. **Avoid capturing variables**: Be careful with closures and loop variables
5. **Use expression trees**: For analyzable queries (Entity Framework)
6. **Cache delegates**: Don't create new delegate instances in loops
7. **Follow event patterns**: Use `EventHandler<T>` and virtual `OnEventName` methods

## Comparison with Java

| Java                   | C#                   | Notes                       |
| ---------------------- | -------------------- | --------------------------- |
| `Functional Interface` | `Delegate`           | Type-safe function pointers |
| `Observer Pattern`     | `Events`             | Built-in event mechanism    |
| `Method References`    | `Method Groups`      | Automatic delegate creation |
| `Lambda Expressions`   | `Lambda Expressions` | Similar syntax              |
| `Consumer<T>`          | `Action<T>`          | Void return delegates       |
| `Function<T,R>`        | `Func<T,R>`          | Return value delegates      |
| `Predicate<T>`         | `Predicate<T>`       | Boolean return delegates    |

## Next Steps

Continue to [Asynchronous Programming](07-async-programming.md) to learn about async/await patterns and concurrent programming in C#.
