# LINQ and Functional Programming in C#

## Overview

LINQ (Language Integrated Query) is one of C#'s most powerful features, providing a unified way to query data from various sources. This guide covers LINQ syntax, lambda expressions, and functional programming concepts that will be new to Java developers.

## Introduction to LINQ

### What is LINQ?

LINQ allows you to write queries directly in C# code using either query syntax (SQL-like) or method syntax (fluent API). It works with any data source that implements `IEnumerable<T>` or `IQueryable<T>`.

### Java Stream API vs C# LINQ Comparison

| Java Streams   | C# LINQ                         | Purpose                |
| -------------- | ------------------------------- | ---------------------- |
| `.filter()`    | `.Where()`                      | Filter elements        |
| `.map()`       | `.Select()`                     | Transform elements     |
| `.reduce()`    | `.Aggregate()`                  | Reduce to single value |
| `.collect()`   | `.ToList()`, `.ToArray()`       | Collect results        |
| `.findFirst()` | `.First()`, `.FirstOrDefault()` | Get first element      |
| `.anyMatch()`  | `.Any()`                        | Check if any match     |
| `.allMatch()`  | `.All()`                        | Check if all match     |
| `.count()`     | `.Count()`                      | Count elements         |
| `.sorted()`    | `.OrderBy()`                    | Sort elements          |
| `.distinct()`  | `.Distinct()`                   | Remove duplicates      |

## Basic LINQ Operators

### Filtering and Selection

```csharp
var numbers = new List<int> { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 };

// Where - filter elements
var evenNumbers = numbers.Where(n => n % 2 == 0).ToList();
// Result: [2, 4, 6, 8, 10]

// Select - transform elements
var squares = numbers.Select(n => n * n).ToList();
// Result: [1, 4, 9, 16, 25, 36, 49, 64, 81, 100]

// SelectMany - flatten collections
var words = new List<string> { "hello", "world", "test" };
var characters = words.SelectMany(w => w.ToCharArray()).ToList();
// Result: ['h', 'e', 'l', 'l', 'o', 'w', 'o', 'r', 'l', 'd', 't', 'e', 's', 't']

// Take and Skip
var first5 = numbers.Take(5).ToList(); // [1, 2, 3, 4, 5]
var skip5 = numbers.Skip(5).ToList();  // [6, 7, 8, 9, 10]
var middle3 = numbers.Skip(3).Take(3).ToList(); // [4, 5, 6]
```

### Aggregation Operations

```csharp
var numbers = new List<int> { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 };

// Basic aggregations
int sum = numbers.Sum();                    // 55
double average = numbers.Average();         // 5.5
int min = numbers.Min();                    // 1
int max = numbers.Max();                    // 10
int count = numbers.Count();                // 10

// Conditional aggregations
int evenSum = numbers.Where(n => n % 2 == 0).Sum();        // 30
int countGreaterThan5 = numbers.Count(n => n > 5);         // 5
double averageEven = numbers.Where(n => n % 2 == 0).Average(); // 6

// Custom aggregation
int product = numbers.Aggregate((acc, n) => acc * n);      // 3628800
string concatenated = words.Aggregate((acc, w) => acc + " " + w);
```

### Ordering and Grouping

```csharp
var people = new List<Person>
{
    new Person("Alice", 25, "Engineering"),
    new Person("Bob", 30, "Marketing"),
    new Person("Charlie", 35, "Engineering"),
    new Person("Diana", 28, "HR"),
    new Person("Eve", 32, "Marketing")
};

// Ordering
var sortedByAge = people.OrderBy(p => p.Age).ToList();
var sortedByNameDesc = people.OrderByDescending(p => p.Name).ToList();
var multiSort = people.OrderBy(p => p.Department).ThenBy(p => p.Age).ToList();

// Grouping
var groupedByDept = people.GroupBy(p => p.Department);
foreach (var group in groupedByDept)
{
    Console.WriteLine($"Department: {group.Key}");
    foreach (var person in group)
    {
        Console.WriteLine($"  {person.Name} - {person.Age}");
    }
}

// Group to dictionary
var deptPeople = people
    .GroupBy(p => p.Department)
    .ToDictionary(g => g.Key, g => g.ToList());
```

### Set Operations

