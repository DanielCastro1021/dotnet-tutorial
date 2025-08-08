# Project Structure and Build System

## Overview

Understanding .NET project structure and MSBuild is crucial for effective development. This guide covers project organization, MSBuild system, and build configuration - concepts that differ significantly from Maven/Gradle in Java.

## .NET Project Structure

### Solution and Project Hierarchy

```
MySolution/
├── MySolution.sln                          # Solution file (like parent POM)
├── Directory.Build.props                   # Global build properties
├── Directory.Packages.props                # Central package management
├── nuget.config                           # Package source configuration
├── .editorconfig                          # Code style configuration
├── .gitignore                             # Git ignore file
├── README.md                              # Documentation
├── src/                                   # Source code
│   ├── MyApp.Core/                        # Core business logic
│   │   ├── MyApp.Core.csproj
│   │   ├── Models/
│   │   ├── Services/
│   │   ├── Interfaces/
│   │   └── Extensions/
│   ├── MyApp.Data/                        # Data access layer
│   │   ├── MyApp.Data.csproj
│   │   ├── Entities/
│   │   ├── Repositories/
│   │   ├── DbContext/
│   │   └── Migrations/
│   ├── MyApp.Api/                         # Web API
│   │   ├── MyApp.Api.csproj
│   │   ├── Controllers/
│   │   ├── DTOs/
│   │   ├── Middleware/
│   │   ├── Program.cs
│   │   └── appsettings.json
│   └── MyApp.Web/                         # Web UI (if applicable)
│       ├── MyApp.Web.csproj
│       ├── Views/
│       ├── Controllers/
│       ├── wwwroot/
│       └── Program.cs
├── tests/                                 # Test projects
│   ├── MyApp.Core.Tests/
│   │   ├── MyApp.Core.Tests.csproj
│   │   ├── Services/
│   │   └── Models/
│   ├── MyApp.Data.Tests/
│   │   ├── MyApp.Data.Tests.csproj
│   │   └── Repositories/
│   └── MyApp.Api.Tests/
│       ├── MyApp.Api.Tests.csproj
│       ├── Controllers/
│       └── Integration/
├── tools/                                 # Build tools and scripts
│   ├── build.ps1
│   └── deploy.sh
└── docs/                                  # Documentation
    ├── architecture.md
    └── api-docs/
```

### Solution File (.sln)

```
Microsoft Visual Studio Solution File, Format Version 12.00
# Visual Studio Version 17
VisualStudioVersion = 17.0.31903.59
MinimumVisualStudioVersion = 10.0.40219.1

Project("{9A19103F-16F7-4668-BE54-9A1E7A4F7556}") = "MyApp.Core", "src\MyApp.Core\MyApp.Core.csproj", "{GUID1}"
EndProject
Project("{9A19103F-16F7-4668-BE54-9A1E7A4F7556}") = "MyApp.Data", "src\MyApp.Data\MyApp.Data.csproj", "{GUID2}"
EndProject
Project("{9A19103F-16F7-4668-BE54-9A1E7A4F7556}") = "MyApp.Api", "src\MyApp.Api\MyApp.Api.csproj", "{GUID3}"
EndProject
Project("{9A19103F-16F7-4668-BE54-9A1E7A4F7556}") = "MyApp.Core.Tests", "tests\MyApp.Core.Tests\MyApp.Core.Tests.csproj", "{GUID4}"
EndProject

Global
	GlobalSection(SolutionConfigurationPlatforms) = preSolution
		Debug|Any CPU = Debug|Any CPU
		Release|Any CPU = Release|Any CPU
	EndGlobalSection
	GlobalSection(ProjectConfigurationPlatforms) = postSolution
		{GUID1}.Debug|Any CPU.ActiveCfg = Debug|Any CPU
		{GUID1}.Debug|Any CPU.Build.0 = Debug|Any CPU
		{GUID1}.Release|Any CPU.ActiveCfg = Release|Any CPU
		{GUID1}.Release|Any CPU.Build.0 = Release|Any CPU
	EndGlobalSection
EndGlobal
```

## MSBuild System

