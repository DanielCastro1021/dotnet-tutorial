# Testing in .NET

## Overview

Testing is crucial for maintaining code quality and preventing regressions. This guide covers unit testing, integration testing, and testing best practices in .NET using popular frameworks like xUnit, NUnit, and MSTest.

## Unit Testing Fundamentals

### xUnit Setup and Basic Tests

```csharp
// Install packages:
// dotnet add package xunit
// dotnet add package xunit.runner.visualstudio
// dotnet add package Microsoft.NET.Test.Sdk
// dotnet add package Moq
// dotnet add package FluentAssertions

// Models for testing
public class Calculator
{
    public double Add(double a, double b) => a + b;
    public double Subtract(double a, double b) => a - b;
    public double Multiply(double a, double b) => a * b;

    public double Divide(double a, double b)
    {
        if (b == 0)
            throw new DivideByZeroException("Cannot divide by zero");
        return a / b;
    }

    public bool IsEven(int number) => number % 2 == 0;

    public int Factorial(int n)
    {
        if (n < 0)
            throw new ArgumentException("Number must be non-negative");
        if (n == 0 || n == 1)
            return 1;
        return n * Factorial(n - 1);
    }
}

// Basic unit tests
public class CalculatorTests
{
    private readonly Calculator _calculator;

    public CalculatorTests()
    {
        _calculator = new Calculator();
    }

    [Fact]
    public void Add_TwoPositiveNumbers_ReturnsCorrectSum()
    {
        // Arrange
        double a = 5;
        double b = 3;
        double expected = 8;

        // Act
        double result = _calculator.Add(a, b);

        // Assert
        Assert.Equal(expected, result);
    }

    [Fact]
    public void Add_TwoNegativeNumbers_ReturnsCorrectSum()
    {
        // Arrange
        double a = -5;
        double b = -3;
        double expected = -8;

        // Act
        double result = _calculator.Add(a, b);

        // Assert
        result.Should().Be(expected); // Using FluentAssertions
    }

    [Theory]
    [InlineData(10, 5, 2)]
    [InlineData(20, 4, 5)]
    [InlineData(15, 3, 5)]
    [InlineData(-10, 2, -5)]
    public void Divide_ValidInputs_ReturnsCorrectResult(double dividend, double divisor, double expected)
    {
        // Act
        double result = _calculator.Divide(dividend, divisor);

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void Divide_ByZero_ThrowsException()
    {
        // Arrange
        double dividend = 10;
        double divisor = 0;

        // Act & Assert
        Assert.Throws<DivideByZeroException>(() => _calculator.Divide(dividend, divisor));

        // Alternative with FluentAssertions
        Action action = () => _calculator.Divide(dividend, divisor);
        action.Should().Throw<DivideByZeroException>()
              .WithMessage("Cannot divide by zero");
    }

    [Theory]
    [InlineData(2, true)]
    [InlineData(3, false)]
    [InlineData(0, true)]
    [InlineData(-2, true)]
    [InlineData(-3, false)]
    public void IsEven_VariousNumbers_ReturnsCorrectResult(int number, bool expected)
    {
        // Act
        bool result = _calculator.IsEven(number);

        // Assert
        result.Should().Be(expected);
    }

    [Theory]
    [MemberData(nameof(FactorialTestData))]
    public void Factorial_ValidInputs_ReturnsCorrectResult(int input, int expected)
    {
        // Act
        int result = _calculator.Factorial(input);

        // Assert
        result.Should().Be(expected);
    }

    public static IEnumerable<object[]> FactorialTestData =>
        new List<object[]>
        {
            new object[] { 0, 1 },
            new object[] { 1, 1 },
            new object[] { 2, 2 },
            new object[] { 3, 6 },
            new object[] { 4, 24 },
            new object[] { 5, 120 }
        };

    [Fact]
    public void Factorial_NegativeNumber_ThrowsException()
    {
        // Arrange
        int negativeNumber = -1;

        // Act & Assert
        _calculator.Invoking(c => c.Factorial(negativeNumber))
                  .Should().Throw<ArgumentException>()
                  .WithMessage("Number must be non-negative");
    }
}
```

### Testing with Mocks and Dependencies

