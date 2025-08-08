# Configuration and Dependency Injection

## Overview

Modern .NET applications rely heavily on configuration management and dependency injection. This guide covers the built-in DI container, configuration providers, and patterns that differ significantly from Java's Spring Framework approach.

## Dependency Injection in .NET

### Built-in DI Container

```csharp
// Program.cs - Setting up DI container
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

var builder = Host.CreateApplicationBuilder(args);

// Register services with different lifetimes
builder.Services.AddSingleton<ISingletonService, SingletonService>();
builder.Services.AddScoped<IScopedService, ScopedService>();
builder.Services.AddTransient<ITransientService, TransientService>();

// Register with factory
builder.Services.AddSingleton<IExpensiveService>(provider =>
{
    var logger = provider.GetRequiredService<ILogger<ExpensiveService>>();
    var config = provider.GetRequiredService<IConfiguration>();
    return new ExpensiveService(logger, config);
});

// Register with implementation factory
builder.Services.AddScoped<IDataService>(provider =>
{
    var config = provider.GetRequiredService<IConfiguration>();
    var connectionString = config.GetConnectionString("DefaultConnection");

    return connectionString.Contains("InMemory")
        ? new InMemoryDataService()
        : new SqlDataService(connectionString);
});

var host = builder.Build();
await host.RunAsync();

// Service interfaces and implementations
public interface ISingletonService
{
    Guid Id { get; }
    void DoWork();
}

public class SingletonService : ISingletonService
{
    public Guid Id { get; } = Guid.NewGuid();

    public void DoWork()
    {
        Console.WriteLine($"Singleton service working: {Id}");
    }
}

public interface IScopedService
{
    Guid Id { get; }
    void ProcessRequest();
}

public class ScopedService : IScopedService
{
    public Guid Id { get; } = Guid.NewGuid();

    public void ProcessRequest()
    {
        Console.WriteLine($"Scoped service processing: {Id}");
    }
}

public interface ITransientService
{
    Guid Id { get; }
    void Execute();
}

public class TransientService : ITransientService
{
    public Guid Id { get; } = Guid.NewGuid();

    public void Execute()
    {
        Console.WriteLine($"Transient service executing: {Id}");
    }
}
```

### Service Lifetimes Comparison

| .NET Lifetime | Spring Equivalent | Description                           |
| ------------- | ----------------- | ------------------------------------- |
| `Singleton`   | `@Singleton`      | One instance for application lifetime |
| `Scoped`      | `@RequestScope`   | One instance per request/scope        |
| `Transient`   | `@Prototype`      | New instance every time               |

### Advanced DI Patterns

```csharp
// Multiple implementations of same interface
public interface INotificationService
{
    Task SendAsync(string message);
}

public class EmailNotificationService : INotificationService
{
    public async Task SendAsync(string message)
    {
        await Task.Delay(100); // Simulate email sending
        Console.WriteLine($"Email sent: {message}");
    }
}

public class SmsNotificationService : INotificationService
{
    public async Task SendAsync(string message)
    {
        await Task.Delay(50); // Simulate SMS sending
        Console.WriteLine($"SMS sent: {message}");
    }
}

public class PushNotificationService : INotificationService
{
    public async Task SendAsync(string message)
    {
        await Task.Delay(25); // Simulate push notification
        Console.WriteLine($"Push notification sent: {message}");
    }
}

// Register multiple implementations
builder.Services.AddScoped<EmailNotificationService>();
builder.Services.AddScoped<SmsNotificationService>();
builder.Services.AddScoped<PushNotificationService>();

// Register all implementations for injection
builder.Services.AddScoped<IEnumerable<INotificationService>>(provider =>
    new INotificationService[]
    {
        provider.GetRequiredService<EmailNotificationService>(),
        provider.GetRequiredService<SmsNotificationService>(),
        provider.GetRequiredService<PushNotificationService>()
    });

// Composite service using multiple implementations
public class NotificationManager
{
    private readonly IEnumerable<INotificationService> _notificationServices;

    public NotificationManager(IEnumerable<INotificationService> notificationServices)
    {
        _notificationServices = notificationServices;
    }

    public async Task SendToAllAsync(string message)
    {
        var tasks = _notificationServices.Select(service => service.SendAsync(message));
        await Task.WhenAll(tasks);
    }
}

// Named services pattern
public interface INamedServiceFactory<T>
{
    T GetService(string name);
}

public class NamedServiceFactory<T> : INamedServiceFactory<T>
{
    private readonly IServiceProvider _serviceProvider;
    private readonly Dictionary<string, Type> _serviceTypes;

    public NamedServiceFactory(IServiceProvider serviceProvider, Dictionary<string, Type> serviceTypes)
    {
        _serviceProvider = serviceProvider;
        _serviceTypes = serviceTypes;
    }

    public T GetService(string name)
    {
        if (_serviceTypes.TryGetValue(name, out var serviceType))
        {
            return (T)_serviceProvider.GetRequiredService(serviceType);
        }

        throw new ArgumentException($"Service with name '{name}' not found");
    }
}

// Register named services
builder.Services.AddSingleton<INamedServiceFactory<INotificationService>>(provider =>
{
    var serviceTypes = new Dictionary<string, Type>
    {
        { "email", typeof(EmailNotificationService) },
        { "sms", typeof(SmsNotificationService) },
        { "push", typeof(PushNotificationService) }
    };

    return new NamedServiceFactory<INotificationService>(provider, serviceTypes);
});
```