### Project File Structure (SDK-Style)

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <!-- Basic properties -->
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <OutputType>Library</OutputType>

    <!-- Assembly information -->
    <AssemblyTitle>MyApp Core Library</AssemblyTitle>
    <AssemblyDescription>Core business logic for MyApp</AssemblyDescription>
    <AssemblyVersion>1.0.0.0</AssemblyVersion>
    <FileVersion>1.0.0.0</FileVersion>
    <Version>1.0.0</Version>

    <!-- Build configuration -->
    <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
    <WarningsAsErrors />
    <WarningsNotAsErrors>NU1701</WarningsNotAsErrors>
    <GenerateDocumentationFile>true</GenerateDocumentationFile>
  </PropertyGroup>

  <!-- Conditional properties -->
  <PropertyGroup Condition="'$(Configuration)'=='Debug'">
    <DefineConstants>DEBUG;TRACE</DefineConstants>
    <DebugSymbols>true</DebugSymbols>
    <DebugType>full</DebugType>
  </PropertyGroup>

  <PropertyGroup Condition="'$(Configuration)'=='Release'">
    <DefineConstants>TRACE</DefineConstants>
    <Optimize>true</Optimize>
    <DebugType>pdbonly</DebugType>
  </PropertyGroup>

  <!-- Package references -->
  <ItemGroup>
    <PackageReference Include="Microsoft.Extensions.DependencyInjection.Abstractions" Version="8.0.0" />
    <PackageReference Include="Microsoft.Extensions.Logging.Abstractions" Version="8.0.0" />
  </ItemGroup>

  <!-- Project references -->
  <ItemGroup>
    <ProjectReference Include="..\MyApp.Contracts\MyApp.Contracts.csproj" />
  </ItemGroup>

  <!-- Content files -->
  <ItemGroup>
    <None Include="README.md" Pack="true" PackagePath="" />
    <EmbeddedResource Include="Resources\Messages.resx" />
  </ItemGroup>

  <!-- Code analysis -->
  <ItemGroup>
    <PackageReference Include="Microsoft.CodeAnalysis.NetAnalyzers" Version="8.0.0">
      <PrivateAssets>all</PrivateAssets>
      <IncludeAssets>runtime; build; native; contentfiles; analyzers</IncludeAssets>
    </PackageReference>
  </ItemGroup>
</Project>
```

### Directory.Build.props (Global Properties)

```xml
<Project>
  <!-- Global properties for all projects -->
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
    <AnalysisMode>All</AnalysisMode>

    <!-- Version information -->
    <VersionPrefix>1.0.0</VersionPrefix>
    <VersionSuffix Condition="'$(Configuration)' == 'Debug'">dev</VersionSuffix>

    <!-- Assembly information -->
    <Company>My Company</Company>
    <Product>My Application</Product>
    <Copyright>Copyright © My Company 2024</Copyright>
  </PropertyGroup>

  <!-- Global package references -->
  <ItemGroup>
    <PackageReference Include="Microsoft.CodeAnalysis.NetAnalyzers" Version="8.0.0">
      <PrivateAssets>all</PrivateAssets>
      <IncludeAssets>runtime; build; native; contentfiles; analyzers</IncludeAssets>
    </PackageReference>
  </ItemGroup>

  <!-- Test project specific properties -->
  <PropertyGroup Condition="$(MSBuildProjectName.EndsWith('.Tests'))">
    <IsPackable>false</IsPackable>
    <IsTestProject>true</IsTestProject>
  </PropertyGroup>

  <!-- Test project packages -->
  <ItemGroup Condition="$(MSBuildProjectName.EndsWith('.Tests'))">
    <PackageReference Include="Microsoft.NET.Test.Sdk" Version="17.8.0" />
    <PackageReference Include="xunit" Version="2.6.1" />
    <PackageReference Include="xunit.runner.visualstudio" Version="2.5.3" />
    <PackageReference Include="coverlet.collector" Version="6.0.0" />
  </ItemGroup>
