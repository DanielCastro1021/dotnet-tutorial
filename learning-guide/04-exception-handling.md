# Exception Handling in C#

## Overview

C#'s exception handling is very similar to Java's, with try-catch-finally blocks, custom exceptions, and a rich hierarchy of built-in exception types. This guide covers exception handling patterns and best practices.

## Basic Exception Handling

### Try-Catch-Finally Structure

```csharp
// Basic try-catch (same as Java)
try
{
    int result = 10 / 0;
}
catch (DivideByZeroException ex)
{
    Console.WriteLine($"Division by zero: {ex.Message}");
}
catch (Exception ex)
{
    Console.WriteLine($"General error: {ex.Message}");
}
finally
{
    Console.WriteLine("This always executes");
}
```

### Exception Filters (C# 6.0+)

```csharp
// Exception filters - unique to C#
try
{
    ProcessData(data);
}
catch (ArgumentException ex) when (ex.ParamName == "userId")
{
    Console.WriteLine("Invalid user ID provided");
}
catch (ArgumentException ex) when (ex.ParamName == "email")
{
    Console.WriteLine("Invalid email format");
}
catch (Exception ex) when (LogException(ex))
{
    // This catch will never execute because LogException returns false
    // But the exception will be logged
}

private bool LogException(Exception ex)
{
    // Log the exception
    Console.WriteLine($"Logged: {ex}");
    return false; // Never catch, just log
}
```

## Common .NET Exception Types

### System Exception Hierarchy

```csharp
// ArgumentException family
public void ProcessUser(string name, int age)
{
    if (string.IsNullOrEmpty(name))
        throw new ArgumentNullException(nameof(name), "Name cannot be null or empty");

    if (age < 0)
        throw new ArgumentOutOfRangeException(nameof(age), age, "Age cannot be negative");

    if (name.Length > 100)
        throw new ArgumentException("Name too long", nameof(name));
}

// InvalidOperationException
public class BankAccount
{
    private decimal _balance;
    private bool _isActive = true;

    public void Withdraw(decimal amount)
    {
        if (!_isActive)
            throw new InvalidOperationException("Cannot withdraw from inactive account");

        if (amount > _balance)
            throw new InvalidOperationException("Insufficient funds");

        _balance -= amount;
    }
}

// NotImplementedException
public virtual void OptionalMethod()
{
    throw new NotImplementedException("This method should be overridden");
}

// NotSupportedException
public void ReadOnlyOperation()
{
    throw new NotSupportedException("This collection is read-only");
}
```

### Common Exception Types Comparison

| Java                            | C#                          | Usage                   |
| ------------------------------- | --------------------------- | ----------------------- |
| `IllegalArgumentException`      | `ArgumentException`         | Invalid argument        |
| `NullPointerException`          | `NullReferenceException`    | Null reference access   |
| `IndexOutOfBoundsException`     | `IndexOutOfRangeException`  | Array/collection bounds |
| `IllegalStateException`         | `InvalidOperationException` | Invalid state           |
| `UnsupportedOperationException` | `NotSupportedException`     | Unsupported operation   |
| `RuntimeException`              | `SystemException`           | Runtime errors          |

## Custom Exceptions

### Creating Custom Exception Classes

```csharp
// Basic custom exception
public class ValidationException : Exception
{
    public ValidationException() { }

    public ValidationException(string message) : base(message) { }

    public ValidationException(string message, Exception innerException)
        : base(message, innerException) { }
}

// Advanced custom exception with additional properties
public class BusinessRuleException : Exception
{
    public string RuleName { get; }
    public object AttemptedValue { get; }
    public string EntityType { get; }

    public BusinessRuleException(string ruleName, object attemptedValue, string entityType)
        : base($"Business rule '{ruleName}' violated for {entityType}")
    {
        RuleName = ruleName;
        AttemptedValue = attemptedValue;
        EntityType = entityType;
    }

    public BusinessRuleException(string ruleName, object attemptedValue, string entityType, Exception innerException)
        : base($"Business rule '{ruleName}' violated for {entityType}", innerException)
    {
        RuleName = ruleName;
        AttemptedValue = attemptedValue;
        EntityType = entityType;
    }
}
```