```csharp
// Services to test
public interface IEmailService
{
    Task<bool> SendEmailAsync(string to, string subject, string body);
}

public interface IUserRepository
{
    Task<User?> GetByIdAsync(int id);
    Task<User?> GetByEmailAsync(string email);
    Task<User> CreateAsync(User user);
    Task<User> UpdateAsync(User user);
    Task<bool> DeleteAsync(int id);
    Task<bool> EmailExistsAsync(string email);
}

public interface ILogger<T>
{
    void LogInformation(string message, params object[] args);
    void LogError(Exception exception, string message, params object[] args);
}

public class User
{
    public int Id { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public bool IsActive { get; set; } = true;
}

public class UserService
{
    private readonly IUserRepository _userRepository;
    private readonly IEmailService _emailService;
    private readonly ILogger<UserService> _logger;

    public UserService(IUserRepository userRepository, IEmailService emailService, ILogger<UserService> logger)
    {
        _userRepository = userRepository;
        _emailService = emailService;
        _logger = logger;
    }

    public async Task<User?> GetUserByIdAsync(int id)
    {
        if (id <= 0)
            throw new ArgumentException("User ID must be positive", nameof(id));

        return await _userRepository.GetByIdAsync(id);
    }

    public async Task<User> CreateUserAsync(string firstName, string lastName, string email)
    {
        // Validation
        if (string.IsNullOrWhiteSpace(firstName))
            throw new ArgumentException("First name is required", nameof(firstName));

        if (string.IsNullOrWhiteSpace(lastName))
            throw new ArgumentException("Last name is required", nameof(lastName));

        if (string.IsNullOrWhiteSpace(email))
            throw new ArgumentException("Email is required", nameof(email));

        // Check if email already exists
        if (await _userRepository.EmailExistsAsync(email))
            throw new InvalidOperationException("User with this email already exists");

        var user = new User
        {
            FirstName = firstName,
            LastName = lastName,
            Email = email,
            CreatedAt = DateTime.UtcNow,
            IsActive = true
        };

        try
        {
            var createdUser = await _userRepository.CreateAsync(user);

            // Send welcome email
            await _emailService.SendEmailAsync(
                createdUser.Email,
                "Welcome!",
                $"Welcome {createdUser.FirstName} {createdUser.LastName}!"
            );

            _logger.LogInformation("User created successfully: {Email}", createdUser.Email);

            return createdUser;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create user: {Email}", email);
            throw;
        }
    }

    public async Task<User> UpdateUserAsync(int id, string firstName, string lastName)
    {
        var user = await _userRepository.GetByIdAsync(id);
        if (user == null)
            throw new NotFoundException($"User with ID {id} not found");

        user.FirstName = firstName;
        user.LastName = lastName;

        return await _userRepository.UpdateAsync(user);
    }

    public async Task<bool> DeactivateUserAsync(int id)
    {
        var user = await _userRepository.GetByIdAsync(id);
        if (user == null)
            return false;

        user.IsActive = false;
        await _userRepository.UpdateAsync(user);

        return true;
    }
}

public class NotFoundException : Exception
{
    public NotFoundException(string message) : base(message) { }
}

// Unit tests with mocking
public class UserServiceTests
{
    private readonly Mock<IUserRepository> _mockUserRepository;
    private readonly Mock<IEmailService> _mockEmailService;
    private readonly Mock<ILogger<UserService>> _mockLogger;
    private readonly UserService _userService;

    public UserServiceTests()
    {
        _mockUserRepository = new Mock<IUserRepository>();
        _mockEmailService = new Mock<IEmailService>();
        _mockLogger = new Mock<ILogger<UserService>>();
        _userService = new UserService(_mockUserRepository.Object, _mockEmailService.Object, _mockLogger.Object);
    }

    [Fact]
    public async Task GetUserByIdAsync_ValidId_ReturnsUser()
    {
        // Arrange
        int userId = 1;
        var expectedUser = new User
        {
            Id = userId,
            FirstName = "John",
            LastName = "Doe",
            Email = "john.doe@example.com"
        };

        _mockUserRepository.Setup(r => r.GetByIdAsync(userId))
                          .ReturnsAsync(expectedUser);

        // Act
        var result = await _userService.GetUserByIdAsync(userId);

        // Assert
        result.Should().NotBeNull();
        result.Should().BeEquivalentTo(expectedUser);
        _mockUserRepository.Verify(r => r.GetByIdAsync(userId), Times.Once);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-10)]
    public async Task GetUserByIdAsync_InvalidId_ThrowsArgumentException(int invalidId)
    {
        // Act & Assert
        await _userService.Invoking(s => s.GetUserByIdAsync(invalidId))
                         .Should().ThrowAsync<ArgumentException>()
                         .WithMessage("User ID must be positive*");

        _mockUserRepository.Verify(r => r.GetByIdAsync(It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task CreateUserAsync_ValidData_CreatesUserAndSendsEmail()
    {
        // Arrange
        string firstName = "Jane";
        string lastName = "Smith";
        string email = "jane.smith@example.com";

        var createdUser = new User
        {
            Id = 1,
            FirstName = firstName,
            LastName = lastName,
            Email = email,
            CreatedAt = DateTime.UtcNow,
            IsActive = true
        };

        _mockUserRepository.Setup(r => r.EmailExistsAsync(email))
                          .ReturnsAsync(false);

        _mockUserRepository.Setup(r => r.CreateAsync(It.IsAny<User>()))
                          .ReturnsAsync(createdUser);

        _mockEmailService.Setup(e => e.SendEmailAsync(email, "Welcome!", It.IsAny<string>()))
                        .ReturnsAsync(true);

        // Act
        var result = await _userService.CreateUserAsync(firstName, lastName, email);

        // Assert
        result.Should().NotBeNull();
        result.FirstName.Should().Be(firstName);
        result.LastName.Should().Be(lastName);
        result.Email.Should().Be(email);
        result.IsActive.Should().BeTrue();

        // Verify interactions
        _mockUserRepository.Verify(r => r.EmailExistsAsync(email), Times.Once);
        _mockUserRepository.Verify(r => r.CreateAsync(It.Is<User>(u =>
            u.FirstName == firstName &&
            u.LastName == lastName &&
            u.Email == email)), Times.Once);

        _mockEmailService.Verify(e => e.SendEmailAsync(
            email,
            "Welcome!",
            $"Welcome {firstName} {lastName}!"), Times.Once);

        // Verify logging
        _mockLogger.Verify(
            l => l.LogInformation("User created successfully: {Email}", email),
            Times.Once);
    }

    [Theory]
    [InlineData("", "LastName", "email@example.com", "firstName")]
    [InlineData("FirstName", "", "email@example.com", "lastName")]
    [InlineData("FirstName", "LastName", "", "email")]
    [InlineData(null, "LastName", "email@example.com", "firstName")]
    public async Task CreateUserAsync_InvalidData_ThrowsArgumentException(
        string firstName, string lastName, string email, string expectedParam)
    {
        // Act & Assert
        await _userService.Invoking(s => s.CreateUserAsync(firstName, lastName, email))
                         .Should().ThrowAsync<ArgumentException>()
                         .Where(ex => ex.ParamName == expectedParam);

        _mockUserRepository.Verify(r => r.EmailExistsAsync(It.IsAny<string>()), Times.Never);
        _mockUserRepository.Verify(r => r.CreateAsync(It.IsAny<User>()), Times.Never);
    }

    [Fact]
    public async Task CreateUserAsync_EmailAlreadyExists_ThrowsInvalidOperationException()
    {
        // Arrange
        string firstName = "John";
        string lastName = "Doe";
        string email = "existing@example.com";

        _mockUserRepository.Setup(r => r.EmailExistsAsync(email))
                          .ReturnsAsync(true);

        // Act & Assert
        await _userService.Invoking(s => s.CreateUserAsync(firstName, lastName, email))
                         .Should().ThrowAsync<InvalidOperationException>()
                         .WithMessage("User with this email already exists");

        _mockUserRepository.Verify(r => r.CreateAsync(It.IsAny<User>()), Times.Never);
        _mockEmailService.Verify(e => e.SendEmailAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task UpdateUserAsync_ExistingUser_UpdatesAndReturnsUser()
    {
        // Arrange
        int userId = 1;
        string newFirstName = "UpdatedFirst";
        string newLastName = "UpdatedLast";

        var existingUser = new User
        {
            Id = userId,
            FirstName = "OriginalFirst",
            LastName = "OriginalLast",
            Email = "user@example.com"
        };

        var updatedUser = new User
        {
            Id = userId,
            FirstName = newFirstName,
            LastName = newLastName,
            Email = "user@example.com"
        };

        _mockUserRepository.Setup(r => r.GetByIdAsync(userId))
                          .ReturnsAsync(existingUser);

        _mockUserRepository.Setup(r => r.UpdateAsync(It.IsAny<User>()))
                          .ReturnsAsync(updatedUser);

        // Act
        var result = await _userService.UpdateUserAsync(userId, newFirstName, newLastName);

        // Assert
        result.Should().NotBeNull();
        result.FirstName.Should().Be(newFirstName);
        result.LastName.Should().Be(newLastName);

        _mockUserRepository.Verify(r => r.GetByIdAsync(userId), Times.Once);
        _mockUserRepository.Verify(r => r.UpdateAsync(It.Is<User>(u =>
            u.Id == userId &&
            u.FirstName == newFirstName &&
            u.LastName == newLastName)), Times.Once);
    }

    [Fact]
    public async Task UpdateUserAsync_NonExistentUser_ThrowsNotFoundException()
    {
        // Arrange
        int userId = 999;
        string firstName = "First";
        string lastName = "Last";

        _mockUserRepository.Setup(r => r.GetByIdAsync(userId))
                          .ReturnsAsync((User?)null);

        // Act & Assert
        await _userService.Invoking(s => s.UpdateUserAsync(userId, firstName, lastName))
                         .Should().ThrowAsync<NotFoundException>()
                         .WithMessage($"User with ID {userId} not found");

        _mockUserRepository.Verify(r => r.UpdateAsync(It.IsAny<User>()), Times.Never);
    }
}
```