</Project>
```

## Build Configuration

### Multi-Targeting

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <!-- Target multiple frameworks -->
    <TargetFrameworks>net8.0;net6.0;netstandard2.0</TargetFrameworks>
  </PropertyGroup>

  <!-- Framework-specific dependencies -->
  <ItemGroup Condition="'$(TargetFramework)' == 'netstandard2.0'">
    <PackageReference Include="Microsoft.Extensions.DependencyInjection.Abstractions" Version="6.0.0" />
  </ItemGroup>

  <ItemGroup Condition="'$(TargetFramework)' == 'net6.0' OR '$(TargetFramework)' == 'net8.0'">
    <PackageReference Include="Microsoft.Extensions.DependencyInjection.Abstractions" Version="8.0.0" />
  </ItemGroup>

  <!-- Framework-specific compilation -->
  <PropertyGroup Condition="'$(TargetFramework)' == 'netstandard2.0'">
    <DefineConstants>NETSTANDARD2_0</DefineConstants>
  </PropertyGroup>
</Project>
```

### Custom Build Targets

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <!-- ... other content ... -->

  <!-- Custom target to run before build -->
  <Target Name="PreBuildVersioning" BeforeTargets="Build">
    <Message Text="Setting build version..." Importance="high" />
    <Exec Command="git rev-parse --short HEAD" ConsoleToMSBuild="true">
      <Output TaskParameter="ConsoleOutput" PropertyName="GitCommitHash" />
    </Exec>
    <PropertyGroup>
      <AssemblyInformationalVersion>$(Version)+$(GitCommitHash)</AssemblyInformationalVersion>
    </PropertyGroup>
  </Target>

  <!-- Custom target to run after build -->
  <Target Name="PostBuildCopy" AfterTargets="Build">
    <Copy SourceFiles="$(OutputPath)$(AssemblyName).dll"
          DestinationFolder="$(SolutionDir)libs\" />
  </Target>

  <!-- Custom target for code generation -->
  <Target Name="GenerateCode" BeforeTargets="BeforeBuild">
    <ItemGroup>
      <SchemaFiles Include="Schemas\*.xsd" />
    </ItemGroup>
    <Exec Command="xsd.exe %(SchemaFiles.FullPath) /c /n:MyApp.Generated"
          WorkingDirectory="$(MSBuildProjectDirectory)" />
  </Target>
</Project>
```

## Build Scripts and Automation

### PowerShell Build Script

```powershell
# build.ps1
param(
    [string]$Configuration = "Release",
    [string]$Version = "1.0.0",
    [switch]$Pack = $false,
    [switch]$Test = $true,
    [switch]$Publish = $false
)

$ErrorActionPreference = "Stop"

Write-Host "Starting build process..." -ForegroundColor Green

# Clean
Write-Host "Cleaning solution..." -ForegroundColor Yellow
dotnet clean --configuration $Configuration

# Restore
Write-Host "Restoring packages..." -ForegroundColor Yellow
dotnet restore

# Build
Write-Host "Building solution..." -ForegroundColor Yellow
dotnet build --configuration $Configuration --no-restore -p:Version=$Version

if ($Test) {
    # Test
    Write-Host "Running tests..." -ForegroundColor Yellow
    dotnet test --configuration $Configuration --no-build --verbosity normal --collect:"XPlat Code Coverage"

    # Generate test report
    if (Get-Command "reportgenerator" -ErrorAction SilentlyContinue) {
        reportgenerator "-reports:**/coverage.cobertura.xml" "-targetdir:TestResults/CoverageReport" "-reporttypes:Html"
    }
}

if ($Pack) {
    # Pack
    Write-Host "Creating NuGet packages..." -ForegroundColor Yellow
    dotnet pack --configuration $Configuration --no-build -p:Version=$Version
}

if ($Publish) {
    # Publish
    Write-Host "Publishing applications..." -ForegroundColor Yellow
    dotnet publish src/MyApp.Api/MyApp.Api.csproj --configuration $Configuration --no-build --output "publish/api"
    dotnet publish src/MyApp.Web/MyApp.Web.csproj --configuration $Configuration --no-build --output "publish/web"
}

Write-Host "Build completed successfully!" -ForegroundColor Green
```

### Bash Build Script

```bash
#!/bin/bash
# build.sh

set -e

CONFIGURATION="Release"
VERSION="1.0.0"
PACK=false
TEST=true
PUBLISH=false

# Parse command line arguments
while [[ $# -gt 0 ]]; do
    case $1 in
        -c|--configuration)
            CONFIGURATION="$2"
            shift 2
            ;;
        -v|--version)
            VERSION="$2"
            shift 2
            ;;
        --pack)
            PACK=true
            shift
            ;;
        --no-test)
            TEST=false
            shift
            ;;
        --publish)
            PUBLISH=true
            shift
            ;;
        *)
            echo "Unknown option $1"
            exit 1
            ;;
    esac