```csharp
var list1 = new List<int> { 1, 2, 3, 4, 5 };
var list2 = new List<int> { 4, 5, 6, 7, 8 };

// Union - all unique elements from both
var union = list1.Union(list2).ToList(); // [1, 2, 3, 4, 5, 6, 7, 8]

// Intersect - common elements
var intersection = list1.Intersect(list2).ToList(); // [4, 5]

// Except - elements in first but not in second
var difference = list1.Except(list2).ToList(); // [1, 2, 3]

// Distinct - remove duplicates
var withDuplicates = new List<int> { 1, 2, 2, 3, 3, 3, 4 };
var unique = withDuplicates.Distinct().ToList(); // [1, 2, 3, 4]
```

## Query Syntax vs Method Syntax

### Query Syntax (SQL-like)

```csharp
// Query syntax
var result = from person in people
             where person.Age > 25
             orderby person.Name
             select new { person.Name, person.Age };

// Equivalent to method syntax
var result2 = people
    .Where(person => person.Age > 25)
    .OrderBy(person => person.Name)
    .Select(person => new { person.Name, person.Age });
```

### Complex Query Examples

```csharp
// Complex query with multiple clauses
var complexQuery = from person in people
                   where person.Age > 25
                   group person by person.Department into deptGroup
                   where deptGroup.Count() > 1
                   orderby deptGroup.Key
                   select new
                   {
                       Department = deptGroup.Key,
                       Count = deptGroup.Count(),
                       AverageAge = deptGroup.Average(p => p.Age),
                       People = deptGroup.Select(p => p.Name).ToList()
                   };

// Join operations
var departments = new List<Department>
{
    new Department("Engineering", "John Smith"),
    new Department("Marketing", "Jane Doe"),
    new Department("HR", "Bob Johnson")
};

var peopleWithManagers = from person in people
                        join dept in departments on person.Department equals dept.Name
                        select new
                        {
                            person.Name,
                            person.Department,
                            Manager = dept.Manager
                        };
```

## Lambda Expressions and Delegates

### Lambda Expression Syntax

```csharp
// Single parameter, single expression
Func<int, int> square = x => x * x;

// Multiple parameters
Func<int, int, int> add = (x, y) => x + y;

// No parameters
Func<DateTime> getCurrentTime = () => DateTime.Now;

// Statement lambda (multiple statements)
Func<string, string> processString = input =>
{
    var trimmed = input.Trim();
    var upper = trimmed.ToUpper();
    return upper;
};

// Action delegates (void return)
Action<string> logger = message => Console.WriteLine($"Log: {message}");
Action<string, int> logWithLevel = (message, level) =>
    Console.WriteLine($"[{level}] {message}");
```

### Predicate and Custom Delegates

```csharp
// Predicate delegate
Predicate<int> isEven = n => n % 2 == 0;
var evenNumbers = numbers.Where(n => isEven(n)).ToList();

// Custom delegates
public delegate string StringProcessor(string input);

StringProcessor toUpper = s => s.ToUpper();
StringProcessor addPrefix = s => $"Processed: {s}";

// Combining delegates
StringProcessor combined = toUpper + addPrefix;
string result = combined("hello"); // "Processed: HELLO"
```

## Advanced LINQ Operations

### Custom LINQ Extensions

```csharp
public static class LinqExtensions
{
    // Custom Where extension with index
    public static IEnumerable<T> WhereWithIndex<T>(this IEnumerable<T> source,
        Func<T, int, bool> predicate)
    {
        return source.Select((item, index) => new { item, index })
                    .Where(x => predicate(x.item, x.index))
                    .Select(x => x.item);
    }

    // Batch processing
    public static IEnumerable<IEnumerable<T>> Batch<T>(this IEnumerable<T> source, int size)
    {
        var batch = new List<T>(size);
        foreach (var item in source)
        {
            batch.Add(item);
            if (batch.Count == size)
            {
                yield return batch;
                batch = new List<T>(size);
            }
        }
        if (batch.Count > 0)
            yield return batch;
    }

    // ForEach extension
    public static void ForEach<T>(this IEnumerable<T> source, Action<T> action)
    {
        foreach (var item in source)
        {
            action(item);
        }
    }
}

// Usage
var evenIndexItems = numbers.WhereWithIndex((item, index) => index % 2 == 0);
var batches = numbers.Batch(3);
numbers.Where(n => n > 5).ForEach(n => Console.WriteLine(n));
```

### Lazy Evaluation and Deferred Execution

