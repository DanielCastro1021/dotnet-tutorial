# C# and .NET Learning Guide for Java Developers

Welcome to your comprehensive guide for transitioning from Java to C# and .NET! This guide is structured to leverage your existing Java knowledge while highlighting key differences and .NET-specific concepts.

## Learning Path Overview

### Foundation Level

1. **[C# Language Basics](01-csharp-basics.md)** - Core language syntax and features
2. **[Object-Oriented Programming in C#](02-oop-concepts.md)** - Classes, inheritance, polymorphism
3. **[Collections and Generics](03-collections-generics.md)** - Data structures and type safety
4. **[Exception Handling](04-exception-handling.md)** - Error management patterns

### Intermediate Level

5. **[LINQ and Functional Programming](05-linq-functional.md)** - Query syntax and functional concepts
6. **[Delegates, Events, and Lambda Expressions](06-delegates-events.md)** - Function pointers and event-driven programming
7. **[Asynchronous Programming](07-async-programming.md)** - async/await patterns
8. **[Memory Management and GC](08-memory-management.md)** - Garbage collection and memory optimization

### Framework and Ecosystem

9. **[.NET Framework vs .NET Core vs .NET 5+](09-dotnet-versions.md)** - Understanding the ecosystem
10. **[Package Management with NuGet](10-nuget-packages.md)** - Dependency management
11. **[Project Structure and Build System](11-project-structure.md)** - MSBuild, csproj files
12. **[Configuration and Dependency Injection](12-configuration-di.md)** - Modern .NET patterns

### Web Development

13. **[ASP.NET Core Basics](13-aspnet-core-basics.md)** - Web API and MVC
14. **[Entity Framework Core](14-entity-framework.md)** - ORM and database access
15. **[Authentication and Authorization](15-auth-security.md)** - Security patterns

### Advanced Topics

16. **[Testing in .NET](16-testing.md)** - Unit testing, integration testing
17. **[Performance and Diagnostics](17-performance.md)** - Profiling and optimization
18. **[Deployment and DevOps](18-deployment-devops.md)** - CI/CD and containerization

## Java vs C# Quick Reference

| Concept           | Java                                     | C#                                 |
| ----------------- | ---------------------------------------- | ---------------------------------- |
| Package/Namespace | `package com.example`                    | `namespace Example`                |
| Import/Using      | `import java.util.*`                     | `using System.Collections.Generic` |
| Main Method       | `public static void main(String[] args)` | `static void Main(string[] args)`  |
| String Type       | `String`                                 | `string`                           |
| Array Declaration | `int[] array = new int[5]`               | `int[] array = new int[5]`         |
| Generics          | `List<String>`                           | `List<string>`                     |
| Properties        | Getter/Setter methods                    | `{ get; set; }`                    |
| Nullable Types    | `Optional<T>`                            | `T?`                               |

## Recommended Study Schedule

- **Week 1-2**: Foundation Level (Topics 1-4)
- **Week 3-4**: Intermediate Level (Topics 5-8)
- **Week 5-6**: Framework and Ecosystem (Topics 9-12)
- **Week 7-8**: Web Development (Topics 13-15)
- **Week 9-10**: Advanced Topics (Topics 16-18)

## Hands-On Practice Projects

Each topic includes practical exercises. Consider building:

1. Console calculator application
2. REST API with database
3. Web application with authentication
4. Unit testing suite

Start with the [C# Language Basics](01-csharp-basics.md) to begin your journey!
