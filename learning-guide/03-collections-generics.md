# Collections and Generics in C#

## Overview

C#'s collection framework is similar to Java's but with some key differences and additional features. This guide covers the main collection types, generics, and LINQ integration.

## Generic Collections Overview

### Comparison with Java Collections

| Java            | C#                | Notes                |
| --------------- | ----------------- | -------------------- |
| `List<T>`       | `List<T>`         | Dynamic array        |
| `HashSet<T>`    | `HashSet<T>`      | Unique elements      |
| `HashMap<K,V>`  | `Dictionary<K,V>` | Key-value pairs      |
| `LinkedList<T>` | `LinkedList<T>`   | Doubly-linked list   |
| `ArrayList`     | `List<object>`    | Non-generic (avoid)  |
| `Vector`        | -                 | No direct equivalent |
| `Stack<T>`      | `Stack<T>`        | LIFO collection      |
| `Queue<T>`      | `Queue<T>`        | FIFO collection      |

## List<T> - Dynamic Arrays

### Basic Operations

```csharp
using System;
using System.Collections.Generic;

// Creating lists
var numbers = new List<int> { 1, 2, 3, 4, 5 };
var names = new List<string>();

// Adding elements
numbers.Add(6);
numbers.AddRange(new[] { 7, 8, 9 });
names.AddRange(new[] { "Alice", "Bob", "Charlie" });

// Accessing elements
int first = numbers[0];
string lastName = names[^1]; // C# 8.0+ index from end

// Inserting elements
numbers.Insert(0, 0); // Insert at beginning
names.Insert(1, "David"); // Insert at index 1

// Removing elements
numbers.Remove(5); // Remove first occurrence
numbers.RemoveAt(0); // Remove at index
names.RemoveAll(name => name.StartsWith("A")); // Remove with condition

// Checking existence
bool hasThree = numbers.Contains(3);
int indexOfBob = names.IndexOf("Bob");

// Size and capacity
int count = numbers.Count;
int capacity = numbers.Capacity;
```

### Advanced List Operations

```csharp
var people = new List<Person>
{
    new Person("Alice", 25),
    new Person("Bob", 30),
    new Person("Charlie", 35)
};

// Sorting
people.Sort((p1, p2) => p1.Age.CompareTo(p2.Age));
// Or using LINQ
people = people.OrderBy(p => p.Age).ToList();

// Finding elements
Person? firstAdult = people.Find(p => p.Age >= 18);
Person? lastSenior = people.FindLast(p => p.Age >= 65);
List<Person> adults = people.FindAll(p => p.Age >= 18);

// Conversion
string[] nameArray = people.Select(p => p.Name).ToArray();
```

## Dictionary<TKey, TValue> - Key-Value Pairs

### Basic Dictionary Operations

```csharp
// Creating dictionaries
var scores = new Dictionary<string, int>
{
    {"Alice", 95},
    {"Bob", 87},
    {"Charlie", 92}
};

// Adding elements
scores.Add("David", 88);
scores["Eve"] = 91; // Adds or updates

// Accessing elements
int aliceScore = scores["Alice"];

// Safe access
if (scores.TryGetValue("Frank", out int frankScore))
{
    Console.WriteLine($"Frank's score: {frankScore}");
}
else
{
    Console.WriteLine("Frank not found");
}

// Checking existence
bool hasAlice = scores.ContainsKey("Alice");
bool hasScore90 = scores.ContainsValue(90);

// Removing elements
scores.Remove("Bob");

// Iterating
foreach (var kvp in scores)
{
    Console.WriteLine($"{kvp.Key}: {kvp.Value}");
}

// Keys and values
var names = scores.Keys.ToList();
var values = scores.Values.ToList();
```

### Advanced Dictionary Features

```csharp
// Custom equality comparer
var caseInsensitiveDict = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
caseInsensitiveDict["alice"] = 95;
Console.WriteLine(caseInsensitiveDict["ALICE"]); // 95

// Dictionary with complex keys
var coordinateValues = new Dictionary<(int x, int y), string>
{
    {(0, 0), "Origin"},
    {(1, 1), "Diagonal"},
    {(-1, -1), "Opposite diagonal"}
};

// Dictionary initialization (C# 6.0+)
var colorCodes = new Dictionary<string, string>
{
    ["Red"] = "#FF0000",
    ["Green"] = "#00FF00",
    ["Blue"] = "#0000FF"
};
```

## HashSet<T> - Unique Collections

### Basic HashSet Operations

```csharp
// Creating hash sets
var uniqueNumbers = new HashSet<int> { 1, 2, 3, 2, 1 }; // {1, 2, 3}
var fruits = new HashSet<string>();

// Adding elements
fruits.Add("Apple");
fruits.Add("Banana");
fruits.Add("Apple"); // Won't be added (duplicate)

// Set operations
var set1 = new HashSet<int> { 1, 2, 3, 4 };
var set2 = new HashSet<int> { 3, 4, 5, 6 };

// Union
var union = new HashSet<int>(set1);
union.UnionWith(set2); // {1, 2, 3, 4, 5, 6}

// Intersection
var intersection = new HashSet<int>(set1);
intersection.IntersectWith(set2); // {3, 4}

// Difference
var difference = new HashSet<int>(set1);
difference.ExceptWith(set2); // {1, 2}

// Subset/Superset checks
bool isSubset = set1.IsSubsetOf(set2);
bool isSuperset = set1.IsSupersetOf(set2);
```