### Decorator Pattern with DI

```csharp
// Service interface
public interface IOrderService
{
    Task<Order> CreateOrderAsync(CreateOrderRequest request);
}

// Core implementation
public class OrderService : IOrderService
{
    private readonly IOrderRepository _repository;

    public OrderService(IOrderRepository repository)
    {
        _repository = repository;
    }

    public async Task<Order> CreateOrderAsync(CreateOrderRequest request)
    {
        var order = new Order
        {
            Id = Guid.NewGuid(),
            CustomerId = request.CustomerId,
            Items = request.Items,
            CreatedAt = DateTime.UtcNow
        };

        await _repository.SaveAsync(order);
        return order;
    }
}

// Logging decorator
public class LoggingOrderService : IOrderService
{
    private readonly IOrderService _innerService;
    private readonly ILogger<LoggingOrderService> _logger;

    public LoggingOrderService(IOrderService innerService, ILogger<LoggingOrderService> logger)
    {
        _innerService = innerService;
        _logger = logger;
    }

    public async Task<Order> CreateOrderAsync(CreateOrderRequest request)
    {
        _logger.LogInformation("Creating order for customer {CustomerId}", request.CustomerId);

        try
        {
            var order = await _innerService.CreateOrderAsync(request);
            _logger.LogInformation("Order {OrderId} created successfully", order.Id);
            return order;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create order for customer {CustomerId}", request.CustomerId);
            throw;
        }
    }
}

// Caching decorator
public class CachingOrderService : IOrderService
{
    private readonly IOrderService _innerService;
    private readonly IMemoryCache _cache;

    public CachingOrderService(IOrderService innerService, IMemoryCache cache)
    {
        _innerService = innerService;
        _cache = cache;
    }

    public async Task<Order> CreateOrderAsync(CreateOrderRequest request)
    {
        var cacheKey = $"order_creation_{request.CustomerId}_{request.GetHashCode()}";

        if (_cache.TryGetValue(cacheKey, out Order cachedOrder))
        {
            return cachedOrder;
        }

        var order = await _innerService.CreateOrderAsync(request);
        _cache.Set(cacheKey, order, TimeSpan.FromMinutes(5));

        return order;
    }
}

// Registration with decorators
builder.Services.AddScoped<OrderService>();
builder.Services.AddScoped<IOrderService>(provider =>
{
    var orderService = provider.GetRequiredService<OrderService>();
    var logger = provider.GetRequiredService<ILogger<LoggingOrderService>>();
    var cache = provider.GetRequiredService<IMemoryCache>();

    // Chain decorators: Cache -> Logging -> Core
    var loggingService = new LoggingOrderService(orderService, logger);
    return new CachingOrderService(loggingService, cache);
});
```

## Configuration System

### Configuration Providers

