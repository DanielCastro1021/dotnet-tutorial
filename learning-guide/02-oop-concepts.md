# Object-Oriented Programming in C#

## Overview

C# is a fully object-oriented language with many similarities to Java, but also some unique features. This guide covers classes, inheritance, polymorphism, and C#-specific OOP concepts.

## Classes and Objects

### Basic Class Definition

```csharp
// Java style
public class Person {
    private String name;
    private int age;

    public Person(String name, int age) {
        this.name = name;
        this.age = age;
    }
}

// C# style
public class Person
{
    public string Name { get; set; }
    public int Age { get; set; }

    // Constructor
    public Person(string name, int age)
    {
        Name = name;
        Age = age;
    }

    // Primary constructor (C# 12+)
    public Person(string name, int age);
}
```

### Advanced Constructor Features

```csharp
public class Person
{
    public string Name { get; set; }
    public int Age { get; set; }
    public DateTime BirthDate { get; set; }

    // Constructor chaining
    public Person() : this("Unknown", 0) { }

    public Person(string name) : this(name, 0) { }

    public Person(string name, int age)
    {
        Name = name;
        Age = age;
        BirthDate = DateTime.Now.AddYears(-age);
    }

    // Static constructor
    static Person()
    {
        Console.WriteLine("Person class loaded");
    }
}
```

## Inheritance

### Basic Inheritance

```csharp
// Base class
public class Animal
{
    public string Name { get; set; }
    public virtual void MakeSound()
    {
        Console.WriteLine("Some generic animal sound");
    }

    // Sealed method cannot be overridden further
    public sealed virtual void Sleep()
    {
        Console.WriteLine($"{Name} is sleeping");
    }
}

// Derived class
public class Dog : Animal
{
    public string Breed { get; set; }

    // Override virtual method
    public override void MakeSound()
    {
        Console.WriteLine("Woof! Woof!");
    }

    // New method (hides base class method)
    public new void Sleep()
    {
        Console.WriteLine($"{Name} the dog is sleeping");
    }
}
```

### Abstract Classes and Methods

```csharp
public abstract class Shape
{
    public string Name { get; set; }

    // Abstract method - must be implemented
    public abstract double CalculateArea();

    // Virtual method - can be overridden
    public virtual void Display()
    {
        Console.WriteLine($"This is a {Name} with area: {CalculateArea()}");
    }

    // Concrete method
    public void PrintInfo()
    {
        Console.WriteLine($"Shape: {Name}");
    }
}

public class Rectangle : Shape
{
    public double Width { get; set; }
    public double Height { get; set; }

    public Rectangle(double width, double height)
    {
        Width = width;
        Height = height;
        Name = "Rectangle";
    }

    public override double CalculateArea()
    {
        return Width * Height;
    }
}
```

## Interfaces

### Interface Definition and Implementation

```csharp
// Interface definition
public interface IDrawable
{
    void Draw();
    void SetColor(string color);

    // Default interface implementation (C# 8.0+)
    void Reset()
    {
        SetColor("Black");
        Console.WriteLine("Object reset to default state");
    }
}

public interface IResizable
{
    void Resize(double factor);
}

// Multiple interface implementation
public class Circle : Shape, IDrawable, IResizable
{
    public double Radius { get; set; }
    public string Color { get; private set; } = "Black";

    public override double CalculateArea()
    {
        return Math.PI * Radius * Radius;
    }

    public void Draw()
    {
        Console.WriteLine($"Drawing a {Color} circle with radius {Radius}");
    }

    public void SetColor(string color)
    {
        Color = color;
    }

    public void Resize(double factor)
    {
        Radius *= factor;
    }
}
```

## Polymorphism

### Runtime Polymorphism

```csharp
public class PolymorphismDemo
{
    public static void DemonstratePolymorphism()
    {
        // Array of base class references
        Animal[] animals = {
            new Dog { Name = "Buddy", Breed = "Golden Retriever" },
            new Cat { Name = "Whiskers", Color = "Orange" },
            new Animal { Name = "Generic" }
        };

        // Polymorphic method calls
        foreach (Animal animal in animals)
        {
            animal.MakeSound(); // Calls overridden methods
        }
    }

    // Method that accepts any IDrawable
    public static void DrawShape(IDrawable drawable)
    {
        drawable.Draw();
    }
}
```

## Properties Deep Dive

### Property Types

```csharp
public class PropertyExamples
{
    // Auto-implemented property
    public string SimpleProperty { get; set; }

    // Read-only auto-property
    public string ReadOnlyProperty { get; }

    // Property with backing field
    private string _validatedProperty;
    public string ValidatedProperty
    {
        get => _validatedProperty;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("Property cannot be null or empty");
            _validatedProperty = value;
        }
    }

    // Computed property
    public string FullName => $"{FirstName} {LastName}";
    public string FirstName { get; set; }
    public string LastName { get; set; }

    // Property with different access levels
    public string PublicGetPrivateSet { get; private set; }

    // Init-only property (C# 9.0+)
    public string InitOnlyProperty { get; init; }

    // Required property (C# 11+)
    public required string RequiredProperty { get; set; }
}
```

### Property Patterns (C# 8.0+)

```csharp
public static string DescribePerson(Person person) => person switch
{
    { Age: < 13 } => "Child",
    { Age: >= 13 and < 20 } => "Teenager",
    { Age: >= 20 and < 65 } => "Adult",
    { Age: >= 65 } => "Senior",
    _ => "Unknown"
};
```