### Testing Async Operations and Collections

```csharp
public class AsyncOperationTests
{
    [Fact]
    public async Task ProcessDataAsync_ValidInput_ReturnsProcessedData()
    {
        // Arrange
        var inputData = new List<string> { "apple", "banana", "cherry" };
        var processor = new DataProcessor();

        // Act
        var result = await processor.ProcessDataAsync(inputData);

        // Assert
        result.Should().NotBeNull();
        result.Should().HaveCount(3);
        result.Should().Contain(item => item.Contains("processed"));
    }

    [Fact]
    public async Task ProcessDataAsync_EmptyInput_ReturnsEmptyCollection()
    {
        // Arrange
        var inputData = new List<string>();
        var processor = new DataProcessor();

        // Act
        var result = await processor.ProcessDataAsync(inputData);

        // Assert
        result.Should().NotBeNull();
        result.Should().BeEmpty();
    }

    [Fact]
    public async Task ProcessDataAsync_CancellationToken_ThrowsOperationCanceledException()
    {
        // Arrange
        var inputData = new List<string> { "item1", "item2", "item3" };
        var processor = new DataProcessor();
        var cancellationToken = new CancellationToken(canceled: true);

        // Act & Assert
        await processor.Invoking(p => p.ProcessDataAsync(inputData, cancellationToken))
                      .Should().ThrowAsync<OperationCanceledException>();
    }
}

public class DataProcessor
{
    public async Task<IEnumerable<string>> ProcessDataAsync(IEnumerable<string> data, CancellationToken cancellationToken = default)
    {
        var result = new List<string>();

        foreach (var item in data)
        {
            cancellationToken.ThrowIfCancellationRequested();

            await Task.Delay(10, cancellationToken); // Simulate async work
            result.Add($"processed-{item}");
        }

        return result;
    }
}
```

