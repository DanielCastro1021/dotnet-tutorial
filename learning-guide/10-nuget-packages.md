# Package Management with NuGet

## Overview

NuGet is the package manager for .NET, similar to Maven or Gradle in the Java ecosystem. This guide covers package management, dependency resolution, creating packages, and best practices for Java developers.

## NuGet Basics

### Package Sources and CLI

```bash
# List configured package sources
dotnet nuget list source

# Add a package source
dotnet nuget add source https://api.nuget.org/v3/index.json -n nuget.org

# Add private feed
dotnet nuget add source https://pkgs.dev.azure.com/myorg/_packaging/myfeed/nuget/v3/index.json -n PrivateFeed

# List packages in a project
dotnet list package

# List outdated packages
dotnet list package --outdated

# Search for packages
dotnet package search Newtonsoft

# Install a package
dotnet add package Newtonsoft.Json

# Install specific version
dotnet add package Microsoft.Extensions.Logging --version 8.0.0

# Remove a package
dotnet remove package Newtonsoft.Json

# Update packages
dotnet update package
```

### Package Reference in Project Files

```xml
<!-- Modern SDK-style project file -->
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
  </PropertyGroup>

  <ItemGroup>
    <!-- Basic package reference -->
    <PackageReference Include="Newtonsoft.Json" Version="13.0.3" />

    <!-- Version range -->
    <PackageReference Include="AutoMapper" Version="[12.0.0,13.0.0)" />

    <!-- Development dependency (not included in publish) -->
    <PackageReference Include="Microsoft.CodeAnalysis.Analyzers" Version="3.3.4">
      <PrivateAssets>all</PrivateAssets>
      <IncludeAssets>runtime; build; native; contentfiles; analyzers</IncludeAssets>
    </PackageReference>

    <!-- Conditional package reference -->
    <PackageReference Include="System.Drawing.Common" Version="8.0.0"
                      Condition="'$(TargetFramework)' == 'net8.0'" />

    <!-- Package with exclude assets -->
    <PackageReference Include="Microsoft.AspNetCore.App" Version="8.0.0">
      <ExcludeAssets>all</ExcludeAssets>
    </PackageReference>
  </ItemGroup>

  <!-- Package references for specific target frameworks -->
  <ItemGroup Condition="'$(TargetFramework)' == 'net8.0'">
    <PackageReference Include="System.Text.Json" Version="8.0.0" />
  </ItemGroup>

  <ItemGroup Condition="'$(TargetFramework)' == 'netstandard2.0'">
    <PackageReference Include="Newtonsoft.Json" Version="13.0.3" />
  </ItemGroup>
</Project>
```

## Central Package Management

### Directory.Packages.props

```xml
<!-- Directory.Packages.props in solution root -->
<Project>
  <PropertyGroup>
    <ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally>
    <!-- Disable transitive restore for better control -->
    <CentralPackageTransitivePinningEnabled>true</CentralPackageTransitivePinningEnabled>
  </PropertyGroup>

  <ItemGroup>
    <!-- Core packages -->
    <PackageVersion Include="Microsoft.Extensions.Hosting" Version="8.0.0" />
    <PackageVersion Include="Microsoft.Extensions.Configuration" Version="8.0.0" />
    <PackageVersion Include="Microsoft.Extensions.Logging" Version="8.0.0" />

    <!-- Web packages -->
    <PackageVersion Include="Microsoft.AspNetCore.Authentication.JwtBearer" Version="8.0.0" />
    <PackageVersion Include="Swashbuckle.AspNetCore" Version="6.5.0" />

    <!-- Data access -->
    <PackageVersion Include="Microsoft.EntityFrameworkCore" Version="8.0.0" />
    <PackageVersion Include="Microsoft.EntityFrameworkCore.SqlServer" Version="8.0.0" />

    <!-- Testing -->
    <PackageVersion Include="Microsoft.NET.Test.Sdk" Version="17.8.0" />
    <PackageVersion Include="xunit" Version="2.6.1" />
    <PackageVersion Include="xunit.runner.visualstudio" Version="2.5.3" />
    <PackageVersion Include="Moq" Version="4.20.69" />

    <!-- Utilities -->
    <PackageVersion Include="AutoMapper" Version="12.0.1" />
    <PackageVersion Include="FluentValidation" Version="11.8.0" />
    <PackageVersion Include="Serilog.AspNetCore" Version="8.0.0" />
  </ItemGroup>
</Project>
```

