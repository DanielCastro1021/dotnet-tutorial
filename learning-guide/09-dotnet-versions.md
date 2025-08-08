# .NET Framework vs .NET Core vs .NET 5+

## Overview

Understanding the .NET ecosystem evolution is crucial for modern development. This guide explains the differences between .NET Framework, .NET Core, and modern .NET, helping Java developers understand this sometimes confusing landscape.

## .NET Ecosystem Evolution

### Timeline and Versions

```
.NET Framework (Windows Only)
├── 1.0 (2002) - Initial release
├── 2.0 (2005) - Generics added
├── 3.5 (2007) - LINQ introduced
├── 4.0 (2010) - Dynamic language runtime
├── 4.5 (2012) - async/await
├── 4.6-4.8 (2015-2019) - Latest versions
└── End of innovation (maintenance only)

.NET Core (Cross-platform)
├── 1.0 (2016) - Cross-platform, open source
├── 2.0 (2017) - .NET Standard 2.0
├── 3.0 (2019) - WPF, WinForms on Core
└── 3.1 LTS (2019) - Long Term Support

.NET 5+ (Unified Platform)
├── .NET 5 (2020) - Unified platform
├── .NET 6 LTS (2021) - Long Term Support
├── .NET 7 (2022) - Performance improvements
├── .NET 8 LTS (2023) - Current LTS
└── .NET 9 (2024) - Latest version
```

### Version Comparison Table

| Feature             | .NET Framework         | .NET Core             | .NET 5+                 |
| ------------------- | ---------------------- | --------------------- | ----------------------- |
| **Platform**        | Windows only           | Cross-platform        | Cross-platform          |
| **Open Source**     | Partial                | Yes                   | Yes                     |
| **Performance**     | Good                   | Better                | Best                    |
| **Deployment**      | System-wide            | Self-contained        | Self-contained + global |
| **Package Manager** | NuGet                  | NuGet                 | NuGet                   |
| **Runtime**         | CLR                    | CoreCLR               | CoreCLR                 |
| **App Models**      | WinForms, WPF, ASP.NET | ASP.NET Core, Console | All + MAUI              |

## .NET Framework (Legacy)

### Characteristics and Limitations

```csharp
// .NET Framework project file (.csproj) - XML format
<?xml version="1.0" encoding="utf-8"?>
<Project ToolsVersion="15.0" xmlns="http://schemas.microsoft.com/developer/msbuild/2003">
  <Import Project="$(MSBuildExtensionsPath)\$(MSBuildToolsVersion)\Microsoft.Common.props" />
  <PropertyGroup>
    <Configuration Condition=" '$(Configuration)' == '' ">Debug</Configuration>
    <Platform Condition=" '$(Platform)' == '' ">AnyCPU</Platform>
    <ProjectGuid>{GUID}</ProjectGuid>
    <OutputType>Exe</OutputType>
    <RootNamespace>MyApp</RootNamespace>
    <AssemblyName>MyApp</AssemblyName>
    <TargetFrameworkVersion>v4.8</TargetFrameworkVersion>
  </PropertyGroup>
  <!-- Complex XML configuration -->
</Project>
```

### .NET Framework Deployment

```csharp
// app.config for .NET Framework
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <startup>
    <supportedRuntime version="v4.0" sku=".NETFramework,Version=v4.8" />
  </startup>
  <appSettings>
    <add key="DatabaseConnection" value="Server=localhost;Database=MyDb" />
  </appSettings>
  <connectionStrings>
    <add name="DefaultConnection"
         connectionString="Data Source=localhost;Initial Catalog=MyDb" />
  </connectionStrings>
</configuration>
```

## .NET Core (Modern Foundation)

### Project Structure

```csharp
// .NET Core project file (.csproj) - Simplified SDK-style
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>netcoreapp3.1</TargetFramework>
    <OutputType>Exe</OutputType>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="Newtonsoft.Json" Version="13.0.1" />
    <PackageReference Include="Microsoft.Extensions.Hosting" Version="3.1.0" />
  </ItemGroup>
</Project>
```

### Configuration System