```csharp
// Program.cs - Configuration setup
var builder = WebApplication.CreateBuilder(args);

// Add multiple configuration providers
builder.Configuration
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
    .AddJsonFile($"appsettings.{builder.Environment.EnvironmentName}.json", optional: true, reloadOnChange: true)
    .AddEnvironmentVariables(prefix: "MYAPP_")
    .AddCommandLine(args)
    .AddUserSecrets<Program>() // Development only
    .AddKeyVault() // Production secrets
    .AddConsul() // Distributed configuration
    .AddEtcd(); // Alternative distributed config

var app = builder.Build();

// Configuration hierarchy (later sources override earlier ones):
// 1. appsettings.json
// 2. appsettings.{Environment}.json
// 3. Environment variables (with MYAPP_ prefix)
// 4. Command line arguments
// 5. User secrets (development)
// 6. Key Vault (production)
// 7. Consul/Etcd (distributed)
```

### Strongly-Typed Configuration

```csharp
// Configuration models
public class DatabaseSettings
{
    public const string SectionName = "Database";

    public string ConnectionString { get; set; } = string.Empty;
    public int CommandTimeout { get; set; } = 30;
    public int MaxRetryCount { get; set; } = 3;
    public bool EnableLogging { get; set; } = false;
}

public class ApiSettings
{
    public const string SectionName = "Api";

    public string BaseUrl { get; set; } = string.Empty;
    public string ApiKey { get; set; } = string.Empty;
    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(30);
    public RetrySettings Retry { get; set; } = new();
}

public class RetrySettings
{
    public int MaxAttempts { get; set; } = 3;
    public TimeSpan InitialDelay { get; set; } = TimeSpan.FromSeconds(1);
    public double BackoffMultiplier { get; set; } = 2.0;
}

public class LoggingSettings
{
    public const string SectionName = "Logging";

    public string MinimumLevel { get; set; } = "Information";
    public FileLoggingSettings File { get; set; } = new();
    public bool EnableConsole { get; set; } = true;
}

public class FileLoggingSettings
{
    public bool Enabled { get; set; } = false;
    public string Path { get; set; } = "logs/app.log";
    public string MaxFileSize { get; set; } = "10MB";
    public int MaxFiles { get; set; } = 10;
}

// appsettings.json
{
  "Database": {
    "ConnectionString": "Server=localhost;Database=MyApp;Trusted_Connection=true;",
    "CommandTimeout": 60,
    "MaxRetryCount": 5,
    "EnableLogging": true
  },
  "Api": {
    "BaseUrl": "https://api.example.com",
    "ApiKey": "your-api-key",
    "Timeout": "00:01:00",
    "Retry": {
      "MaxAttempts": 5,
      "InitialDelay": "00:00:02",
      "BackoffMultiplier": 1.5
    }
  },
  "Logging": {
    "MinimumLevel": "Information",
    "File": {
      "Enabled": true,
      "Path": "logs/myapp.log",
      "MaxFileSize": "50MB",
      "MaxFiles": 5
    },
    "EnableConsole": true
  }
}

// Register configuration objects
builder.Services.Configure<DatabaseSettings>(
    builder.Configuration.GetSection(DatabaseSettings.SectionName));

builder.Services.Configure<ApiSettings>(
    builder.Configuration.GetSection(ApiSettings.SectionName));

builder.Services.Configure<LoggingSettings>(
    builder.Configuration.GetSection(LoggingSettings.SectionName));

// Use configuration in services
public class DatabaseService
{
    private readonly DatabaseSettings _settings;
    private readonly ILogger<DatabaseService> _logger;

    public DatabaseService(IOptions<DatabaseSettings> settings, ILogger<DatabaseService> logger)
    {
        _settings = settings.Value;
        _logger = logger;
    }

    public async Task<IDbConnection> GetConnectionAsync()
    {
        var connection = new SqlConnection(_settings.ConnectionString);
        connection.Open();

        if (_settings.EnableLogging)
        {
            _logger.LogDebug("Database connection opened");
        }

        return connection;
    }
}
```

### Configuration Validation