## Stack<T> and Queue<T>

### Stack (LIFO - Last In, First Out)

```csharp
var stack = new Stack<string>();

// Push elements
stack.Push("First");
stack.Push("Second");
stack.Push("Third");

// Peek at top element
string top = stack.Peek(); // "Third"

// Pop elements
while (stack.Count > 0)
{
    string item = stack.Pop();
    Console.WriteLine(item); // Third, Second, First
}
```

### Queue (FIFO - First In, First Out)

```csharp
var queue = new Queue<string>();

// Enqueue elements
queue.Enqueue("First");
queue.Enqueue("Second");
queue.Enqueue("Third");

// Peek at front element
string front = queue.Peek(); // "First"

// Dequeue elements
while (queue.Count > 0)
{
    string item = queue.Dequeue();
    Console.WriteLine(item); // First, Second, Third
}
```

## Specialized Collections

### SortedDictionary<TKey, TValue>

```csharp
var sortedScores = new SortedDictionary<string, int>
{
    {"Charlie", 92},
    {"Alice", 95},
    {"Bob", 87}
};

// Always maintains sorted order by key
foreach (var kvp in sortedScores)
{
    Console.WriteLine($"{kvp.Key}: {kvp.Value}");
}
// Output: Alice: 95, Bob: 87, Charlie: 92
```

### ConcurrentCollections (Thread-Safe)

```csharp
using System.Collections.Concurrent;

// Thread-safe dictionary
var concurrentDict = new ConcurrentDictionary<string, int>();
concurrentDict.TryAdd("Alice", 95);
concurrentDict.AddOrUpdate("Bob", 87, (key, oldValue) => oldValue + 5);

// Thread-safe queue
var concurrentQueue = new ConcurrentQueue<string>();
concurrentQueue.Enqueue("Item 1");
if (concurrentQueue.TryDequeue(out string result))
{
    Console.WriteLine($"Dequeued: {result}");
}
```

## Generics Deep Dive

### Generic Constraints

```csharp
// Where T must be a class
public class Repository<T> where T : class
{
    private readonly List<T> _items = new();

    public void Add(T item) => _items.Add(item);
    public IEnumerable<T> GetAll() => _items;
}

// Multiple constraints
public class ValidatedCollection<T>
    where T : class, IComparable<T>, new()
{
    private readonly List<T> _items = new();

    public void AddSorted(T item)
    {
        var index = _items.BinarySearch(item);
        if (index < 0) index = ~index;
        _items.Insert(index, item);
    }
}

// Generic methods
public static T GetDefault<T>() where T : new()
{
    return new T();
}

public static void Swap<T>(ref T a, ref T b)
{
    T temp = a;
    a = b;
    b = temp;
}
```

### Covariance and Contravariance

```csharp
// Covariance (out keyword)
public interface IProducer<out T>
{
    T Produce();
}

// Contravariance (in keyword)
public interface IConsumer<in T>
{
    void Consume(T item);
}

// Usage
IProducer<string> stringProducer = new StringProducer();
IProducer<object> objectProducer = stringProducer; // Covariant

IConsumer<object> objectConsumer = new ObjectConsumer();
IConsumer<string> stringConsumer = objectConsumer; // Contravariant
```

## Collection Initialization and C# Features

### Collection Expressions (C# 12+)

```csharp
// Collection expressions
int[] array = [1, 2, 3, 4, 5];
List<string> list = ["apple", "banana", "cherry"];
HashSet<int> set = [1, 2, 3, 2, 1]; // {1, 2, 3}

// Spread operator
int[] first = [1, 2, 3];
int[] second = [4, 5, 6];
int[] combined = [..first, ..second]; // [1, 2, 3, 4, 5, 6]
```

### Ranges and Indices (C# 8.0+)

```csharp
var numbers = new List<int> { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9 };

// Indices from end
int last = numbers[^1];      // 9
int secondLast = numbers[^2]; // 8

// Ranges
var middle = numbers[2..8];   // {2, 3, 4, 5, 6, 7}
var first3 = numbers[..3];    // {0, 1, 2}
var last3 = numbers[^3..];    // {7, 8, 9}
var copy = numbers[..];       // Complete copy
```

## Performance Considerations

### List vs Array vs LinkedList

```csharp
// Array - Best for fixed size, fast access
int[] array = new int[1000];

// List<T> - Best for dynamic size, frequent access
var list = new List<int>(1000); // Pre-allocate capacity

// LinkedList<T> - Best for frequent insertions/deletions
var linkedList = new LinkedList<int>();
```

### Dictionary vs SortedDictionary vs ConcurrentDictionary