```csharp
// .NET Core configuration (appsettings.json)
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft": "Warning"
    }
  },
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Database=MyDb"
  },
  "AppSettings": {
    "ApiKey": "your-api-key",
    "MaxRetries": 3
  }
}

// Program.cs in .NET Core
public class Program
{
    public static void Main(string[] args)
    {
        var host = CreateHostBuilder(args).Build();
        host.Run();
    }

    public static IHostBuilder CreateHostBuilder(string[] args) =>
        Host.CreateDefaultBuilder(args)
            .ConfigureAppConfiguration((context, config) =>
            {
                config.AddJsonFile("appsettings.json", optional: false);
                config.AddEnvironmentVariables();
                config.AddCommandLine(args);
            })
            .ConfigureServices((context, services) =>
            {
                services.Configure<AppSettings>(
                    context.Configuration.GetSection("AppSettings"));
                services.AddSingleton<IMyService, MyService>();
            });
}

public class AppSettings
{
    public string ApiKey { get; set; }
    public int MaxRetries { get; set; }
}
```

## Modern .NET (5+)

### Unified Platform Features

```csharp
// .NET 6+ with top-level programs
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

// Top-level program (no Main method needed)
var builder = Host.CreateApplicationBuilder(args);

// Configure services
builder.Services.AddSingleton<IWeatherService, WeatherService>();
builder.Services.AddHostedService<WeatherWorker>();

// Configure logging
builder.Logging.AddConsole();

var host = builder.Build();
await host.RunAsync();

// Background service
public class WeatherWorker : BackgroundService
{
    private readonly ILogger<WeatherWorker> _logger;
    private readonly IWeatherService _weatherService;

    public WeatherWorker(ILogger<WeatherWorker> logger, IWeatherService weatherService)
    {
        _logger = logger;
        _weatherService = weatherService;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var weather = await _weatherService.GetCurrentWeatherAsync();
            _logger.LogInformation("Current temperature: {Temperature}°C", weather.Temperature);

            await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);
        }
    }
}
```

### Modern C# Features by Version

```csharp
// C# 9.0 (.NET 5) - Records, pattern matching
public record Person(string Name, int Age)
{
    public bool IsAdult => Age >= 18;
}

// Pattern matching with switch expressions
public static string GetAgeCategory(Person person) => person.Age switch
{
    < 13 => "Child",
    >= 13 and < 20 => "Teenager",
    >= 20 and < 65 => "Adult",
    >= 65 => "Senior",
    _ => "Unknown"
};

// C# 10 (.NET 6) - Global usings, file-scoped namespaces
// global using System;
// global using Microsoft.Extensions.DependencyInjection;

namespace MyApp; // File-scoped namespace

public class Calculator
{
    // Constant interpolated strings
    private const string LogMessage = $"Calculator operation performed";

    public int Add(int a, int b) => a + b;
}

// C# 11 (.NET 7) - Raw string literals, required members
public class ApiClient
{
    public required string BaseUrl { get; init; }

    public async Task<string> GetDataAsync()
    {
        var jsonPayload = """
            {
                "query": "SELECT * FROM users",
                "parameters": {
                    "limit": 100
                }
            }
            """;

        // Use jsonPayload...
        return await CallApiAsync(jsonPayload);
    }

    private async Task<string> CallApiAsync(string payload)
    {
        // API call implementation
        await Task.Delay(100);
        return "response";
    }
}

// C# 12 (.NET 8) - Collection expressions, primary constructors
public class UserService(ILogger<UserService> logger, IUserRepository repository)
{
    public async Task<List<User>> GetActiveUsersAsync()
    {
        var users = await repository.GetAllUsersAsync();

        // Collection expressions
        List<User> activeUsers = [..users.Where(u => u.IsActive)];

        logger.LogInformation("Found {Count} active users", activeUsers.Count);
        return activeUsers;
    }
}
```

## Deployment Models

### .NET Framework Deployment

```bash
# Framework-dependent (requires .NET Framework installed)
# Application files only, assumes runtime is pre-installed
MyApp.exe
MyApp.dll
MyApp.config
SomeLibrary.dll
```

### .NET Core/5+ Deployment Options

```csharp
// Project file for different deployment modes
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <OutputType>Exe</OutputType>

    <!-- Framework-dependent deployment -->
    <UseAppHost>false</UseAppHost>

    <!-- Self-contained deployment -->
    <!-- <SelfContained>true</SelfContained> -->
    <!-- <RuntimeIdentifier>win-x64</RuntimeIdentifier> -->

    <!-- Single file deployment -->
    <!-- <PublishSingleFile>true</PublishSingleFile> -->

    <!-- Trimmed deployment (reduce size) -->
    <!-- <PublishTrimmed>true</PublishTrimmed> -->

    <!-- AOT compilation -->
    <!-- <PublishAot>true</PublishAot> -->
  </PropertyGroup>
</Project>
```