## Integration Testing

### ASP.NET Core Integration Tests

```csharp
// Install package: Microsoft.AspNetCore.Mvc.Testing

// Test Web Application Factory
public class CustomWebApplicationFactory<TStartup> : WebApplicationFactory<TStartup> where TStartup : class
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            // Remove the app's ApplicationDbContext registration
            var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(DbContextOptions<ApplicationDbContext>));
            if (descriptor != null)
            {
                services.Remove(descriptor);
            }

            // Add ApplicationDbContext using an in-memory database for testing
            services.AddDbContext<ApplicationDbContext>(options =>
            {
                options.UseInMemoryDatabase("InMemoryDbForTesting");
            });

            // Replace external services with test doubles
            services.AddScoped<IEmailService, MockEmailService>();

            var sp = services.BuildServiceProvider();

            // Create a scope to obtain a reference to the database context
            using var scope = sp.CreateScope();
            var scopedServices = scope.ServiceProvider;
            var db = scopedServices.GetRequiredService<ApplicationDbContext>();

            db.Database.EnsureCreated();

            // Seed the database with test data
            SeedTestData(db);
        });

        builder.UseEnvironment("Testing");
    }

    private static void SeedTestData(ApplicationDbContext context)
    {
        context.Users.AddRange(
            new User { Id = 1, FirstName = "John", LastName = "Doe", Email = "john@example.com", IsActive = true },
            new User { Id = 2, FirstName = "Jane", LastName = "Smith", Email = "jane@example.com", IsActive = true }
        );

        context.SaveChanges();
    }
}

public class MockEmailService : IEmailService
{
    public List<EmailMessage> SentEmails { get; } = new();

    public Task<bool> SendEmailAsync(string to, string subject, string body)
    {
        SentEmails.Add(new EmailMessage { To = to, Subject = subject, Body = body });
        return Task.FromResult(true);
    }
}

public class EmailMessage
{
    public string To { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
}

// Integration tests
public class UsersControllerIntegrationTests : IClassFixture<CustomWebApplicationFactory<Program>>
{
    private readonly CustomWebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    public UsersControllerIntegrationTests(CustomWebApplicationFactory<Program> factory)
    {
        _factory = factory;
        _client = _factory.CreateClient();
    }

    [Fact]
    public async Task GetUsers_ReturnsSuccessAndCorrectContentType()
    {
        // Act
        var response = await _client.GetAsync("/api/users");

        // Assert
        response.EnsureSuccessStatusCode();
        response.Content.Headers.ContentType?.ToString().Should().Be("application/json; charset=utf-8");
    }

    [Fact]
    public async Task GetUsers_ReturnsUsersList()
    {
        // Act
        var response = await _client.GetAsync("/api/users");
        var content = await response.Content.ReadAsStringAsync();
        var users = JsonSerializer.Deserialize<List<User>>(content, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        users.Should().NotBeNull();
        users.Should().HaveCount(2);
        users.Should().Contain(u => u.Email == "john@example.com");
        users.Should().Contain(u => u.Email == "jane@example.com");
    }

    [Fact]
    public async Task GetUser_ExistingUser_ReturnsUser()
    {
        // Arrange
        int userId = 1;

        // Act
        var response = await _client.GetAsync($"/api/users/{userId}");
        var content = await response.Content.ReadAsStringAsync();
        var user = JsonSerializer.Deserialize<User>(content, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        user.Should().NotBeNull();
        user!.Id.Should().Be(userId);
        user.Email.Should().Be("john@example.com");
    }

    [Fact]
    public async Task GetUser_NonExistentUser_ReturnsNotFound()
    {
        // Arrange
        int nonExistentUserId = 999;

        // Act
        var response = await _client.GetAsync($"/api/users/{nonExistentUserId}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task CreateUser_ValidUser_ReturnsCreatedUser()
    {
        // Arrange
        var newUser = new
        {
            FirstName = "Bob",
            LastName = "Johnson",
            Email = "bob@example.com"
        };

        var json = JsonSerializer.Serialize(newUser);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        // Act
        var response = await _client.PostAsync("/api/users", content);
        var responseContent = await response.Content.ReadAsStringAsync();
        var createdUser = JsonSerializer.Deserialize<User>(responseContent, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        createdUser.Should().NotBeNull();
        createdUser!.FirstName.Should().Be("Bob");
        createdUser.LastName.Should().Be("Johnson");
        createdUser.Email.Should().Be("bob@example.com");

        // Verify location header
        response.Headers.Location.Should().NotBeNull();
        response.Headers.Location!.ToString().Should().Contain($"/api/users/{createdUser.Id}");

        // Verify email was sent
        using var scope = _factory.Services.CreateScope();
        var emailService = scope.ServiceProvider.GetRequiredService<IEmailService>() as MockEmailService;
        emailService!.SentEmails.Should().HaveCount(1);
        emailService.SentEmails[0].To.Should().Be("bob@example.com");
        emailService.SentEmails[0].Subject.Should().Be("Welcome!");
    }

    [Fact]
    public async Task CreateUser_InvalidUser_ReturnsBadRequest()
    {
        // Arrange
        var invalidUser = new
        {
            FirstName = "", // Invalid: empty
            LastName = "Johnson",
            Email = "invalid-email" // Invalid: not an email
        };

        var json = JsonSerializer.Serialize(invalidUser);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        // Act
        var response = await _client.PostAsync("/api/users", content);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task UpdateUser_ExistingUser_ReturnsUpdatedUser()
    {
        // Arrange
        int userId = 1;
        var updateData = new
        {
            FirstName = "Johnny",
            LastName = "Doe Updated"
        };

        var json = JsonSerializer.Serialize(updateData);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        // Act
        var response = await _client.PutAsync($"/api/users/{userId}", content);
        var responseContent = await response.Content.ReadAsStringAsync();
        var updatedUser = JsonSerializer.Deserialize<User>(responseContent, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        updatedUser.Should().NotBeNull();
        updatedUser!.Id.Should().Be(userId);
        updatedUser.FirstName.Should().Be("Johnny");
        updatedUser.LastName.Should().Be("Doe Updated");
        updatedUser.Email.Should().Be("john@example.com"); // Should remain unchanged
    }

    [Fact]
    public async Task DeleteUser_ExistingUser_ReturnsNoContent()
    {
        // Arrange
        int userId = 2;

        // Act
        var response = await _client.DeleteAsync($"/api/users/{userId}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Verify user is actually deleted
        var getResponse = await _client.GetAsync($"/api/users/{userId}");
        getResponse.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
```