### Project Files with Central Management

```xml
<!-- Individual project files (no versions specified) -->
<Project Sdk="Microsoft.NET.Sdk.Web">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
  </PropertyGroup>

  <ItemGroup>
    <!-- Versions managed centrally -->
    <PackageReference Include="Microsoft.AspNetCore.Authentication.JwtBearer" />
    <PackageReference Include="Swashbuckle.AspNetCore" />
    <PackageReference Include="Microsoft.EntityFrameworkCore.SqlServer" />
    <PackageReference Include="AutoMapper" />
    <PackageReference Include="Serilog.AspNetCore" />
  </ItemGroup>
</Project>
```

## Package Dependencies and Resolution

### Understanding Package Dependencies

```csharp
// Example: Understanding transitive dependencies
// When you install Microsoft.AspNetCore.Mvc, you automatically get:
// - Microsoft.AspNetCore.Mvc.Core
// - Microsoft.AspNetCore.Mvc.ViewFeatures
// - Microsoft.AspNetCore.Mvc.DataAnnotations
// - Microsoft.Extensions.DependencyInjection
// - And many more...

// View dependency tree
// dotnet list package --include-transitive

public class DependencyExample
{
    // This class uses types from multiple packages
    public async Task<IActionResult> ProcessDataAsync(
        [FromBody] UserDto userDto,
        ILogger<DependencyExample> logger,
        IConfiguration configuration)
    {
        // FromBody - Microsoft.AspNetCore.Mvc
        // ILogger - Microsoft.Extensions.Logging.Abstractions
        // IConfiguration - Microsoft.Extensions.Configuration.Abstractions

        logger.LogInformation("Processing user: {UserId}", userDto.Id);

        var connectionString = configuration.GetConnectionString("Default");

        // Process data...

        return new OkObjectResult("Success");
        // OkObjectResult - Microsoft.AspNetCore.Mvc.Core
    }
}

public class UserDto
{
    public int Id { get; set; }
    public string Name { get; set; }
}
```

### Version Conflicts and Resolution

```xml
<!-- Package version conflicts example -->
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
  </PropertyGroup>

  <ItemGroup>
    <!-- These packages might depend on different versions of the same library -->
    <PackageReference Include="PackageA" Version="1.0.0" />
    <!-- PackageA depends on Newtonsoft.Json 12.0.0 -->

    <PackageReference Include="PackageB" Version="2.0.0" />
    <!-- PackageB depends on Newtonsoft.Json 13.0.0 -->

    <!-- Explicit version to resolve conflict -->
    <PackageReference Include="Newtonsoft.Json" Version="13.0.3" />
  </ItemGroup>

  <!-- Alternative: Use update attributes to control version resolution -->
  <ItemGroup>
    <PackageReference Update="System.Text.Json" Version="8.0.0" />
  </ItemGroup>
</Project>
```

## Creating NuGet Packages

### Basic Package Creation