done

echo "Starting build process..."

# Clean
echo "Cleaning solution..."
dotnet clean --configuration $CONFIGURATION

# Restore
echo "Restoring packages..."
dotnet restore

# Build
echo "Building solution..."
dotnet build --configuration $CONFIGURATION --no-restore -p:Version=$VERSION

if [ "$TEST" = true ]; then
    # Test
    echo "Running tests..."
    dotnet test --configuration $CONFIGURATION --no-build --verbosity normal --collect:"XPlat Code Coverage"
fi

if [ "$PACK" = true ]; then
    # Pack
    echo "Creating NuGet packages..."
    dotnet pack --configuration $CONFIGURATION --no-build -p:Version=$VERSION
fi

if [ "$PUBLISH" = true ]; then
    # Publish
    echo "Publishing applications..."
    dotnet publish src/MyApp.Api/MyApp.Api.csproj --configuration $CONFIGURATION --no-build --output "publish/api"
    dotnet publish src/MyApp.Web/MyApp.Web.csproj --configuration $CONFIGURATION --no-build --output "publish/web"
fi

echo "Build completed successfully!"
```

## Configuration Management

### Configuration Hierarchy

```json
// appsettings.json (base configuration)
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Database=MyApp;Trusted_Connection=true;"
  },
  "AppSettings": {
    "ApiKey": "default-api-key",
    "MaxRetries": 3,
    "Timeout": "00:00:30"
  }
}

// appsettings.Development.json (development overrides)
{
  "Logging": {
    "LogLevel": {
      "Default": "Debug",
      "Microsoft.AspNetCore": "Information"
    }
  },
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Database=MyApp_Dev;Trusted_Connection=true;"
  },
  "AppSettings": {
    "ApiKey": "dev-api-key"
  }
}

// appsettings.Production.json (production overrides)
{
  "Logging": {
    "LogLevel": {
      "Default": "Warning",
      "MyApp": "Information"
    }
  },
  "AppSettings": {
    "MaxRetries": 5,
    "Timeout": "00:01:00"
  }
}
```

### Configuration in Code

```csharp
// Program.cs - Configuration setup
var builder = WebApplication.CreateBuilder(args);

// Add configuration sources
builder.Configuration
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
    .AddJsonFile($"appsettings.{builder.Environment.EnvironmentName}.json", optional: true, reloadOnChange: true)
    .AddEnvironmentVariables()
    .AddCommandLine(args);

// Bind configuration to strongly-typed objects
builder.Services.Configure<AppSettings>(builder.Configuration.GetSection("AppSettings"));
builder.Services.Configure<ConnectionStrings>(builder.Configuration.GetSection("ConnectionStrings"));

var app = builder.Build();

// Configuration model classes
public class AppSettings
{
    public string ApiKey { get; set; } = string.Empty;
    public int MaxRetries { get; set; }
    public TimeSpan Timeout { get; set; }
}

public class ConnectionStrings
{
    public string DefaultConnection { get; set; } = string.Empty;
}

// Using configuration in services
public class MyService
{
    private readonly AppSettings _appSettings;
    private readonly ILogger<MyService> _logger;

    public MyService(IOptions<AppSettings> appSettings, ILogger<MyService> logger)
    {
        _appSettings = appSettings.Value;
        _logger = logger;
    }

    public async Task DoWorkAsync()
    {
        _logger.LogInformation("Using API key: {ApiKey}", _appSettings.ApiKey);

        // Use configuration values...
    }
}
```

## Development Tools Integration

### EditorConfig

```ini
# .editorconfig
root = true

[*]
charset = utf-8
end_of_line = crlf
insert_final_newline = true
indent_style = space
indent_size = 4
trim_trailing_whitespace = true

[*.{cs,csx,vb,vbx}]
indent_size = 4

[*.{json,js,ts,html,css,scss}]
indent_size = 2

[*.{yml,yaml}]
indent_size = 2

# C# formatting rules
[*.cs]
# Organize usings
dotnet_sort_system_directives_first = true
dotnet_separate_import_directive_groups = false