### Database Integration Tests

```csharp
public class UserRepositoryIntegrationTests : IDisposable
{
    private readonly ApplicationDbContext _context;
    private readonly UserRepository _repository;

    public UserRepositoryIntegrationTests()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new ApplicationDbContext(options);
        _context.Database.EnsureCreated();
        _repository = new UserRepository(_context);

        SeedTestData();
    }

    private void SeedTestData()
    {
        var users = new[]
        {
            new User { Id = 1, FirstName = "John", LastName = "Doe", Email = "john@example.com", IsActive = true },
            new User { Id = 2, FirstName = "Jane", LastName = "Smith", Email = "jane@example.com", IsActive = true },
            new User { Id = 3, FirstName = "Bob", LastName = "Johnson", Email = "bob@example.com", IsActive = false }
        };

        _context.Users.AddRange(users);
        _context.SaveChanges();
    }

    [Fact]
    public async Task GetByIdAsync_ExistingUser_ReturnsUser()
    {
        // Act
        var result = await _repository.GetByIdAsync(1);

        // Assert
        result.Should().NotBeNull();
        result!.Id.Should().Be(1);
        result.Email.Should().Be("john@example.com");
    }

    [Fact]
    public async Task GetByEmailAsync_ExistingEmail_ReturnsUser()
    {
        // Act
        var result = await _repository.GetByEmailAsync("jane@example.com");

        // Assert
        result.Should().NotBeNull();
        result!.FirstName.Should().Be("Jane");
        result.LastName.Should().Be("Smith");
    }

    [Fact]
    public async Task GetActiveUsersAsync_ReturnsOnlyActiveUsers()
    {
        // Act
        var result = await _repository.GetActiveUsersAsync();

        // Assert
        result.Should().HaveCount(2);
        result.Should().OnlyContain(u => u.IsActive);
        result.Should().Contain(u => u.Email == "john@example.com");
        result.Should().Contain(u => u.Email == "jane@example.com");
        result.Should().NotContain(u => u.Email == "bob@example.com");
    }

    [Fact]
    public async Task CreateAsync_NewUser_AddsUserToDatabase()
    {
        // Arrange
        var newUser = new User
        {
            FirstName = "Alice",
            LastName = "Brown",
            Email = "alice@example.com",
            IsActive = true
        };

        // Act
        var result = await _repository.CreateAsync(newUser);

        // Assert
        result.Should().NotBeNull();
        result.Id.Should().BeGreaterThan(0);
        result.Email.Should().Be("alice@example.com");

        // Verify it's in the database
        var userInDb = await _context.Users.FindAsync(result.Id);
        userInDb.Should().NotBeNull();
        userInDb!.Email.Should().Be("alice@example.com");
    }

    [Fact]
    public async Task UpdateAsync_ExistingUser_UpdatesUserInDatabase()
    {
        // Arrange
        var user = await _repository.GetByIdAsync(1);
        user!.FirstName = "Johnny";
        user.LastName = "Doe Updated";

        // Act
        var result = await _repository.UpdateAsync(user);

        // Assert
        result.Should().NotBeNull();
        result.FirstName.Should().Be("Johnny");
        result.LastName.Should().Be("Doe Updated");

        // Verify it's updated in the database
        var userInDb = await _context.Users.FindAsync(1);
        userInDb!.FirstName.Should().Be("Johnny");
        userInDb.LastName.Should().Be("Doe Updated");
    }

    [Fact]
    public async Task DeleteAsync_ExistingUser_RemovesUserFromDatabase()
    {
        // Act
        var result = await _repository.DeleteAsync(3);

        // Assert
        result.Should().BeTrue();

        // Verify it's removed from the database
        var userInDb = await _context.Users.FindAsync(3);
        userInDb.Should().BeNull();
    }

    [Fact]
    public async Task EmailExistsAsync_ExistingEmail_ReturnsTrue()
    {
        // Act
        var result = await _repository.EmailExistsAsync("john@example.com");

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public async Task EmailExistsAsync_NonExistingEmail_ReturnsFalse()
    {
        // Act
        var result = await _repository.EmailExistsAsync("nonexistent@example.com");

        // Assert
        result.Should().BeFalse();
    }

    public void Dispose()
    {
        _context.Dispose();
    }
}

// Repository implementation for testing
public class UserRepository : IUserRepository
{
    private readonly ApplicationDbContext _context;

    public UserRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<User?> GetByIdAsync(int id)
    {
        return await _context.Users.FindAsync(id);
    }

    public async Task<User?> GetByEmailAsync(string email)
    {
        return await _context.Users.FirstOrDefaultAsync(u => u.Email == email);
    }

    public async Task<IEnumerable<User>> GetActiveUsersAsync()
    {
        return await _context.Users.Where(u => u.IsActive).ToListAsync();
    }

    public async Task<User> CreateAsync(User user)
    {
        _context.Users.Add(user);
        await _context.SaveChangesAsync();
        return user;
    }

    public async Task<User> UpdateAsync(User user)
    {
        _context.Users.Update(user);
        await _context.SaveChangesAsync();
        return user;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var user = await _context.Users.FindAsync(id);
        if (user == null)
            return false;

        _context.Users.Remove(user);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> EmailExistsAsync(string email)
    {
        return await _context.Users.AnyAsync(u => u.Email == email);
    }
}
```