```xml
<!-- Library project for creating a NuGet package -->
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <!-- Target multiple frameworks -->
    <TargetFrameworks>net8.0;netstandard2.0</TargetFrameworks>

    <!-- Package metadata -->
    <PackageId>MyCompany.MyLibrary</PackageId>
    <Version>1.0.0</Version>
    <Authors>Your Name</Authors>
    <Company>Your Company</Company>
    <Product>My Library</Product>
    <Description>A useful library for .NET applications</Description>
    <Copyright>Copyright © Your Company 2024</Copyright>
    <PackageProjectUrl>https://github.com/yourcompany/mylibrary</PackageProjectUrl>
    <RepositoryUrl>https://github.com/yourcompany/mylibrary</RepositoryUrl>
    <RepositoryType>git</RepositoryType>
    <PackageTags>utility;helper;library</PackageTags>
    <PackageReleaseNotes>Initial release with core functionality</PackageReleaseNotes>
    <PackageLicenseExpression>MIT</PackageLicenseExpression>

    <!-- Generate package on build -->
    <GeneratePackageOnBuild>true</GeneratePackageOnBuild>

    <!-- Include symbols for debugging -->
    <IncludeSymbols>true</IncludeSymbols>
    <SymbolPackageFormat>snupkg</SymbolPackageFormat>

    <!-- Documentation file -->
    <GenerateDocumentationFile>true</GenerateDocumentationFile>
  </PropertyGroup>

  <ItemGroup>
    <!-- Dependencies for your package -->
    <PackageReference Include="Microsoft.Extensions.Logging.Abstractions" Version="8.0.0" />
    <PackageReference Include="System.Text.Json" Version="8.0.0" />
  </ItemGroup>

  <!-- Include additional files -->
  <ItemGroup>
    <None Include="README.md" Pack="true" PackagePath="" />
    <None Include="icon.png" Pack="true" PackagePath="" />
  </ItemGroup>
</Project>
```

### Advanced Package Configuration

```xml
<!-- More advanced package configuration -->
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFrameworks>net8.0;net6.0;netstandard2.0</TargetFrameworks>

    <!-- Versioning -->
    <VersionPrefix>1.2.3</VersionPrefix>
    <VersionSuffix Condition="'$(Configuration)' == 'Debug'">preview</VersionSuffix>

    <!-- Strong naming -->
    <AssemblyOriginatorKeyFile>MyKey.snk</AssemblyOriginatorKeyFile>
    <SignAssembly>true</SignAssembly>

    <!-- Package validation -->
    <EnablePackageValidation>true</EnablePackageValidation>
    <PackageValidationBaselineVersion>1.0.0</PackageValidationBaselineVersion>
  </PropertyGroup>

  <!-- Conditional dependencies based on target framework -->
  <ItemGroup Condition="'$(TargetFramework)' == 'netstandard2.0'">
    <PackageReference Include="System.Text.Json" Version="6.0.0" />
  </ItemGroup>

  <ItemGroup Condition="'$(TargetFramework)' == 'net6.0' OR '$(TargetFramework)' == 'net8.0'">
    <PackageReference Include="System.Text.Json" Version="8.0.0" />
  </ItemGroup>

  <!-- MSBuild targets and props to include -->
  <ItemGroup>
    <None Include="build\MyCompany.MyLibrary.props" Pack="true" PackagePath="build\" />
    <None Include="build\MyCompany.MyLibrary.targets" Pack="true" PackagePath="build\" />
  </ItemGroup>
</Project>
```

### Library Code Example

```csharp
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace MyCompany.MyLibrary;

/// <summary>
/// A utility class for data processing
/// </summary>
public class DataProcessor
{
    private readonly ILogger<DataProcessor> _logger;

    /// <summary>
    /// Initializes a new instance of the DataProcessor class
    /// </summary>
    /// <param name="logger">Logger instance</param>
    public DataProcessor(ILogger<DataProcessor> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Processes data asynchronously
    /// </summary>
    /// <typeparam name="T">Type of data to process</typeparam>
    /// <param name="data">Data to process</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Processed data</returns>
    public async Task<ProcessResult<T>> ProcessAsync<T>(
        T data,
        CancellationToken cancellationToken = default) where T : class
    {
        _logger.LogInformation("Starting data processing for type {Type}", typeof(T).Name);

        try
        {
            // Simulate processing
            await Task.Delay(100, cancellationToken);

            // Serialize and deserialize as an example operation
            var json = JsonSerializer.Serialize(data);
            var processed = JsonSerializer.Deserialize<T>(json);

            _logger.LogInformation("Data processing completed successfully");

            return ProcessResult<T>.Success(processed!);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing data");
            return ProcessResult<T>.Failure(ex.Message);
        }
    }
}

/// <summary>
/// Represents the result of a data processing operation
/// </summary>
/// <typeparam name="T">Type of the processed data</typeparam>
public class ProcessResult<T>
{
    public bool IsSuccess { get; }
    public T? Data { get; }
    public string? ErrorMessage { get; }

    private ProcessResult(bool isSuccess, T? data, string? errorMessage)
    {
        IsSuccess = isSuccess;
        Data = data;
        ErrorMessage = errorMessage;
    }

    public static ProcessResult<T> Success(T data) => new(true, data, null);
    public static ProcessResult<T> Failure(string errorMessage) => new(false, default, errorMessage);
}

/// <summary>
/// Extension methods for IServiceCollection
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Adds DataProcessor to the service collection
    /// </summary>
    /// <param name="services">Service collection</param>
    /// <returns>Service collection for chaining</returns>
    public static IServiceCollection AddDataProcessor(this IServiceCollection services)
    {
        services.AddScoped<DataProcessor>();
        return services;
    }
}
```