```csharp
// Configuration with validation
public class ApiSettings : IValidateOptions<ApiSettings>
{
    public const string SectionName = "Api";

    public string BaseUrl { get; set; } = string.Empty;
    public string ApiKey { get; set; } = string.Empty;
    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(30);

    public ValidateOptionsResult Validate(string name, ApiSettings options)
    {
        var failures = new List<string>();

        if (string.IsNullOrWhiteSpace(options.BaseUrl))
        {
            failures.Add("BaseUrl is required");
        }
        else if (!Uri.TryCreate(options.BaseUrl, UriKind.Absolute, out _))
        {
            failures.Add("BaseUrl must be a valid URI");
        }

        if (string.IsNullOrWhiteSpace(options.ApiKey))
        {
            failures.Add("ApiKey is required");
        }

        if (options.Timeout <= TimeSpan.Zero)
        {
            failures.Add("Timeout must be greater than zero");
        }

        return failures.Any()
            ? ValidateOptionsResult.Fail(failures)
            : ValidateOptionsResult.Success;
    }
}

// Register with validation
builder.Services.Configure<ApiSettings>(
    builder.Configuration.GetSection(ApiSettings.SectionName));

builder.Services.AddSingleton<IValidateOptions<ApiSettings>, ApiSettings>();

// Alternative: FluentValidation
public class ApiSettingsValidator : AbstractValidator<ApiSettings>
{
    public ApiSettingsValidator()
    {
        RuleFor(x => x.BaseUrl)
            .NotEmpty()
            .Must(BeValidUrl).WithMessage("BaseUrl must be a valid URI");

        RuleFor(x => x.ApiKey)
            .NotEmpty()
            .MinimumLength(10);

        RuleFor(x => x.Timeout)
            .GreaterThan(TimeSpan.Zero)
            .LessThan(TimeSpan.FromMinutes(10));
    }

    private bool BeValidUrl(string url)
    {
        return Uri.TryCreate(url, UriKind.Absolute, out _);
    }
}

// Register FluentValidation
builder.Services.AddFluentValidation<ApiSettings, ApiSettingsValidator>();
```

### Configuration Reloading

```csharp
// Service that responds to configuration changes
public class ConfigurableService
{
    private readonly IOptionsMonitor<ApiSettings> _optionsMonitor;
    private readonly ILogger<ConfigurableService> _logger;

    public ConfigurableService(IOptionsMonitor<ApiSettings> optionsMonitor, ILogger<ConfigurableService> logger)
    {
        _optionsMonitor = optionsMonitor;
        _logger = logger;

        // Subscribe to configuration changes
        _optionsMonitor.OnChange(OnConfigurationChanged);
    }

    private void OnConfigurationChanged(ApiSettings newSettings, string name)
    {
        _logger.LogInformation("Configuration changed. New timeout: {Timeout}", newSettings.Timeout);

        // Handle configuration change (e.g., update HttpClient timeout)
        UpdateConfiguration(newSettings);
    }

    private void UpdateConfiguration(ApiSettings settings)
    {
        // Update service configuration
    }

    public async Task DoWorkAsync()
    {
        var currentSettings = _optionsMonitor.CurrentValue;
        _logger.LogInformation("Working with timeout: {Timeout}", currentSettings.Timeout);

        // Use current configuration...
    }
}
```

## Service Registration Patterns

### Extension Methods for Service Registration