## Performance Testing

### Benchmark Testing with BenchmarkDotNet

```csharp
// Install package: BenchmarkDotNet

[MemoryDiagnoser]
[SimpleJob(RuntimeMoniker.Net80)]
public class StringConcatenationBenchmarks
{
    private readonly string[] _strings = Enumerable.Range(0, 1000).Select(i => $"String{i}").ToArray();

    [Benchmark(Baseline = true)]
    public string ConcatenateWithStringBuilder()
    {
        var sb = new StringBuilder();
        foreach (var str in _strings)
        {
            sb.Append(str);
        }
        return sb.ToString();
    }

    [Benchmark]
    public string ConcatenateWithStringJoin()
    {
        return string.Join("", _strings);
    }

    [Benchmark]
    public string ConcatenateWithLinqAggregate()
    {
        return _strings.Aggregate((current, next) => current + next);
    }

    [Benchmark]
    public string ConcatenateWithStringConcat()
    {
        return string.Concat(_strings);
    }
}

[MemoryDiagnoser]
public class CollectionPerformanceBenchmarks
{
    private readonly int[] _data = Enumerable.Range(0, 10000).ToArray();

    [Benchmark]
    public List<int> FilterWithLinqWhere()
    {
        return _data.Where(x => x % 2 == 0).ToList();
    }

    [Benchmark]
    public List<int> FilterWithForLoop()
    {
        var result = new List<int>();
        for (int i = 0; i < _data.Length; i++)
        {
            if (_data[i] % 2 == 0)
            {
                result.Add(_data[i]);
            }
        }
        return result;
    }

    [Benchmark]
    public List<int> FilterWithForeach()
    {
        var result = new List<int>();
        foreach (var item in _data)
        {
            if (item % 2 == 0)
            {
                result.Add(item);
            }
        }
        return result;
    }
}

// Program to run benchmarks
public class Program
{
    public static void Main(string[] args)
    {
        BenchmarkRunner.Run<StringConcatenationBenchmarks>();
        BenchmarkRunner.Run<CollectionPerformanceBenchmarks>();
    }
}
```