## Package Publishing

### Publishing to NuGet.org

```bash
# Build the package
dotnet pack -c Release

# Publish to NuGet.org
dotnet nuget push bin/Release/MyCompany.MyLibrary.1.0.0.nupkg -k YOUR_API_KEY -s https://api.nuget.org/v3/index.json

# Publish symbols package
dotnet nuget push bin/Release/MyCompany.MyLibrary.1.0.0.snupkg -k YOUR_API_KEY -s https://api.nuget.org/v3/index.json
```

### Publishing to Private Feeds

```bash
# Azure DevOps Artifacts
dotnet nuget push MyPackage.1.0.0.nupkg \
  --api-key az \
  --source https://pkgs.dev.azure.com/myorg/_packaging/myfeed/nuget/v3/index.json

# GitHub Packages
dotnet nuget push MyPackage.1.0.0.nupkg \
  --api-key YOUR_GITHUB_TOKEN \
  --source https://nuget.pkg.github.com/username/index.json

# Local feed
dotnet nuget push MyPackage.1.0.0.nupkg -s C:\LocalPackages
```

### nuget.config for Private Feeds

```xml
<!-- nuget.config in solution root -->
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <packageSources>
    <clear />
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
    <add key="CompanyFeed" value="https://pkgs.dev.azure.com/company/_packaging/packages/nuget/v3/index.json" />
    <add key="Local" value="C:\LocalPackages" />
  </packageSources>

  <packageSourceCredentials>
    <CompanyFeed>
      <add key="Username" value="USERNAME" />
      <add key="ClearTextPassword" value="PERSONAL_ACCESS_TOKEN" />
    </CompanyFeed>
  </packageSourceCredentials>

  <packageSourceMapping>
    <!-- Map specific packages to specific sources -->
    <packageSource key="nuget.org">
      <package pattern="Microsoft.*" />
      <package pattern="System.*" />
      <package pattern="Newtonsoft.*" />
    </packageSource>
    <packageSource key="CompanyFeed">
      <package pattern="MyCompany.*" />
      <package pattern="Internal.*" />
    </packageSource>
  </packageSourceMapping>
</configuration>
```

## Security and Package Management

### Package Security Scanning

```bash
# Install security scanning tool
dotnet tool install --global Microsoft.CST.OAT

# Scan for vulnerabilities
dotnet list package --vulnerable

# Audit packages
dotnet list package --deprecated

# Restore with security audit
dotnet restore --use-lock-file
```

### Lock Files and Reproducible Builds

```xml
<!-- Enable lock files in project -->
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <RestorePackagesWithLockFile>true</RestorePackagesWithLockFile>
    <DisableImplicitNuGetFallbackFolder>true</DisableImplicitNuGetFallbackFolder>
  </PropertyGroup>
</Project>
```

```bash
# Generate lock file
dotnet restore --use-lock-file

# Restore with locked versions
dotnet restore --locked-mode
```

## Package Validation and Quality

### Package Validation

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <!-- Enable package validation -->
    <EnablePackageValidation>true</EnablePackageValidation>

    <!-- Baseline version for breaking change detection -->
    <PackageValidationBaselineVersion>1.0.0</PackageValidationBaselineVersion>

    <!-- Generate compatibility suppression file -->
    <GenerateCompatibilitySuppressionFile>true</GenerateCompatibilitySuppressionFile>
  </PropertyGroup>
