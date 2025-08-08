# C# Language Basics for Java Developers

## Overview

This guide covers C# syntax and basic language features, highlighting similarities and differences with Java.

## Data Types and Variables

### Primitive Types Comparison

| Java      | C#        | Notes                 |
| --------- | --------- | --------------------- |
| `byte`    | `byte`    | Same (8-bit)          |
| `short`   | `short`   | Same (16-bit)         |
| `int`     | `int`     | Same (32-bit)         |
| `long`    | `long`    | Same (64-bit)         |
| `float`   | `float`   | Same (32-bit)         |
| `double`  | `double`  | Same (64-bit)         |
| `boolean` | `bool`    | Different name        |
| `char`    | `char`    | Same (16-bit Unicode) |
| -         | `decimal` | C#-specific (128-bit) |

### Variable Declaration

```csharp
// Explicit typing (like Java)
int number = 42;
string message = "Hello World";

// Implicit typing (C# feature)
var implicitInt = 42;           // Compiler infers int
var implicitString = "Hello";   // Compiler infers string

// Nullable types (major difference from Java)
int? nullableInt = null;        // int that can be null
string? nullableString = null;  // string that can be null (C# 8.0+)
```

## Strings

### String Features

```csharp
// String interpolation (similar to Java's formatted strings)
string name = "John";
int age = 30;
string message = $"Hello {name}, you are {age} years old";

// Verbatim strings (for paths, regex, etc.)
string path = @"C:\Users\John\Documents";

// Raw strings (C# 11+)
string json = """
    {
        "name": "John",
        "age": 30
    }
    """;
```

## Properties vs Getters/Setters

### Java Style

```java
public class Person {
    private String name;

    public String getName() {
        return name;
    }

    public void setName(String name) {
        this.name = name;
    }
}
```

### C# Style

```csharp
public class Person
{
    // Auto-implemented property
    public string Name { get; set; }

    // Property with backing field
    private string _name;
    public string Name2
    {
        get { return _name; }
        set { _name = value; }
    }

    // Read-only property
    public string ReadOnlyName { get; }

    // Property with validation
    private int _age;
    public int Age
    {
        get { return _age; }
        set
        {
            if (value >= 0)
                _age = value;
            else
                throw new ArgumentException("Age cannot be negative");
        }
    }
}
```

## Methods and Parameters

### Method Declaration

```csharp
// Basic method (similar to Java)
public int Add(int a, int b)
{
    return a + b;
}

// Optional parameters (not available in Java)
public void PrintMessage(string message, string prefix = "INFO")
{
    Console.WriteLine($"{prefix}: {message}");
}

// Named parameters
PrintMessage(prefix: "ERROR", message: "Something went wrong");

// params keyword (similar to Java varargs)
public int Sum(params int[] numbers)
{
    return numbers.Sum();
}

// Usage: Sum(1, 2, 3, 4, 5);
```

### Method Overloading

```csharp
public class Calculator
{
    public int Add(int a, int b) => a + b;
    public double Add(double a, double b) => a + b;
    public string Add(string a, string b) => a + b;
}
```

## Control Flow

### Conditional Statements

```csharp
// if-else (same as Java)
if (condition)
{
    // do something
}
else if (otherCondition)
{
    // do something else
}
else
{
    // default action
}

// switch statement (enhanced in C#)
string result = day switch
{
    "Monday" => "Start of work week",
    "Friday" => "TGIF!",
    "Saturday" or "Sunday" => "Weekend!",
    _ => "Regular day"
};

// Pattern matching switch
string Describe(object obj) => obj switch
{
    int i when i > 0 => "Positive integer",
    int i when i < 0 => "Negative integer",
    string s => $"String with length {s.Length}",
    null => "Null value",
    _ => "Unknown type"
};
```

### Loops

```csharp
// for loop (same as Java)
for (int i = 0; i < 10; i++)
{
    Console.WriteLine(i);
}

// foreach loop (enhanced for loop in Java)
int[] numbers = { 1, 2, 3, 4, 5 };
foreach (int number in numbers)
{
    Console.WriteLine(number);
}

// while and do-while (same as Java)
while (condition)
{
    // do something
}

do
{
    // do something
} while (condition);
```

## Namespace and Using Statements

### Java Package System

```java
package com.example.myapp;
import java.util.List;
import java.util.ArrayList;
```

### C# Namespace System

```csharp
namespace MyApp.Models
{
    using System;
    using System.Collections.Generic;

    public class Person
    {
        // class implementation
    }
}

// File-scoped namespace (C# 10+)
namespace MyApp.Models;

using System;
using System.Collections.Generic;

public class Person
{
    // class implementation
}
```

## Access Modifiers

| Java            | C#                   | Scope                        |
| --------------- | -------------------- | ---------------------------- |
| `public`        | `public`             | Accessible everywhere        |
| `protected`     | `protected`          | Same class and subclasses    |
| `private`       | `private`            | Same class only              |
| package-private | `internal`           | Same assembly                |
| -               | `protected internal` | Same assembly OR subclasses  |
| -               | `private protected`  | Same assembly AND subclasses |

## Practice Exercises

### Exercise 1: Basic Calculator

Create a console calculator that performs basic operations:

```csharp
public class Calculator
{
    public double Add(double a, double b) => a + b;
    public double Subtract(double a, double b) => a - b;
    public double Multiply(double a, double b) => a * b;
    public double Divide(double a, double b) => b != 0 ? a / b : throw new DivideByZeroException();
}
```

### Exercise 2: Person Class with Properties

```csharp
public class Person
{
    public string FirstName { get; set; }
    public string LastName { get; set; }
    public DateTime BirthDate { get; set; }

    public string FullName => $"{FirstName} {LastName}";
    public int Age => DateTime.Now.Year - BirthDate.Year;

    public void Introduce()
    {
        Console.WriteLine($"Hi, I'm {FullName} and I'm {Age} years old.");
    }
}
```

### Exercise 3: String Manipulation

```csharp
public static class StringHelper
{
    public static bool IsPalindrome(string input)
    {
        var cleaned = input.ToLower().Replace(" ", "");
        var reversed = new string(cleaned.Reverse().ToArray());
        return cleaned == reversed;
    }

    public static string Capitalize(string input)
    {
        if (string.IsNullOrEmpty(input)) return input;
        return char.ToUpper(input[0]) + input.Substring(1).ToLower();
    }
}
```

## Key Takeaways for Java Developers

1. **Properties**: Use properties instead of getter/setter methods
2. **Nullable Types**: C# has explicit nullable reference types
3. **String Interpolation**: Use `$"..."` for string formatting
4. **var Keyword**: Implicit typing for cleaner code
5. **Pattern Matching**: More powerful switch expressions
6. **Namespace**: Similar to packages but with different syntax
7. **Access Modifiers**: Additional `internal` modifier for assembly-level access

## Next Steps

Continue to [Object-Oriented Programming in C#](02-oop-concepts.md) to learn about classes, inheritance, and polymorphism in C#.