### Exception with Validation Details

```csharp
public class ValidationException : Exception
{
    public Dictionary<string, List<string>> ValidationErrors { get; }

    public ValidationException() : this(new Dictionary<string, List<string>>()) { }

    public ValidationException(Dictionary<string, List<string>> validationErrors)
        : base("One or more validation errors occurred")
    {
        ValidationErrors = validationErrors;
    }

    public ValidationException(string field, string error)
        : this(new Dictionary<string, List<string>> { { field, new List<string> { error } } }) { }

    public void AddError(string field, string error)
    {
        if (!ValidationErrors.ContainsKey(field))
            ValidationErrors[field] = new List<string>();

        ValidationErrors[field].Add(error);
    }

    public override string ToString()
    {
        var errors = ValidationErrors
            .SelectMany(kvp => kvp.Value.Select(error => $"{kvp.Key}: {error}"))
            .ToArray();

        return $"{Message}\n{string.Join("\n", errors)}";
    }
}
```

## Exception Handling Patterns

### Repository Pattern with Exception Handling

```csharp
public class UserRepository
{
    private readonly Dictionary<int, User> _users = new();

    public User GetUser(int id)
    {
        try
        {
            if (id <= 0)
                throw new ArgumentOutOfRangeException(nameof(id), "User ID must be positive");

            if (!_users.TryGetValue(id, out User user))
                throw new KeyNotFoundException($"User with ID {id} not found");

            return user;
        }
        catch (Exception ex)
        {
            // Log the exception
            LogError($"Error retrieving user {id}", ex);
            throw; // Re-throw to preserve stack trace
        }
    }

    public async Task<User> GetUserAsync(int id)
    {
        try
        {
            // Simulate async operation
            await Task.Delay(100);
            return GetUser(id);
        }
        catch (KeyNotFoundException)
        {
            // Handle specific exception
            return null; // or return a default user
        }
        catch (Exception ex)
        {
            // Log and wrap in more specific exception
            throw new DataAccessException($"Failed to retrieve user {id}", ex);
        }
    }

    private void LogError(string message, Exception ex)
    {
        Console.WriteLine($"ERROR: {message} - {ex}");
    }
}
```

### Service Layer Exception Handling

```csharp
public class UserService
{
    private readonly UserRepository _userRepository;
    private readonly ILogger<UserService> _logger;

    public UserService(UserRepository userRepository, ILogger<UserService> logger)
    {
        _userRepository = userRepository;
        _logger = logger;
    }

    public Result<User> CreateUser(string name, string email, int age)
    {
        try
        {
            ValidateUserInput(name, email, age);

            var user = new User
            {
                Name = name,
                Email = email,
                Age = age,
                CreatedAt = DateTime.UtcNow
            };

            return Result<User>.Success(user);
        }
        catch (ValidationException ex)
        {
            _logger.LogWarning("User validation failed: {Errors}", ex.ValidationErrors);
            return Result<User>.Failure(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error creating user");
            return Result<User>.Failure("An unexpected error occurred");
        }
    }

    private void ValidateUserInput(string name, string email, int age)
    {
        var validationErrors = new Dictionary<string, List<string>>();

        if (string.IsNullOrWhiteSpace(name))
            validationErrors.Add(nameof(name), new List<string> { "Name is required" });

        if (string.IsNullOrWhiteSpace(email) || !IsValidEmail(email))
            validationErrors.Add(nameof(email), new List<string> { "Valid email is required" });

        if (age < 0 || age > 150)
            validationErrors.Add(nameof(age), new List<string> { "Age must be between 0 and 150" });

        if (validationErrors.Any())
            throw new ValidationException(validationErrors);
    }

    private bool IsValidEmail(string email)
    {
        // Simple email validation
        return email.Contains("@") && email.Contains(".");
    }
}
```

### Result Pattern (Alternative to Exceptions)