</Project>
```

### Package Analysis

```xml
<!-- Enable additional analyzers -->
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <AnalysisMode>All</AnalysisMode>
    <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
    <WarningsNotAsErrors>NU1701</WarningsNotAsErrors>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="Microsoft.CodeAnalysis.NetAnalyzers" Version="8.0.0">
      <PrivateAssets>all</PrivateAssets>
      <IncludeAssets>runtime; build; native; contentfiles; analyzers</IncludeAssets>
    </PackageReference>
  </ItemGroup>
</Project>
```

## Common Package Patterns

### Utility Package Structure

```
MyUtility/
├── src/
│   └── MyUtility/
│       ├── MyUtility.csproj
│       ├── Extensions/
│       │   ├── StringExtensions.cs
│       │   └── CollectionExtensions.cs
│       ├── Helpers/
│       │   ├── DateTimeHelper.cs
│       │   └── ValidationHelper.cs
│       └── Models/
│           └── Result.cs
├── tests/
│   └── MyUtility.Tests/
│       ├── MyUtility.Tests.csproj
│       ├── Extensions/
│       │   ├── StringExtensionsTests.cs
│       │   └── CollectionExtensionsTests.cs
│       └── Helpers/
│           ├── DateTimeHelperTests.cs
│           └── ValidationHelperTests.cs
├── samples/
│   └── MyUtility.Sample/
│       ├── MyUtility.Sample.csproj
│       └── Program.cs
├── docs/
│   ├── README.md
│   └── CHANGELOG.md
├── .github/
│   └── workflows/
│       └── ci.yml
├── Directory.Build.props
├── nuget.config
└── MyUtility.sln
```

### Metapackage Pattern

```xml
<!-- Metapackage that includes multiple related packages -->
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>netstandard2.0</TargetFramework>
    <IncludeBuildOutput>false</IncludeBuildOutput>
    <PackageId>MyCompany.WebStack</PackageId>
    <Description>Complete web development stack</Description>
  </PropertyGroup>

  <ItemGroup>
    <!-- Include related packages -->
    <PackageReference Include="MyCompany.Core" Version="1.0.0" />
    <PackageReference Include="MyCompany.Web" Version="1.0.0" />
    <PackageReference Include="MyCompany.Data" Version="1.0.0" />
    <PackageReference Include="MyCompany.Logging" Version="1.0.0" />
  </ItemGroup>
</Project>
```

## Best Practices

### Package Management Best Practices

1. **Use Central Package Management** for solutions with multiple projects
2. **Pin exact versions** for applications, use ranges for libraries
3. **Regular updates** but test thoroughly
4. **Security scanning** with automated tools
5. **Lock files** for reproducible builds
6. **Package source mapping** for security
7. **Minimal dependencies** to reduce surface area

### Package Creation Best Practices

1. **Semantic versioning** (SemVer)
2. **Multi-targeting** for broader compatibility
3. **XML documentation** for IntelliSense
4. **Unit tests** with high coverage
5. **Symbols packages** for debugging
6. **Release notes** and changelog
7. **Source Link** for source debugging

## Comparison with Java

| NuGet                      | Maven/Gradle                        | Purpose                    |
| -------------------------- | ----------------------------------- | -------------------------- |
| `PackageReference`         | `<dependency>` / `implementation`   | Declare dependency         |
| `Directory.Packages.props` | `dependencyManagement` / `platform` | Central version management |
| `.nupkg`                   | `.jar`                              | Package format             |
| `nuget.config`             | `settings.xml` / `repositories`     | Configuration              |
| Lock file                  | `maven.lock` / `gradle.lockfile`    | Reproducible builds        |
| Package validation         | Maven Enforcer / Gradle rules       | Quality control            |

## Troubleshooting Common Issues

```bash
# Clear all caches
dotnet nuget locals all --clear

# Restore with verbose logging
dotnet restore --verbosity detailed

# Check for package conflicts
dotnet list package --include-transitive | findstr "konflikt"

# Force package reinstall
dotnet restore --force

# Check package sources
dotnet nuget list source

# Verify package integrity
dotnet nuget verify MyPackage.1.0.0.nupkg
```

## Next Steps

Continue to [Project Structure and Build System](11-project-structure.md) to learn about MSBuild, project organization, and build configuration in .NET.