```csharp
var numbers = new List<int> { 1, 2, 3, 4, 5 };

// Deferred execution - query not executed yet
var query = numbers.Where(n => n > 2).Select(n => n * 2);

// Add more numbers
numbers.AddRange(new[] { 6, 7, 8 });

// Now execute the query - includes the newly added numbers
var result = query.ToList(); // [6, 8, 10, 12, 14, 16]

// Force immediate execution
var immediateResult = numbers.Where(n => n > 2).Select(n => n * 2).ToList();
```

## Functional Programming Concepts

### Higher-Order Functions

```csharp
// Function that takes another function as parameter
public static IEnumerable<TResult> ProcessItems<T, TResult>(
    IEnumerable<T> items,
    Func<T, TResult> processor)
{
    return items.Select(processor);
}

// Function that returns a function
public static Func<T, bool> CreatePredicate<T>(Func<T, object> selector, object value)
{
    return item => selector(item).Equals(value);
}

// Usage
var numbers = new List<int> { 1, 2, 3, 4, 5 };
var squares = ProcessItems(numbers, x => x * x);

var people = GetPeople();
var engineeringFilter = CreatePredicate<Person>(p => p.Department, "Engineering");
var engineers = people.Where(engineeringFilter);
```

### Currying and Partial Application

```csharp
// Currying - transforming function with multiple arguments into sequence of functions
public static Func<B, Func<C, R>> Curry<A, B, C, R>(Func<A, B, C, R> function, A a)
{
    return b => c => function(a, b, c);
}

// Partial application
public static Func<B, C, R> Partial<A, B, C, R>(Func<A, B, C, R> function, A a)
{
    return (b, c) => function(a, b, c);
}

// Example usage
Func<int, int, int, int> add3 = (x, y, z) => x + y + z;
var add5AndThen = Curry(add3, 5);
var add5And3 = add5AndThen(3);
int result = add5And3(2); // 10

var addTo5 = Partial(add3, 5);
int result2 = addTo5(3, 2); // 10
```

### Monadic Patterns (Option/Maybe)

```csharp
public class Option<T>
{
    private readonly T _value;
    private readonly bool _hasValue;

    private Option(T value)
    {
        _value = value;
        _hasValue = value != null;
    }

    public static Option<T> Some(T value) => new(value);
    public static Option<T> None() => new(default(T));

    public Option<TResult> Map<TResult>(Func<T, TResult> mapper)
    {
        return _hasValue ? Option<TResult>.Some(mapper(_value)) : Option<TResult>.None();
    }

    public Option<TResult> FlatMap<TResult>(Func<T, Option<TResult>> mapper)
    {
        return _hasValue ? mapper(_value) : Option<TResult>.None();
    }

    public T GetOrElse(T defaultValue)
    {
        return _hasValue ? _value : defaultValue;
    }

    public T GetOrElse(Func<T> defaultProvider)
    {
        return _hasValue ? _value : defaultProvider();
    }
}

// Usage
Option<string> maybeString = Option<string>.Some("Hello");
Option<int> maybeLength = maybeString.Map(s => s.Length);
string result = maybeLength.Map(len => $"Length: {len}").GetOrElse("No value");
```

## LINQ to Objects Examples

### Real-World Data Processing

```csharp
public class OrderProcessor
{
    public class Order
    {
        public int Id { get; set; }
        public DateTime Date { get; set; }
        public decimal Total { get; set; }
        public string CustomerId { get; set; }
        public List<OrderItem> Items { get; set; } = new();
    }

    public class OrderItem
    {
        public string ProductName { get; set; }
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
    }

    public void ProcessOrders(List<Order> orders)
    {
        // Top 5 customers by total order value
        var topCustomers = orders
            .GroupBy(o => o.CustomerId)
            .Select(g => new
            {
                CustomerId = g.Key,
                TotalSpent = g.Sum(o => o.Total),
                OrderCount = g.Count()
            })
            .OrderByDescending(c => c.TotalSpent)
            .Take(5);

        // Most popular products
        var popularProducts = orders
            .SelectMany(o => o.Items)
            .GroupBy(item => item.ProductName)
            .Select(g => new
            {
                Product = g.Key,
                TotalQuantity = g.Sum(item => item.Quantity),
                TotalRevenue = g.Sum(item => item.Quantity * item.UnitPrice)
            })
            .OrderByDescending(p => p.TotalQuantity);

        // Monthly sales summary
        var monthlySales = orders
            .GroupBy(o => new { o.Date.Year, o.Date.Month })
            .Select(g => new
            {
                Year = g.Key.Year,
                Month = g.Key.Month,
                TotalOrders = g.Count(),
                TotalRevenue = g.Sum(o => o.Total),
                AverageOrderValue = g.Average(o => o.Total)
            })
            .OrderBy(ms => ms.Year)
            .ThenBy(ms => ms.Month);

        // Orders with high-value items
        var highValueOrders = orders
            .Where(o => o.Items.Any(item => item.UnitPrice > 100))
            .Select(o => new
            {
                o.Id,
                o.CustomerId,
                o.Total,
                HighValueItems = o.Items
                    .Where(item => item.UnitPrice > 100)
                    .Select(item => new { item.ProductName, item.UnitPrice })
                    .ToList()
            });
    }
}
```