## Test Organization and Best Practices

### Test Categories and Traits

```csharp
// Custom test categories
public static class TestCategories
{
    public const string Unit = "Unit";
    public const string Integration = "Integration";
    public const string Performance = "Performance";
    public const string Smoke = "Smoke";
    public const string Regression = "Regression";
}

[Trait("Category", TestCategories.Unit)]
public class UnitTestExample
{
    [Fact]
    [Trait("Priority", "High")]
    public void HighPriorityUnitTest()
    {
        // Test implementation
    }

    [Fact]
    [Trait("Priority", "Low")]
    public void LowPriorityUnitTest()
    {
        // Test implementation
    }
}

[Trait("Category", TestCategories.Integration)]
public class IntegrationTestExample
{
    [Fact]
    [Trait("Database", "Required")]
    public void DatabaseIntegrationTest()
    {
        // Test implementation
    }
}

// Run specific test categories:
// dotnet test --filter "Category=Unit"
// dotnet test --filter "Priority=High"
// dotnet test --filter "Category=Integration&Database=Required"
```

### Test Data Builders (Builder Pattern)

```csharp
public class UserBuilder
{
    private int _id = 1;
    private string _firstName = "John";
    private string _lastName = "Doe";
    private string _email = "john.doe@example.com";
    private bool _isActive = true;
    private DateTime _createdAt = DateTime.UtcNow;

    public UserBuilder WithId(int id)
    {
        _id = id;
        return this;
    }

    public UserBuilder WithName(string firstName, string lastName)
    {
        _firstName = firstName;
        _lastName = lastName;
        return this;
    }

    public UserBuilder WithEmail(string email)
    {
        _email = email;
        return this;
    }

    public UserBuilder Inactive()
    {
        _isActive = false;
        return this;
    }

    public UserBuilder CreatedAt(DateTime createdAt)
    {
        _createdAt = createdAt;
        return this;
    }

    public User Build()
    {
        return new User
        {
            Id = _id,
            FirstName = _firstName,
            LastName = _lastName,
            Email = _email,
            IsActive = _isActive,
            CreatedAt = _createdAt
        };
    }

    public static UserBuilder Default() => new();
}

// Usage in tests
public class UserBuilderTests
{
    [Fact]
    public void CreateUser_WithValidData_Success()
    {
        // Arrange
        var user = UserBuilder.Default()
            .WithName("Jane", "Smith")
            .WithEmail("jane.smith@example.com")
            .Build();

        // Act & Assert
        user.FirstName.Should().Be("Jane");
        user.LastName.Should().Be("Smith");
        user.Email.Should().Be("jane.smith@example.com");
        user.IsActive.Should().BeTrue();
    }

    [Fact]
    public void ProcessInactiveUser_WithInactiveUser_HandlesCorrectly()
    {
        // Arrange
        var inactiveUser = UserBuilder.Default()
            .Inactive()
            .Build();

        // Act & Assert
        inactiveUser.IsActive.Should().BeFalse();
    }
}
```