```bash
# Publishing commands for different modes

# Framework-dependent deployment (FDD)
dotnet publish -c Release

# Self-contained deployment (SCD)
dotnet publish -c Release -r win-x64 --self-contained

# Single file deployment
dotnet publish -c Release -r win-x64 --self-contained -p:PublishSingleFile=true

# Trimmed deployment (smaller size)
dotnet publish -c Release -r win-x64 --self-contained -p:PublishTrimmed=true

# AOT compilation (fastest startup)
dotnet publish -c Release -r win-x64 -p:PublishAot=true
```

## Cross-Platform Development

### Platform-Specific Code

```csharp
using System.Runtime.InteropServices;

public class PlatformService
{
    public string GetPlatformInfo()
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            return "Running on Windows";
        }
        else if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
        {
            return "Running on Linux";
        }
        else if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
        {
            return "Running on macOS";
        }

        return "Unknown platform";
    }

    public void ExecutePlatformSpecificCode()
    {
        // Conditional compilation
        #if WINDOWS
        WindowsSpecificMethod();
        #elif LINUX
        LinuxSpecificMethod();
        #elif MACOS
        MacOSSpecificMethod();
        #endif
    }

    #if WINDOWS
    private void WindowsSpecificMethod()
    {
        // Windows-specific implementation
        Console.WriteLine("Windows-specific code");
    }
    #endif

    #if LINUX
    private void LinuxSpecificMethod()
    {
        // Linux-specific implementation
        Console.WriteLine("Linux-specific code");
    }
    #endif

    #if MACOS
    private void MacOSSpecificMethod()
    {
        // macOS-specific implementation
        Console.WriteLine("macOS-specific code");
    }
    #endif
}
```

### Docker Support

```dockerfile
# Dockerfile for .NET Core/5+ application
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["MyApp.csproj", "."]
RUN dotnet restore "MyApp.csproj"

COPY . .
WORKDIR "/src"
RUN dotnet build "MyApp.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "MyApp.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "MyApp.dll"]
```

## Package Management and NuGet

### Modern Package References

```csharp
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
  </PropertyGroup>

  <ItemGroup>
    <!-- Package references with version -->
    <PackageReference Include="Microsoft.Extensions.Hosting" Version="8.0.0" />
    <PackageReference Include="Serilog.AspNetCore" Version="8.0.0" />

    <!-- Package reference with version range -->
    <PackageReference Include="Newtonsoft.Json" Version="[13.0.1,14.0.0)" />

    <!-- Package reference for development only -->
    <PackageReference Include="Microsoft.CodeAnalysis.Analyzers" Version="3.3.4">
      <PrivateAssets>all</PrivateAssets>
      <IncludeAssets>runtime; build; native; contentfiles; analyzers</IncludeAssets>
    </PackageReference>
  </ItemGroup>

  <!-- Conditional package references -->
  <ItemGroup Condition="'$(TargetFramework)' == 'net8.0'">
    <PackageReference Include="System.Text.Json" Version="8.0.0" />
  </ItemGroup>
</Project>
```

### Central Package Management

```csharp
// Directory.Packages.props (in solution root)
<Project>
  <PropertyGroup>
    <ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally>
  </PropertyGroup>

  <ItemGroup>
    <PackageVersion Include="Microsoft.Extensions.Hosting" Version="8.0.0" />
    <PackageVersion Include="Serilog.AspNetCore" Version="8.0.0" />
    <PackageVersion Include="Newtonsoft.Json" Version="13.0.3" />
  </ItemGroup>
</Project>

// Project file (no versions needed)
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="Microsoft.Extensions.Hosting" />
    <PackageReference Include="Serilog.AspNetCore" />
  </ItemGroup>
</Project>
```

## Performance Improvements by Version

### .NET 5/6/7/8 Performance Features