### Text Processing Example

```csharp
public class TextAnalyzer
{
    public static Dictionary<string, int> AnalyzeText(string text)
    {
        return text
            .ToLower()
            .Split(new[] { ' ', '.', ',', '!', '?', ';', ':', '\n', '\r', '\t' },
                   StringSplitOptions.RemoveEmptyEntries)
            .Where(word => word.Length > 2) // Ignore short words
            .GroupBy(word => word)
            .ToDictionary(g => g.Key, g => g.Count());
    }

    public static IEnumerable<string> FindLongestWords(string text, int count = 10)
    {
        return text
            .Split(new[] { ' ', '.', ',', '!', '?', ';', ':', '\n', '\r', '\t' },
                   StringSplitOptions.RemoveEmptyEntries)
            .Select(word => word.Trim().ToLower())
            .Distinct()
            .OrderByDescending(word => word.Length)
            .Take(count);
    }

    public static double CalculateAverageWordLength(string text)
    {
        return text
            .Split(new[] { ' ', '.', ',', '!', '?', ';', ':', '\n', '\r', '\t' },
                   StringSplitOptions.RemoveEmptyEntries)
            .Where(word => !string.IsNullOrWhiteSpace(word))
            .Average(word => word.Trim().Length);
    }
}
```

## Performance Considerations

### When to Use ToList() or ToArray()

```csharp
// ❌ Unnecessary materialization
var expensiveQuery = data
    .Where(item => ExpensiveOperation(item))
    .ToList() // Don't do this if you're just going to iterate once
    .Where(item => AnotherCondition(item));

// ✅ Deferred execution
var efficientQuery = data
    .Where(item => ExpensiveOperation(item))
    .Where(item => AnotherCondition(item)); // Chain operations

// ✅ Materialize when needed
var materialized = efficientQuery.ToList(); // Only when you need to iterate multiple times
```

### Parallel LINQ (PLINQ)

```csharp
var largeDataSet = Enumerable.Range(1, 10_000_000);

// Sequential processing
var sequentialResult = largeDataSet
    .Where(n => IsPrime(n))
    .ToList();

// Parallel processing
var parallelResult = largeDataSet
    .AsParallel()
    .Where(n => IsPrime(n))
    .ToList();

// Control parallelism
var controlledParallel = largeDataSet
    .AsParallel()
    .WithDegreeOfParallelism(Environment.ProcessorCount)
    .Where(n => IsPrime(n))
    .ToList();

bool IsPrime(int n)
{
    if (n < 2) return false;
    for (int i = 2; i <= Math.Sqrt(n); i++)
    {
        if (n % i == 0) return false;
    }
    return true;
}
```

## Best Practices

1. **Use deferred execution**: Don't call `ToList()` or `ToArray()` unless necessary
2. **Chain operations**: Combine multiple LINQ operations for efficiency
3. **Use appropriate data structures**: Consider `HashSet<T>` for membership tests
4. **Avoid N+1 queries**: Be careful with nested queries and database access
5. **Use AsParallel() wisely**: Only for CPU-intensive operations on large datasets
6. **Prefer method syntax**: Generally more readable and composable
7. **Use var for complex anonymous types**: Improves readability

## Key Advantages over Java Streams

1. **Query Syntax**: SQL-like syntax for complex queries
2. **Deferred Execution**: Queries are not executed until enumerated
3. **Expression Trees**: Queries can be analyzed and transformed (especially in Entity Framework)
4. **Better Integration**: Deep integration with C# language features
5. **More Operators**: Richer set of built-in operators
6. **Anonymous Types**: Easy creation of ad-hoc data structures

## Next Steps

Continue to [Delegates, Events, and Lambda Expressions](06-delegates-events.md) to learn about function pointers and event-driven programming in C#.