# Code style rules
dotnet_style_qualification_for_field = false:suggestion
dotnet_style_qualification_for_property = false:suggestion
dotnet_style_qualification_for_method = false:suggestion
dotnet_style_qualification_for_event = false:suggestion

# Language rules
csharp_style_var_for_built_in_types = true:suggestion
csharp_style_var_when_type_is_apparent = true:suggestion
csharp_style_var_elsewhere = false:suggestion

# Formatting rules
csharp_new_line_before_open_brace = all
csharp_new_line_before_else = true
csharp_new_line_before_catch = true
csharp_new_line_before_finally = true
```

### Global.json (SDK Version)

```json
{
  "sdk": {
    "version": "8.0.100",
    "rollForward": "latestMinor"
  },
  "msbuild-sdks": {
    "Microsoft.Build.NoTargets": "3.7.0"
  }
}
```

## Comparison with Java Build Systems

### MSBuild vs Maven

| MSBuild                 | Maven                | Purpose              |
| ----------------------- | -------------------- | -------------------- |
| `.csproj`               | `pom.xml`            | Project definition   |
| `Directory.Build.props` | Parent POM           | Shared configuration |
| `PackageReference`      | `<dependency>`       | Dependencies         |
| Target                  | Goal                 | Build step           |
| Property                | Property             | Build variable       |
| ItemGroup               | Dependencies section | Grouped items        |

### MSBuild vs Gradle

| MSBuild       | Gradle           | Purpose               |
| ------------- | ---------------- | --------------------- |
| `.csproj`     | `build.gradle`   | Build script          |
| Target        | Task             | Build action          |
| PropertyGroup | Properties block | Configuration         |
| Condition     | When clause      | Conditional logic     |
| Import        | Apply plugin     | Include functionality |

## Best Practices

### Project Organization

1. **Use solution folders** to organize related projects
2. **Separate concerns** with layered architecture
3. **Follow naming conventions** (PascalCase for projects)
4. **Use Directory.Build.props** for shared configuration
5. **Keep project files clean** using SDK-style format

### Build Configuration

1. **Use MSBuild properties** for configuration
2. **Implement proper versioning** strategy
3. **Configure code analysis** and style rules
4. **Use conditional compilation** when necessary
5. **Automate builds** with scripts

### Dependency Management

1. **Use Central Package Management** for solutions
2. **Pin exact versions** for applications
3. **Use version ranges** carefully for libraries
4. **Regularly update** dependencies
5. **Audit for vulnerabilities** periodically

## Troubleshooting Common Issues

```bash
# Clean all build artifacts
dotnet clean
rm -rf bin/ obj/

# Restore with detailed logging
dotnet restore --verbosity detailed

# Build with detailed output
dotnet build --verbosity detailed

# Check for project reference issues
dotnet list reference

# Verify package references
dotnet list package --include-transitive

# Check MSBuild version
dotnet --info
```

## Advanced MSBuild Features

### Custom MSBuild Tasks

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <!-- Custom task definition -->
  <UsingTask TaskName="GenerateVersionInfo"
             TaskFactory="RoslynCodeTaskFactory"
             AssemblyFile="$(MSBuildToolsPath)\Microsoft.Build.Tasks.Core.dll">
    <ParameterGroup>
      <OutputFile ParameterType="System.String" Required="true" />
      <Version ParameterType="System.String" Required="true" />
    </ParameterGroup>
    <Task>
      <Code Type="Fragment" Language="cs">
        <![CDATA[
        var content = $"// Auto-generated\nusing System.Reflection;\n[assembly: AssemblyVersion(\"{Version}\")]";
        File.WriteAllText(OutputFile, content);
        ]]>
      </Code>
    </Task>
  </UsingTask>

  <!-- Use custom task -->
  <Target Name="GenerateAssemblyInfo" BeforeTargets="BeforeBuild">
    <GenerateVersionInfo OutputFile="Properties\AssemblyInfo.Generated.cs" Version="$(Version)" />
  </Target>
</Project>
```

This comprehensive guide covers the essential aspects of .NET project structure and build system. The key is understanding how MSBuild works and leveraging its powerful features for efficient project management and automated builds.

## Next Steps

Continue to [Configuration and Dependency Injection](12-configuration-di.md) to learn about modern .NET configuration patterns and dependency injection container usage.