```csharp
// .NET 5 - Performance improvements
public class PerformanceFeatures
{
    // System.Text.Json improvements
    public async Task<T> DeserializeAsync<T>(Stream stream)
    {
        return await JsonSerializer.DeserializeAsync<T>(stream);
    }

    // Improved garbage collector
    public void GCImprovements()
    {
        // Better GC performance, especially for large heaps
        var largeArray = new byte[100_000_000];
        // GC is more efficient at handling this
    }
}

// .NET 6 - File I/O improvements
public class FileOperations
{
    public async Task ProcessFileAsync(string filePath)
    {
        // Improved async file operations
        await foreach (string line in File.ReadLinesAsync(filePath))
        {
            ProcessLine(line);
        }
    }

    private void ProcessLine(string line)
    {
        // Process the line
    }
}

// .NET 7 - LINQ improvements
public class LinqImprovements
{
    public void DemonstrateImprovements()
    {
        var numbers = Enumerable.Range(1, 1000000);

        // Order is now faster
        var sorted = numbers.Order(); // New in .NET 7

        // Chunk is now built-in
        var chunks = numbers.Chunk(100);

        // Improved performance for many LINQ operations
        var result = numbers
            .Where(x => x % 2 == 0)
            .Select(x => x * 2)
            .Take(1000)
            .ToArray();
    }
}

// .NET 8 - Further improvements
public class Net8Features
{
    // Improved JSON serialization
    public string SerializeWithSourceGen<T>(T obj) where T : class
    {
        // Source generators provide better performance
        return JsonSerializer.Serialize(obj);
    }

    // Time abstraction for testing
    public async Task DelayBasedOnTime(TimeProvider timeProvider)
    {
        await Task.Delay(TimeSpan.FromSeconds(1), timeProvider);
    }
}
```

## Migration Strategies

### Framework to Core/5+ Migration

```csharp
// Step 1: Use .NET Portability Analyzer
// Install: dotnet tool install -g Microsoft.DotNet.ApiPortability.Tool

// Step 2: Update project file
// From:
<?xml version="1.0" encoding="utf-8"?>
<Project ToolsVersion="15.0" xmlns="...">
  <PropertyGroup>
    <TargetFrameworkVersion>v4.8</TargetFrameworkVersion>
  </PropertyGroup>
</Project>

// To:
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
  </PropertyGroup>
</Project>

// Step 3: Update dependencies
// Replace packages.config with PackageReference
// packages.config:
<?xml version="1.0" encoding="utf-8"?>
<packages>
  <package id="Newtonsoft.Json" version="13.0.1" targetFramework="net48" />
</packages>

// PackageReference (in .csproj):
<PackageReference Include="Newtonsoft.Json" Version="13.0.1" />

// Step 4: Update code for breaking changes
// app.config to appsettings.json
// System.Configuration to Microsoft.Extensions.Configuration
// etc.
```

## Choosing the Right Version

### Decision Matrix

```csharp
// When to use each version:

// .NET Framework 4.8 (Legacy - Maintenance Only)
// ✓ Existing WinForms/WPF applications on Windows
// ✓ Legacy ASP.NET Web Forms
// ✓ Applications with heavy Win32 dependencies
// ✗ New development (not recommended)

// .NET 6/8 LTS (Recommended for most scenarios)
// ✓ New applications
// ✓ Cross-platform requirements
// ✓ Web APIs and modern web applications
// ✓ Microservices
// ✓ Cloud-native applications
// ✓ Long-term support needed

// .NET 7/9 (Latest features)
// ✓ Applications that need the latest features
// ✓ Performance-critical applications
// ✓ Short release cycles acceptable
// ✗ Long-term support needed
```

## Comparison with Java Ecosystem

| .NET Concept              | Java Equivalent       | Notes                     |
| ------------------------- | --------------------- | ------------------------- |
| .NET Framework            | Oracle JDK 8 (legacy) | Platform-specific, legacy |
| .NET Core/.NET 5+         | OpenJDK/Modern Java   | Cross-platform, modern    |
| NuGet                     | Maven/Gradle          | Package management        |
| MSBuild                   | Maven/Gradle          | Build system              |
| Runtime Identifier        | Target platform       | Platform targeting        |
| Self-contained deployment | Fat JAR/Native image  | Include runtime           |

## Best Practices

1. **Use .NET 6 or 8 LTS** for new projects
2. **Avoid .NET Framework** for new development
3. **Use SDK-style project files** for cleaner configuration
4. **Leverage package management** with central version management
5. **Consider deployment target** when choosing runtime
6. **Use feature flags** for platform-specific code
7. **Plan migration strategy** for legacy applications
8. **Monitor performance** across .NET versions

## Next Steps

Continue to [Package Management with NuGet](10-nuget-packages.md) to learn about dependency management in the .NET ecosystem.