```csharp
// Dictionary<K,V> - O(1) average access, not sorted, not thread-safe
var dict = new Dictionary<string, int>();

// SortedDictionary<K,V> - O(log n) access, sorted by key
var sortedDict = new SortedDictionary<string, int>();

// ConcurrentDictionary<K,V> - Thread-safe, slightly slower
var concurrentDict = new ConcurrentDictionary<string, int>();
```

## Practical Examples

### Example 1: Word Frequency Counter

```csharp
public static Dictionary<string, int> CountWords(string text)
{
    var wordCount = new Dictionary<string, int>();
    var words = text.ToLower()
                   .Split(' ', StringSplitOptions.RemoveEmptyEntries);

    foreach (string word in words)
    {
        if (wordCount.ContainsKey(word))
            wordCount[word]++;
        else
            wordCount[word] = 1;
    }

    return wordCount;
}

// Using LINQ for the same functionality
public static Dictionary<string, int> CountWordsLinq(string text)
{
    return text.ToLower()
               .Split(' ', StringSplitOptions.RemoveEmptyEntries)
               .GroupBy(word => word)
               .ToDictionary(g => g.Key, g => g.Count());
}
```

### Example 2: Generic Cache Implementation

```csharp
public class Cache<TKey, TValue> where TKey : notnull
{
    private readonly Dictionary<TKey, (TValue Value, DateTime Expiry)> _cache = new();
    private readonly TimeSpan _defaultExpiry;

    public Cache(TimeSpan defaultExpiry)
    {
        _defaultExpiry = defaultExpiry;
    }

    public void Set(TKey key, TValue value, TimeSpan? expiry = null)
    {
        var expiryTime = DateTime.UtcNow.Add(expiry ?? _defaultExpiry);
        _cache[key] = (value, expiryTime);
    }

    public bool TryGet(TKey key, out TValue value)
    {
        if (_cache.TryGetValue(key, out var cached))
        {
            if (cached.Expiry > DateTime.UtcNow)
            {
                value = cached.Value;
                return true;
            }
            else
            {
                _cache.Remove(key); // Remove expired item
            }
        }

        value = default(TValue);
        return false;
    }

    public void ClearExpired()
    {
        var now = DateTime.UtcNow;
        var expiredKeys = _cache
            .Where(kvp => kvp.Value.Expiry <= now)
            .Select(kvp => kvp.Key)
            .ToList();

        foreach (var key in expiredKeys)
        {
            _cache.Remove(key);
        }
    }
}
```

### Example 3: Student Grade Management System

```csharp
public class GradeManager
{
    private readonly Dictionary<string, List<double>> _studentGrades = new();
    private readonly SortedDictionary<double, HashSet<string>> _gradeRanking = new();

    public void AddGrade(string studentName, double grade)
    {
        // Add to student grades
        if (!_studentGrades.ContainsKey(studentName))
        {
            _studentGrades[studentName] = new List<double>();
        }
        _studentGrades[studentName].Add(grade);

        // Update ranking
        double average = GetAverage(studentName);
        UpdateRanking(studentName, average);
    }

    public double GetAverage(string studentName)
    {
        return _studentGrades.TryGetValue(studentName, out var grades)
            ? grades.Average()
            : 0.0;
    }

    public IEnumerable<string> GetTopStudents(int count = 10)
    {
        return _gradeRanking
            .OrderByDescending(kvp => kvp.Key)
            .SelectMany(kvp => kvp.Value)
            .Take(count);
    }

    private void UpdateRanking(string studentName, double average)
    {
        // Remove from old ranking
        var oldEntries = _gradeRanking
            .Where(kvp => kvp.Value.Contains(studentName))
            .ToList();

        foreach (var entry in oldEntries)
        {
            entry.Value.Remove(studentName);
            if (entry.Value.Count == 0)
            {
                _gradeRanking.Remove(entry.Key);
            }
        }

        // Add to new ranking
        if (!_gradeRanking.ContainsKey(average))
        {
            _gradeRanking[average] = new HashSet<string>();
        }
        _gradeRanking[average].Add(studentName);
    }
}
```

## Best Practices

1. **Choose the right collection**: Consider access patterns and performance requirements
2. **Use generics**: Avoid non-generic collections like `ArrayList`
3. **Initialize capacity**: For `List<T>` and `Dictionary<K,V>` when size is known
4. **Use `var`**: When the type is obvious from the right side
5. **Consider immutability**: Use `IReadOnlyList<T>`, `IReadOnlyDictionary<K,V>` for read-only access
6. **Thread safety**: Use concurrent collections for multi-threaded scenarios
7. **Memory efficiency**: Be aware of boxing/unboxing with `object` collections

## Key Differences from Java

1. **Properties**: Collections expose `Count` property instead of `size()` method
2. **Indexers**: Use `collection[index]` instead of `collection.get(index)`
3. **LINQ Integration**: Native query syntax for collections
4. **Nullable Value Types**: `int?` for nullable integers
5. **Collection Expressions**: Modern syntax for initializing collections
6. **Range Operators**: Built-in support for slicing collections

## Next Steps

Continue to [Exception Handling](04-exception-handling.md) to learn about error management patterns in C#.