```csharp
public class Result<T>
{
    public bool IsSuccess { get; }
    public T Value { get; }
    public string Error { get; }
    public Exception Exception { get; }

    private Result(bool isSuccess, T value, string error, Exception exception = null)
    {
        IsSuccess = isSuccess;
        Value = value;
        Error = error;
        Exception = exception;
    }

    public static Result<T> Success(T value) => new(true, value, null);
    public static Result<T> Failure(string error) => new(false, default(T), error);
    public static Result<T> Failure(string error, Exception exception) => new(false, default(T), error, exception);

    public TResult Match<TResult>(Func<T, TResult> onSuccess, Func<string, TResult> onFailure)
    {
        return IsSuccess ? onSuccess(Value) : onFailure(Error);
    }
}

// Usage
public Result<decimal> Divide(decimal dividend, decimal divisor)
{
    if (divisor == 0)
        return Result<decimal>.Failure("Division by zero is not allowed");

    return Result<decimal>.Success(dividend / divisor);
}

// Client code
var result = Divide(10, 0);
var message = result.Match(
    onSuccess: value => $"Result: {value}",
    onFailure: error => $"Error: {error}"
);
```

## Exception Handling in Async/Await

### Async Exception Handling

```csharp
public class AsyncExceptionDemo
{
    public async Task<string> ProcessDataAsync(string data)
    {
        try
        {
            // Multiple async operations
            string validated = await ValidateDataAsync(data);
            string processed = await ProcessValidDataAsync(validated);
            await SaveResultAsync(processed);

            return processed;
        }
        catch (ValidationException ex)
        {
            // Handle validation errors
            throw new ProcessingException("Data validation failed", ex);
        }
        catch (HttpRequestException ex)
        {
            // Handle network errors
            throw new ProcessingException("Network error during processing", ex);
        }
        catch (Exception ex)
        {
            // Log unexpected errors
            LogUnexpectedError(ex);
            throw; // Re-throw to preserve stack trace
        }
    }

    public async Task<List<string>> ProcessMultipleAsync(IEnumerable<string> dataItems)
    {
        var results = new List<string>();
        var errors = new List<Exception>();

        // Process items concurrently
        var tasks = dataItems.Select(async item =>
        {
            try
            {
                return await ProcessDataAsync(item);
            }
            catch (Exception ex)
            {
                errors.Add(new ProcessingException($"Failed to process item: {item}", ex));
                return null;
            }
        });

        var processedResults = await Task.WhenAll(tasks);

        // Collect successful results
        results.AddRange(processedResults.Where(r => r != null));

        // Handle errors
        if (errors.Any())
        {
            throw new AggregateException("Some items failed to process", errors);
        }

        return results;
    }

    private async Task<string> ValidateDataAsync(string data)
    {
        await Task.Delay(100); // Simulate async validation
        if (string.IsNullOrWhiteSpace(data))
            throw new ValidationException("Data cannot be empty");
        return data.Trim();
    }

    private async Task<string> ProcessValidDataAsync(string data)
    {
        await Task.Delay(200); // Simulate async processing
        return data.ToUpper();
    }

    private async Task SaveResultAsync(string result)
    {
        await Task.Delay(50); // Simulate async save
        // Could throw IOException, etc.
    }

    private void LogUnexpectedError(Exception ex)
    {
        Console.WriteLine($"Unexpected error: {ex}");
    }
}
```

## Global Exception Handling

### ASP.NET Core Global Exception Handler

```csharp
public class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;

    public GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An unhandled exception occurred");
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        context.Response.ContentType = "application/json";

        var response = exception switch
        {
            ValidationException valEx => new
            {
                StatusCode = 400,
                Message = "Validation failed",
                Errors = valEx.ValidationErrors
            },
            KeyNotFoundException => new
            {
                StatusCode = 404,
                Message = "Resource not found"
            },
            UnauthorizedAccessException => new
            {
                StatusCode = 401,
                Message = "Unauthorized access"
            },
            _ => new
            {
                StatusCode = 500,
                Message = "An error occurred while processing your request"
            }
        };

        context.Response.StatusCode = response.StatusCode;
        await context.Response.WriteAsync(JsonSerializer.Serialize(response));
    }
}
```

## Exception Handling Best Practices

### Do's and Don'ts