```csharp
// Infrastructure services registration
public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddDatabase(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");

        services.AddDbContext<ApplicationDbContext>(options =>
        {
            options.UseSqlServer(connectionString);
            options.EnableSensitiveDataLogging(false);
            options.EnableServiceProviderCaching();
        });

        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped(typeof(IRepository<>), typeof(Repository<>));

        return services;
    }

    public static IServiceCollection AddBusinessServices(this IServiceCollection services)
    {
        services.AddScoped<IOrderService, OrderService>();
        services.AddScoped<ICustomerService, CustomerService>();
        services.AddScoped<IInventoryService, InventoryService>();
        services.AddScoped<IPaymentService, PaymentService>();

        return services;
    }

    public static IServiceCollection AddExternalServices(this IServiceCollection services, IConfiguration configuration)
    {
        // HTTP clients
        services.AddHttpClient<IPaymentGateway, PaymentGateway>(client =>
        {
            client.BaseAddress = new Uri(configuration["PaymentGateway:BaseUrl"]);
            client.Timeout = TimeSpan.FromSeconds(30);
        });

        services.AddHttpClient<IShippingService, ShippingService>(client =>
        {
            client.BaseAddress = new Uri(configuration["Shipping:BaseUrl"]);
        })
        .AddPolicyHandler(GetRetryPolicy())
        .AddPolicyHandler(GetCircuitBreakerPolicy());

        return services;
    }

    public static IServiceCollection AddCaching(this IServiceCollection services, IConfiguration configuration)
    {
        var cacheSettings = configuration.GetSection("Cache").Get<CacheSettings>();

        if (cacheSettings.UseRedis)
        {
            services.AddStackExchangeRedisCache(options =>
            {
                options.Configuration = cacheSettings.RedisConnectionString;
            });
        }
        else
        {
            services.AddMemoryCache();
        }

        services.AddSingleton<ICacheService, CacheService>();

        return services;
    }

    private static IAsyncPolicy<HttpResponseMessage> GetRetryPolicy()
    {
        return HttpPolicyExtensions
            .HandleTransientHttpError()
            .WaitAndRetryAsync(
                retryCount: 3,
                sleepDurationProvider: retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)));
    }

    private static IAsyncPolicy<HttpResponseMessage> GetCircuitBreakerPolicy()
    {
        return HttpPolicyExtensions
            .HandleTransientHttpError()
            .CircuitBreakerAsync(
                handledEventsAllowedBeforeBreaking: 3,
                durationOfBreak: TimeSpan.FromSeconds(30));
    }
}

// Usage in Program.cs
builder.Services.AddDatabase(builder.Configuration);
builder.Services.AddBusinessServices();
builder.Services.AddExternalServices(builder.Configuration);
builder.Services.AddCaching(builder.Configuration);
```

### Conditional Registration

```csharp
public static class ConditionalRegistration
{
    public static IServiceCollection AddConditionalServices(this IServiceCollection services, IConfiguration configuration, IWebHostEnvironment environment)
    {
        // Environment-based registration
        if (environment.IsDevelopment())
        {
            services.AddScoped<IEmailService, FakeEmailService>();
            services.AddScoped<IPaymentService, FakePaymentService>();
        }
        else
        {
            services.AddScoped<IEmailService, SmtpEmailService>();
            services.AddScoped<IPaymentService, StripePaymentService>();
        }

        // Feature flag-based registration
        var features = configuration.GetSection("Features").Get<FeatureFlags>();

        if (features.EnableAdvancedLogging)
        {
            services.AddScoped<IAdvancedLogger, SerilogAdvancedLogger>();
        }

        if (features.EnableCaching)
        {
            services.Decorate<IDataService, CachedDataService>();
        }

        // Configuration-based registration
        var storageType = configuration["Storage:Type"];
        switch (storageType?.ToLower())
        {
            case "azure":
                services.AddScoped<IFileStorage, AzureBlobStorage>();
                break;
            case "aws":
                services.AddScoped<IFileStorage, AwsS3Storage>();
                break;
            default:
                services.AddScoped<IFileStorage, LocalFileStorage>();
                break;
        }

        return services;
    }
}

public class FeatureFlags
{
    public bool EnableAdvancedLogging { get; set; }
    public bool EnableCaching { get; set; }
    public bool EnableNewUi { get; set; }
}
```

## Advanced DI Scenarios

### Scoped Services with Background Services

```csharp
public class ScopedBackgroundService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<ScopedBackgroundService> _logger;

    public ScopedBackgroundService(IServiceProvider serviceProvider, ILogger<ScopedBackgroundService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            using var scope = _serviceProvider.CreateScope();
            var scopedService = scope.ServiceProvider.GetRequiredService<IScopedProcessingService>();

            try
            {
                await scopedService.ProcessAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred executing scoped service");
            }

            await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
        }
    }
}

public interface IScopedProcessingService
{
    Task ProcessAsync(CancellationToken cancellationToken);
}

public class ScopedProcessingService : IScopedProcessingService
{
    private readonly IOrderService _orderService;
    private readonly ILogger<ScopedProcessingService> _logger;

    public ScopedProcessingService(IOrderService orderService, ILogger<ScopedProcessingService> logger)
    {
        _orderService = orderService;
        _logger = logger;
    }

    public async Task ProcessAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Processing pending orders...");

        // Process scoped work
        await _orderService.ProcessPendingOrdersAsync(cancellationToken);
    }
}
```