## Records (C# 9.0+)

### Record Types for Immutable Data

```csharp
// Record declaration
public record PersonRecord(string FirstName, string LastName, int Age)
{
    // Additional members
    public string FullName => $"{FirstName} {LastName}";

    // You can still add properties
    public string Email { get; init; }
}

// Usage
var person1 = new PersonRecord("John", "Doe", 30);
var person2 = person1 with { Age = 31 }; // Creates new instance with modified property

// Value equality (not reference equality)
var person3 = new PersonRecord("John", "Doe", 30);
Console.WriteLine(person1 == person3); // True - value equality

// Record classes vs record structs
public record class PersonClass(string Name, int Age); // Reference type
public record struct PersonStruct(string Name, int Age); // Value type
```

## Static Members and Classes

```csharp
public static class MathHelper
{
    // Static field
    public static readonly double Pi = 3.14159;

    // Static property
    public static DateTime CurrentTime => DateTime.Now;

    // Static method
    public static double CalculateCircleArea(double radius)
    {
        return Pi * radius * radius;
    }

    // Extension method
    public static bool IsEven(this int number)
    {
        return number % 2 == 0;
    }
}

// Usage of extension method
int number = 42;
Console.WriteLine(number.IsEven()); // True
```

## Nested Classes

```csharp
public class OuterClass
{
    private string outerField = "Outer";

    public class NestedPublicClass
    {
        public void AccessOuter(OuterClass outer)
        {
            Console.WriteLine(outer.outerField); // Can access private members
        }
    }

    private class NestedPrivateClass
    {
        // Only accessible within OuterClass
    }

    public static class NestedStaticClass
    {
        // Cannot access instance members of OuterClass
        public static void StaticMethod()
        {
            Console.WriteLine("Static nested class method");
        }
    }
}
```

## Generic Classes

```csharp
// Generic class with constraints
public class Repository<T> where T : class, new()
{
    private readonly List<T> _items = new();

    public void Add(T item)
    {
        _items.Add(item);
    }

    public T GetById(int id)
    {
        return _items.ElementAtOrDefault(id);
    }

    public IEnumerable<T> GetAll()
    {
        return _items.AsReadOnly();
    }
}

// Generic class with multiple type parameters
public class Pair<T, U>
{
    public T First { get; set; }
    public U Second { get; set; }

    public Pair(T first, U second)
    {
        First = first;
        Second = second;
    }
}
```

## Practice Exercises

### Exercise 1: Library Management System

```csharp
public abstract class LibraryItem
{
    public string Title { get; set; }
    public string Author { get; set; }
    public DateTime DateAdded { get; set; }
    public bool IsCheckedOut { get; protected set; }

    public abstract void CheckOut();
    public abstract void Return();
    public abstract void DisplayInfo();
}

public class Book : LibraryItem
{
    public string ISBN { get; set; }
    public int PageCount { get; set; }

    public override void CheckOut()
    {
        if (!IsCheckedOut)
        {
            IsCheckedOut = true;
            Console.WriteLine($"Book '{Title}' checked out.");
        }
    }

    public override void Return()
    {
        IsCheckedOut = false;
        Console.WriteLine($"Book '{Title}' returned.");
    }

    public override void DisplayInfo()
    {
        Console.WriteLine($"Book: {Title} by {Author}, ISBN: {ISBN}, Pages: {PageCount}");
    }
}
```

### Exercise 2: Shape Hierarchy with Interfaces

```csharp
public interface IShape
{
    double CalculateArea();
    double CalculatePerimeter();
    void Scale(double factor);
}

public interface IDrawable
{
    void Draw();
    string Color { get; set; }
}

public abstract class Shape : IShape
{
    public abstract double CalculateArea();
    public abstract double CalculatePerimeter();
    public abstract void Scale(double factor);

    public virtual void PrintDimensions()
    {
        Console.WriteLine($"Area: {CalculateArea():F2}, Perimeter: {CalculatePerimeter():F2}");
    }
}

public class Rectangle : Shape, IDrawable
{
    public double Width { get; set; }
    public double Height { get; set; }
    public string Color { get; set; } = "Black";

    public override double CalculateArea() => Width * Height;
    public override double CalculatePerimeter() => 2 * (Width + Height);
    public override void Scale(double factor)
    {
        Width *= factor;
        Height *= factor;
    }

    public void Draw()
    {
        Console.WriteLine($"Drawing a {Color} rectangle ({Width}x{Height})");
    }
}
```

## Key Differences from Java

1. **Properties**: Native language support instead of getter/setter methods
2. **Multiple Inheritance**: Interfaces can have default implementations
3. **Records**: Built-in support for immutable data types
4. **Extension Methods**: Add methods to existing types
5. **Partial Classes**: Split class definition across multiple files
6. **Static Classes**: Classes that cannot be instantiated
7. **Sealed Classes**: Classes that cannot be inherited (like `final` in Java)
8. **Value Types vs Reference Types**: Structs vs Classes

## Best Practices

1. Use properties instead of getter/setter methods
2. Prefer composition over inheritance
3. Use interfaces to define contracts
4. Make classes immutable when possible (use records)
5. Use abstract classes when you need to share code
6. Follow naming conventions (PascalCase for public members)
7. Use access modifiers appropriately

## Next Steps

Continue to [Collections and Generics](03-collections-generics.md) to learn about C#'s collection framework and generic programming.