### Test Utilities and Helpers

```csharp
public static class TestHelpers
{
    public static ApplicationDbContext CreateInMemoryDbContext(string databaseName = null)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName ?? Guid.NewGuid().ToString())
            .Options;

        var context = new ApplicationDbContext(options);
        context.Database.EnsureCreated();
        return context;
    }

    public static void SeedUsers(ApplicationDbContext context, params User[] users)
    {
        context.Users.AddRange(users);
        context.SaveChanges();
    }

    public static Mock<ILogger<T>> CreateMockLogger<T>()
    {
        return new Mock<ILogger<T>>();
    }

    public static void VerifyLogMessage<T>(Mock<ILogger<T>> mockLogger, LogLevel level, string message, Times times)
    {
        mockLogger.Verify(
            x => x.Log(
                level,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains(message)),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            times);
    }

    public static HttpClient CreateTestClient<TStartup>() where TStartup : class
    {
        var factory = new WebApplicationFactory<TStartup>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Testing");
                builder.ConfigureServices(services =>
                {
                    // Configure test services
                });
            });

        return factory.CreateClient();
    }
}

// Base test class
public abstract class TestBase : IDisposable
{
    protected readonly ApplicationDbContext Context;
    protected readonly Mock<ILogger<UserService>> MockLogger;

    protected TestBase()
    {
        Context = TestHelpers.CreateInMemoryDbContext();
        MockLogger = TestHelpers.CreateMockLogger<UserService>();
    }

    protected void SeedTestData()
    {
        var users = new[]
        {
            UserBuilder.Default().WithId(1).WithEmail("user1@example.com").Build(),
            UserBuilder.Default().WithId(2).WithEmail("user2@example.com").Build(),
            UserBuilder.Default().WithId(3).WithEmail("user3@example.com").Inactive().Build()
        };

        TestHelpers.SeedUsers(Context, users);
    }

    public virtual void Dispose()
    {
        Context.Dispose();
        GC.SuppressFinalize(this);
    }
}
```

## Comparison with Java Testing

| .NET Testing            | Java Testing         | Purpose                  |
| ----------------------- | -------------------- | ------------------------ |
| xUnit                   | JUnit 5              | Unit testing framework   |
| FluentAssertions        | AssertJ              | Fluent assertion library |
| Moq                     | Mockito              | Mocking framework        |
| `WebApplicationFactory` | `@SpringBootTest`    | Integration testing      |
| BenchmarkDotNet         | JMH                  | Performance benchmarking |
| `[Theory]`              | `@ParameterizedTest` | Parameterized tests      |
| `[Trait]`               | `@Tag`               | Test categorization      |

## Best Practices

### Testing Best Practices

1. **Follow AAA pattern** (Arrange, Act, Assert)
2. **Write descriptive test names** that explain the scenario
3. **Test one thing at a time** per test method
4. **Use meaningful assertions** with good error messages
5. **Mock external dependencies** in unit tests
6. **Keep tests independent** and able to run in any order
7. **Use test data builders** for complex object creation
8. **Organize tests logically** with proper categorization
9. **Maintain test code quality** like production code
10. **Run tests in CI/CD pipeline** for continuous validation

### Performance Testing Best Practices

1. **Establish baselines** before optimization
2. **Test realistic scenarios** with appropriate data sizes
3. **Measure multiple metrics** (time, memory, allocations)
4. **Test in production-like environments**
5. **Profile before optimizing** to identify bottlenecks
6. **Use statistical analysis** for reliable results
7. **Document performance requirements** and expectations

This comprehensive guide provides the foundation for effective testing in .NET applications, covering unit tests, integration tests, performance testing, and best practices for maintaining high code quality.

## Next Steps

Continue to [Performance and Diagnostics](17-performance-diagnostics.md) to learn about profiling, monitoring, and optimizing .NET applications.