### Custom Service Scope

```csharp
public class CustomScopeService
{
    private readonly IServiceProvider _serviceProvider;

    public CustomScopeService(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    public async Task ProcessWithCustomScopeAsync<T>(Func<T, Task> processor) where T : class
    {
        using var scope = _serviceProvider.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<T>();

        await processor(service);
    }

    public async Task<TResult> ProcessWithCustomScopeAsync<TService, TResult>(Func<TService, Task<TResult>> processor)
        where TService : class
    {
        using var scope = _serviceProvider.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<TService>();

        return await processor(service);
    }
}

// Usage
public class OrderController : ControllerBase
{
    private readonly CustomScopeService _customScopeService;

    public OrderController(CustomScopeService customScopeService)
    {
        _customScopeService = customScopeService;
    }

    [HttpPost]
    public async Task<IActionResult> ProcessOrder(ProcessOrderRequest request)
    {
        var result = await _customScopeService.ProcessWithCustomScopeAsync<IOrderProcessor, ProcessOrderResult>(
            async processor => await processor.ProcessAsync(request));

        return Ok(result);
    }
}
```

## Comparison with Spring Framework

| .NET DI            | Spring                     | Purpose                |
| ------------------ | -------------------------- | ---------------------- |
| `AddSingleton`     | `@Singleton`               | Single instance        |
| `AddScoped`        | `@RequestScope`            | Per request/scope      |
| `AddTransient`     | `@Prototype`               | New instance each time |
| `IOptions<T>`      | `@ConfigurationProperties` | Configuration binding  |
| `IServiceProvider` | `ApplicationContext`       | Service container      |
| Extension methods  | `@Configuration`           | Service registration   |

## Best Practices

### Dependency Injection Best Practices

1. **Prefer constructor injection** over property injection
2. **Use interfaces** for service contracts
3. **Register at appropriate scope** based on state and lifecycle
4. **Avoid service locator pattern** (injecting IServiceProvider)
5. **Use factory pattern** for complex object creation
6. **Validate configuration** at startup
7. **Use extension methods** for clean service registration

### Configuration Best Practices

1. **Use strongly-typed configuration** with IOptions<T>
2. **Validate configuration** at startup
3. **Use configuration hierarchy** appropriately
4. **Keep secrets out of source control**
5. **Use environment-specific configurations**
6. **Monitor configuration changes** when needed
7. **Document configuration options**

## Testing with DI

```csharp
// Testing with DI container
public class OrderServiceTests
{
    private readonly ServiceProvider _serviceProvider;

    public OrderServiceTests()
    {
        var services = new ServiceCollection();

        // Register test services
        services.AddScoped<IOrderService, OrderService>();
        services.AddScoped<IOrderRepository, MockOrderRepository>();
        services.AddLogging();

        _serviceProvider = services.BuildServiceProvider();
    }

    [Test]
    public async Task CreateOrder_ValidRequest_ReturnsOrder()
    {
        // Arrange
        using var scope = _serviceProvider.CreateScope();
        var orderService = scope.ServiceProvider.GetRequiredService<IOrderService>();
        var request = new CreateOrderRequest { CustomerId = 1, Items = new[] { "Item1" } };

        // Act
        var order = await orderService.CreateOrderAsync(request);

        // Assert
        Assert.NotNull(order);
        Assert.Equal(1, order.CustomerId);
    }

    public void Dispose()
    {
        _serviceProvider?.Dispose();
    }
}
```

This comprehensive guide covers the modern .NET approach to dependency injection and configuration management, providing the foundation for building maintainable and testable applications.

## Next Steps

Continue to [ASP.NET Core Basics](13-aspnet-core-basics.md) to learn about web API development and MVC patterns in .NET.