```csharp
// ❌ DON'T: Catch and ignore exceptions
try
{
    RiskyOperation();
}
catch (Exception)
{
    // Silent failure - BAD!
}

// ✅ DO: Handle specific exceptions appropriately
try
{
    RiskyOperation();
}
catch (SpecificException ex)
{
    LogError("Specific error occurred", ex);
    // Handle appropriately
}

// ❌ DON'T: Throw System.Exception
public void BadMethod()
{
    throw new Exception("Something went wrong"); // Too generic
}

// ✅ DO: Throw specific exceptions
public void GoodMethod()
{
    throw new InvalidOperationException("Operation not allowed in current state");
}

// ❌ DON'T: Lose stack trace
try
{
    RiskyOperation();
}
catch (Exception ex)
{
    throw ex; // Loses original stack trace
}

// ✅ DO: Preserve stack trace
try
{
    RiskyOperation();
}
catch (Exception ex)
{
    LogError("Error in operation", ex);
    throw; // Preserves original stack trace
}

// ✅ DO: Use exception filters for conditional handling
try
{
    ProcessData(data);
}
catch (HttpRequestException ex) when (ex.Message.Contains("timeout"))
{
    // Handle timeout specifically
    RetryOperation();
}
catch (HttpRequestException ex)
{
    // Handle other HTTP exceptions
    throw new ServiceUnavailableException("External service error", ex);
}
```

### Validation Helper Class

```csharp
public static class Guard
{
    public static void NotNull<T>(T value, string paramName) where T : class
    {
        if (value == null)
            throw new ArgumentNullException(paramName);
    }

    public static void NotNullOrEmpty(string value, string paramName)
    {
        if (string.IsNullOrEmpty(value))
            throw new ArgumentException("Value cannot be null or empty", paramName);
    }

    public static void InRange(int value, int min, int max, string paramName)
    {
        if (value < min || value > max)
            throw new ArgumentOutOfRangeException(paramName, value,
                $"Value must be between {min} and {max}");
    }

    public static void IsTrue(bool condition, string message)
    {
        if (!condition)
            throw new ArgumentException(message);
    }
}

// Usage
public void ProcessUser(User user, int age)
{
    Guard.NotNull(user, nameof(user));
    Guard.InRange(age, 0, 150, nameof(age));
    Guard.NotNullOrEmpty(user.Name, nameof(user.Name));

    // Process user...
}
```

## Testing Exception Handling

### Unit Testing Exceptions

```csharp
[Test]
public void Divide_ByZero_ThrowsDivideByZeroException()
{
    // Arrange
    var calculator = new Calculator();

    // Act & Assert
    Assert.Throws<DivideByZeroException>(() => calculator.Divide(10, 0));
}

[Test]
public void ProcessUser_NullUser_ThrowsArgumentNullException()
{
    // Arrange
    var service = new UserService();

    // Act & Assert
    var exception = Assert.Throws<ArgumentNullException>(() => service.ProcessUser(null));
    Assert.AreEqual("user", exception.ParamName);
}

[Test]
public async Task ProcessDataAsync_InvalidData_ThrowsValidationException()
{
    // Arrange
    var service = new DataService();
    var invalidData = "";

    // Act & Assert
    var exception = await Assert.ThrowsAsync<ValidationException>(
        () => service.ProcessDataAsync(invalidData));

    Assert.Contains("Data cannot be empty", exception.Message);
}
```

## Key Differences from Java

1. **Exception Filters**: `when` keyword for conditional exception handling
2. **No Checked Exceptions**: All exceptions are unchecked (like RuntimeException)
3. **using Statement**: Automatic resource disposal (similar to try-with-resources)
4. **AggregateException**: For handling multiple exceptions from parallel operations
5. **ExceptionDispatchInfo**: For preserving stack traces when rethrowing

## Performance Considerations

1. **Exceptions are Expensive**: Don't use for control flow
2. **Use Result Pattern**: For expected failure scenarios
3. **Avoid Deep Exception Hierarchies**: Keep custom exceptions simple
4. **Cache Exception Messages**: For frequently thrown exceptions
5. **Consider Exception Filters**: More efficient than catch-rethrow

## Next Steps

Continue to [LINQ and Functional Programming](05-linq-functional.md) to learn about query syntax and functional programming concepts in C#.
