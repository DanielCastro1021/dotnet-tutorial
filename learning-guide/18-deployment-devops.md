# Deployment and DevOps

## Overview

This guide covers deploying .NET applications to various environments, setting up CI/CD pipelines, containerization with Docker, cloud deployment strategies, and production monitoring. Learn how to take your .NET applications from development to production successfully.

## Local Development Setup

### Development Environment Configuration

```bash
# Install .NET SDK versions
dotnet --list-sdks

# Install specific SDK version
brew install --cask dotnet-sdk

# Global tools for development
dotnet tool install --global dotnet-ef
dotnet tool install --global dotnet-watch
dotnet tool install --global dotnet-trace
dotnet tool install --global dotnet-counters
dotnet tool install --global dotnet-dump

# Project templates
dotnet new --list
dotnet new webapi -n MyApi
dotnet new mvc -n MyWebApp
dotnet new blazorserver -n MyBlazorApp

# Solution management
dotnet new sln -n MySolution
dotnet sln add ./MyApi/MyApi.csproj
dotnet sln add ./MyWebApp/MyWebApp.csproj

# Package management
dotnet add package Microsoft.EntityFrameworkCore.SqlServer
dotnet remove package OldPackage
dotnet list package
dotnet restore

# Build and run
dotnet build
dotnet run
dotnet watch run
dotnet run --environment Production
```

### Development Configuration

```json
// appsettings.Development.json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=MyAppDev;Trusted_Connection=true;MultipleActiveResultSets=true"
  },
  "Logging": {
    "LogLevel": {
      "Default": "Debug",
      "Microsoft.AspNetCore": "Information",
      "Microsoft.EntityFrameworkCore": "Information"
    }
  },
  "AllowedHosts": "*",
  "EnableSensitiveDataLogging": true,
  "DetailedErrors": true
}

// appsettings.json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Database=MyApp;Trusted_Connection=true;MultipleActiveResultSets=true"
  },
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "AllowedHosts": "*",
  "JwtSettings": {
    "SecretKey": "",
    "Issuer": "MyApp",
    "Audience": "MyApp",
    "ExpirationInMinutes": 60
  }
}
```

### Environment-Specific Configuration

```csharp
// Program.cs - Environment configuration
var builder = WebApplication.CreateBuilder(args);

// Configure based on environment
if (builder.Environment.IsDevelopment())
{
    builder.Services.AddDeveloperExceptionPage();
    builder.Services.AddDbContext<ApplicationDbContext>(options =>
        options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"))
               .EnableSensitiveDataLogging()
               .EnableDetailedErrors());
}
else if (builder.Environment.IsStaging())
{
    builder.Services.AddDbContext<ApplicationDbContext>(options =>
        options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"))
               .EnableDetailedErrors());
}
else // Production
{
    builder.Services.AddDbContext<ApplicationDbContext>(options =>
        options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));
}

// Environment-specific services
if (builder.Environment.IsProduction())
{
    builder.Services.AddApplicationInsightsTelemetry();
    builder.Services.AddHealthChecks()
        .AddDbContextCheck<ApplicationDbContext>()
        .AddSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"));
}

var app = builder.Build();

// Environment-specific middleware
if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
    app.UseSwagger();
    app.UseSwaggerUI();
}
else
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
    app.UseHttpsRedirection();
}

// Configuration validation
public class ConfigurationValidator
{
    public static void ValidateConfiguration(IConfiguration configuration, IWebHostEnvironment environment)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrEmpty(connectionString))
        {
            throw new InvalidOperationException("DefaultConnection string is required");
        }

        if (environment.IsProduction())
        {
            var jwtSecret = configuration["JwtSettings:SecretKey"];
            if (string.IsNullOrEmpty(jwtSecret) || jwtSecret.Length < 32)
            {
                throw new InvalidOperationException("JWT SecretKey must be at least 32 characters in production");
            }
        }
    }
}
```

## Docker Containerization

### Multi-Stage Dockerfile

```dockerfile
# Dockerfile for .NET application
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 8080
EXPOSE 8081

# Create non-root user
RUN groupadd -r appuser && useradd -r -g appuser appuser
RUN chown -R appuser:appuser /app
USER appuser

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src

# Copy project files
COPY ["MyApp.csproj", "."]
RUN dotnet restore "./MyApp.csproj"

# Copy source code
COPY . .
WORKDIR "/src/."
RUN dotnet build "./MyApp.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./MyApp.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .

# Health check
HEALTHCHECK --interval=30s --timeout=10s --start-period=5s --retries=3 \
  CMD curl -f http://localhost:8080/health || exit 1

ENTRYPOINT ["dotnet", "MyApp.dll"]

# .dockerignore
bin/
obj/
.git/
.gitignore
README.md
Dockerfile
.dockerignore
**/.vs/
**/.vscode/
**/node_modules/
**/coverage/
**/.nyc_output/
**/dist/
**/.env
**/*.log
```

### Docker Compose for Development

```yaml
# docker-compose.yml
version: '3.8'

services:
  myapp:
    build:
      context: .
      dockerfile: Dockerfile
      target: base
    ports:
      - "5000:8080"
      - "5001:8081"
    environment:
      - ASPNETCORE_ENVIRONMENT=Development
      - ConnectionStrings__DefaultConnection=Server=sqlserver;Database=MyAppDb;User Id=sa;Password=YourStrong@Passw0rd;TrustServerCertificate=true
    depends_on:
      - sqlserver
      - redis
    volumes:
      - .:/src
      - /src/bin
      - /src/obj
    networks:
      - myapp-network

  sqlserver:
    image: mcr.microsoft.com/mssql/server:2022-latest
    environment:
      - ACCEPT_EULA=Y
      - SA_PASSWORD=YourStrong@Passw0rd
      - MSSQL_PID=Express
    ports:
      - "1433:1433"
    volumes:
      - sqlserver_data:/var/opt/mssql
    networks:
      - myapp-network

  redis:
    image: redis:7-alpine
    ports:
      - "6379:6379"
    volumes:
      - redis_data:/data
    networks:
      - myapp-network

  seq:
    image: datalust/seq:latest
    environment:
      - ACCEPT_EULA=Y
    ports:
      - "5341:80"
    volumes:
      - seq_data:/data
    networks:
      - myapp-network

volumes:
  sqlserver_data:
  redis_data:
  seq_data:

networks:
  myapp-network:
    driver: bridge

# docker-compose.override.yml (for development)
version: '3.8'

services:
  myapp:
    build:
      target: build
    command: dotnet watch run --no-restore
    environment:
      - ASPNETCORE_ENVIRONMENT=Development
      - ASPNETCORE_URLS=http://+:8080
    volumes:
      - .:/src
      - dotnet_packages:/root/.nuget/packages

volumes:
  dotnet_packages:
```

### Production Docker Optimization

```dockerfile
# Optimized production Dockerfile
FROM mcr.microsoft.com/dotnet/aspnet:8.0-alpine AS base
WORKDIR /app
EXPOSE 8080

# Install curl for health checks
RUN apk --no-cache add curl

# Create non-root user
RUN addgroup -g 1000 appuser && adduser -u 1000 -G appuser -s /bin/sh -D appuser
RUN chown -R appuser:appuser /app
USER appuser

FROM mcr.microsoft.com/dotnet/sdk:8.0-alpine AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src

# Copy and restore dependencies
COPY ["Directory.Build.props", "."]
COPY ["MyApp/MyApp.csproj", "MyApp/"]
COPY ["MyApp.Core/MyApp.Core.csproj", "MyApp.Core/"]
COPY ["MyApp.Infrastructure/MyApp.Infrastructure.csproj", "MyApp.Infrastructure/"]

RUN dotnet restore "MyApp/MyApp.csproj" \
    --runtime alpine-x64 \
    --disable-parallel

# Copy source and build
COPY . .
RUN dotnet build "MyApp/MyApp.csproj" \
    -c $BUILD_CONFIGURATION \
    --runtime alpine-x64 \
    --self-contained false \
    --no-restore \
    -o /app/build

FROM build AS test
RUN dotnet test --no-build --verbosity normal

FROM build AS publish
RUN dotnet publish "MyApp/MyApp.csproj" \
    -c $BUILD_CONFIGURATION \
    --runtime alpine-x64 \
    --self-contained false \
    --no-restore \
    -o /app/publish \
    /p:PublishReadyToRun=true \
    /p:PublishSingleFile=false \
    /p:PublishTrimmed=false

FROM base AS final
WORKDIR /app
COPY --from=publish --chown=appuser:appuser /app/publish .

# Add labels for metadata
LABEL org.opencontainers.image.title="MyApp" \
      org.opencontainers.image.description="My .NET Application" \
      org.opencontainers.image.vendor="MyCompany" \
      org.opencontainers.image.version="1.0.0"

HEALTHCHECK --interval=30s --timeout=10s --start-period=5s --retries=3 \
  CMD curl -f http://localhost:8080/health || exit 1

ENTRYPOINT ["dotnet", "MyApp.dll"]
```

## CI/CD Pipelines

### GitHub Actions Workflow

```yaml
# .github/workflows/ci-cd.yml
name: CI/CD Pipeline

on:
  push:
    branches: [main, develop]
  pull_request:
    branches: [main]

env:
  DOTNET_VERSION: "8.0.x"
  REGISTRY: ghcr.io
  IMAGE_NAME: ${{ github.repository }}

jobs:
  test:
    name: Test
    runs-on: ubuntu-latest

    services:
      sqlserver:
        image: mcr.microsoft.com/mssql/server:2022-latest
        env:
          ACCEPT_EULA: Y
          SA_PASSWORD: YourStrong@Passw0rd
        ports:
          - 1433:1433
        options: >-
          --health-cmd "/opt/mssql-tools/bin/sqlcmd -S localhost -U sa -P YourStrong@Passw0rd -Q 'SELECT 1'"
          --health-interval 10s
          --health-timeout 5s
          --health-retries 5

    steps:
      - uses: actions/checkout@v4

      - name: Setup .NET
        uses: actions/setup-dotnet@v4
        with:
          dotnet-version: ${{ env.DOTNET_VERSION }}

      - name: Cache dependencies
        uses: actions/cache@v3
        with:
          path: ~/.nuget/packages
          key: ${{ runner.os }}-nuget-${{ hashFiles('**/*.csproj') }}
          restore-keys: |
            ${{ runner.os }}-nuget-

      - name: Restore dependencies
        run: dotnet restore

      - name: Build
        run: dotnet build --no-restore --configuration Release

      - name: Test
        run: dotnet test --no-build --configuration Release --logger trx --collect:"XPlat Code Coverage" --results-directory ./TestResults
        env:
          ConnectionStrings__DefaultConnection: Server=localhost,1433;Database=TestDb;User Id=sa;Password=YourStrong@Passw0rd;TrustServerCertificate=true

      - name: Upload test results
        uses: actions/upload-artifact@v3
        if: always()
        with:
          name: test-results
          path: TestResults/

      - name: Code Coverage Report
        uses: codecov/codecov-action@v3
        with:
          directory: ./TestResults
          flags: unittests
          name: codecov-umbrella

  security-scan:
    name: Security Scan
    runs-on: ubuntu-latest
    needs: test

    steps:
      - uses: actions/checkout@v4

      - name: Setup .NET
        uses: actions/setup-dotnet@v4
        with:
          dotnet-version: ${{ env.DOTNET_VERSION }}

      - name: Restore dependencies
        run: dotnet restore

      - name: Security scan
        run: |
          dotnet tool install --global security-scan
          dotnet security-scan ./MyApp.sln --excl-dev=true

  build-and-push:
    name: Build and Push Docker Image
    runs-on: ubuntu-latest
    needs: [test, security-scan]
    if: github.event_name != 'pull_request'

    permissions:
      contents: read
      packages: write

    steps:
      - name: Checkout repository
        uses: actions/checkout@v4

      - name: Log in to Container Registry
        uses: docker/login-action@v3
        with:
          registry: ${{ env.REGISTRY }}
          username: ${{ github.actor }}
          password: ${{ secrets.GITHUB_TOKEN }}

      - name: Extract metadata
        id: meta
        uses: docker/metadata-action@v5
        with:
          images: ${{ env.REGISTRY }}/${{ env.IMAGE_NAME }}
          tags: |
            type=ref,event=branch
            type=ref,event=pr
            type=sha
            type=raw,value=latest,enable={{is_default_branch}}

      - name: Build and push Docker image
        uses: docker/build-push-action@v5
        with:
          context: .
          push: true
          tags: ${{ steps.meta.outputs.tags }}
          labels: ${{ steps.meta.outputs.labels }}
          cache-from: type=gha
          cache-to: type=gha,mode=max

  deploy-staging:
    name: Deploy to Staging
    runs-on: ubuntu-latest
    needs: build-and-push
    if: github.ref == 'refs/heads/develop'
    environment: staging

    steps:
      - name: Deploy to staging
        run: |
          echo "Deploying to staging environment"
          # Add your deployment commands here

  deploy-production:
    name: Deploy to Production
    runs-on: ubuntu-latest
    needs: build-and-push
    if: github.ref == 'refs/heads/main'
    environment: production

    steps:
      - name: Deploy to production
        run: |
          echo "Deploying to production environment"
          # Add your deployment commands here
```

### Azure DevOps Pipeline

```yaml
# azure-pipelines.yml
trigger:
  branches:
    include:
      - main
      - develop

variables:
  buildConfiguration: "Release"
  dotnetSdkVersion: "8.0.x"

stages:
  - stage: Build
    displayName: "Build and Test"
    jobs:
      - job: BuildAndTest
        displayName: "Build and Test"
        pool:
          vmImage: "ubuntu-latest"

        services:
          sqlserver:
            image: mcr.microsoft.com/mssql/server:2022-latest
            env:
              ACCEPT_EULA: Y
              SA_PASSWORD: $(SA_PASSWORD)
            ports: 1433:1433

        steps:
          - task: UseDotNet@2
            displayName: "Use .NET SDK"
            inputs:
              version: $(dotnetSdkVersion)
              includePreviewVersions: false

          - task: DotNetCoreCLI@2
            displayName: "Restore packages"
            inputs:
              command: "restore"
              projects: "**/*.csproj"

          - task: DotNetCoreCLI@2
            displayName: "Build project"
            inputs:
              command: "build"
              projects: "**/*.csproj"
              arguments: "--configuration $(buildConfiguration) --no-restore"

          - task: DotNetCoreCLI@2
            displayName: "Run tests"
            inputs:
              command: "test"
              projects: "**/*Tests/*.csproj"
              arguments: '--configuration $(buildConfiguration) --no-build --logger trx --collect:"XPlat Code Coverage"'
              publishTestResults: true

          - task: PublishCodeCoverageResults@1
            displayName: "Publish code coverage"
            inputs:
              codeCoverageTool: "Cobertura"
              summaryFileLocation: "$(Agent.TempDirectory)/**/coverage.cobertura.xml"

          - task: DotNetCoreCLI@2
            displayName: "Publish application"
            inputs:
              command: "publish"
              publishWebProjects: true
              arguments: "--configuration $(buildConfiguration) --output $(Build.ArtifactStagingDirectory)"
              zipAfterPublish: false

          - task: PublishPipelineArtifact@1
            displayName: "Publish artifacts"
            inputs:
              targetPath: "$(Build.ArtifactStagingDirectory)"
              artifactName: "drop"

  - stage: Docker
    displayName: "Build Docker Image"
    dependsOn: Build
    condition: and(succeeded(), in(variables['Build.SourceBranch'], 'refs/heads/main', 'refs/heads/develop'))
    jobs:
      - job: BuildDockerImage
        displayName: "Build and Push Docker Image"
        pool:
          vmImage: "ubuntu-latest"

        steps:
          - task: Docker@2
            displayName: "Build and push Docker image"
            inputs:
              containerRegistry: $(dockerRegistryServiceConnection)
              repository: $(imageRepository)
              command: "buildAndPush"
              Dockerfile: "**/Dockerfile"
              tags: |
                $(Build.BuildId)
                latest

  - stage: DeployStaging
    displayName: "Deploy to Staging"
    dependsOn: Docker
    condition: and(succeeded(), eq(variables['Build.SourceBranch'], 'refs/heads/develop'))
    jobs:
      - deployment: DeployToStaging
        displayName: "Deploy to Staging"
        pool:
          vmImage: "ubuntu-latest"
        environment: "staging"
        strategy:
          runOnce:
            deploy:
              steps:
                - task: AzureWebAppContainer@1
                  displayName: "Deploy to Azure Web App"
                  inputs:
                    azureSubscription: $(azureServiceConnection)
                    appName: $(webAppNameStaging)
                    containers: "$(containerRegistry)/$(imageRepository):$(Build.BuildId)"

  - stage: DeployProduction
    displayName: "Deploy to Production"
    dependsOn: Docker
    condition: and(succeeded(), eq(variables['Build.SourceBranch'], 'refs/heads/main'))
    jobs:
      - deployment: DeployToProduction
        displayName: "Deploy to Production"
        pool:
          vmImage: "ubuntu-latest"
        environment: "production"
        strategy:
          runOnce:
            deploy:
              steps:
                - task: AzureWebAppContainer@1
                  displayName: "Deploy to Azure Web App"
                  inputs:
                    azureSubscription: $(azureServiceConnection)
                    appName: $(webAppNameProduction)
                    containers: "$(containerRegistry)/$(imageRepository):$(Build.BuildId)"
```

## Cloud Deployment

### Azure App Service Deployment

```csharp
// Azure-specific configuration
public static class AzureExtensions
{
    public static IServiceCollection AddAzureServices(this IServiceCollection services, IConfiguration configuration)
    {
        // Azure Application Insights
        services.AddApplicationInsightsTelemetry(options =>
        {
            options.ConnectionString = configuration.GetConnectionString("ApplicationInsights");
        });

        // Azure Key Vault
        if (!string.IsNullOrEmpty(configuration["KeyVault:VaultUri"]))
        {
            services.AddSingleton<IKeyVaultService, KeyVaultService>();
        }

        // Azure Storage
        services.AddSingleton(x =>
        {
            var connectionString = configuration.GetConnectionString("AzureStorage");
            return new BlobServiceClient(connectionString);
        });

        // Azure Service Bus
        if (!string.IsNullOrEmpty(configuration.GetConnectionString("ServiceBus")))
        {
            services.AddSingleton(x =>
            {
                var connectionString = configuration.GetConnectionString("ServiceBus");
                return new ServiceBusClient(connectionString);
            });
        }

        return services;
    }
}

// Azure Key Vault integration
public interface IKeyVaultService
{
    Task<string> GetSecretAsync(string secretName);
    Task SetSecretAsync(string secretName, string secretValue);
}

public class KeyVaultService : IKeyVaultService
{
    private readonly SecretClient _secretClient;
    private readonly ILogger<KeyVaultService> _logger;

    public KeyVaultService(IConfiguration configuration, ILogger<KeyVaultService> logger)
    {
        var vaultUri = new Uri(configuration["KeyVault:VaultUri"]);
        _secretClient = new SecretClient(vaultUri, new DefaultAzureCredential());
        _logger = logger;
    }

    public async Task<string> GetSecretAsync(string secretName)
    {
        try
        {
            var secret = await _secretClient.GetSecretAsync(secretName);
            return secret.Value.Value;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve secret {SecretName}", secretName);
            throw;
        }
    }

    public async Task SetSecretAsync(string secretName, string secretValue)
    {
        try
        {
            await _secretClient.SetSecretAsync(secretName, secretValue);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to set secret {SecretName}", secretName);
            throw;
        }
    }
}

// Azure Storage service
public interface IBlobStorageService
{
    Task<string> UploadFileAsync(string containerName, string fileName, Stream fileStream);
    Task<Stream> DownloadFileAsync(string containerName, string fileName);
    Task DeleteFileAsync(string containerName, string fileName);
}

public class BlobStorageService : IBlobStorageService
{
    private readonly BlobServiceClient _blobServiceClient;
    private readonly ILogger<BlobStorageService> _logger;

    public BlobStorageService(BlobServiceClient blobServiceClient, ILogger<BlobStorageService> logger)
    {
        _blobServiceClient = blobServiceClient;
        _logger = logger;
    }

    public async Task<string> UploadFileAsync(string containerName, string fileName, Stream fileStream)
    {
        try
        {
            var containerClient = _blobServiceClient.GetBlobContainerClient(containerName);
            await containerClient.CreateIfNotExistsAsync(PublicAccessType.None);

            var blobClient = containerClient.GetBlobClient(fileName);
            await blobClient.UploadAsync(fileStream, overwrite: true);

            return blobClient.Uri.ToString();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to upload file {FileName} to container {ContainerName}", fileName, containerName);
            throw;
        }
    }

    public async Task<Stream> DownloadFileAsync(string containerName, string fileName)
    {
        try
        {
            var containerClient = _blobServiceClient.GetBlobContainerClient(containerName);
            var blobClient = containerClient.GetBlobClient(fileName);

            var response = await blobClient.DownloadStreamingAsync();
            return response.Value.Content;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to download file {FileName} from container {ContainerName}", fileName, containerName);
            throw;
        }
    }

    public async Task DeleteFileAsync(string containerName, string fileName)
    {
        try
        {
            var containerClient = _blobServiceClient.GetBlobContainerClient(containerName);
            var blobClient = containerClient.GetBlobClient(fileName);

            await blobClient.DeleteIfExistsAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete file {FileName} from container {ContainerName}", fileName, containerName);
            throw;
        }
    }
}
```

### Kubernetes Deployment

```yaml
# k8s/namespace.yaml
apiVersion: v1
kind: Namespace
metadata:
  name: myapp

---
# k8s/configmap.yaml
apiVersion: v1
kind: ConfigMap
metadata:
  name: myapp-config
  namespace: myapp
data:
  ASPNETCORE_ENVIRONMENT: "Production"
  Logging__LogLevel__Default: "Information"
  AllowedHosts: "*"

---
# k8s/secret.yaml
apiVersion: v1
kind: Secret
metadata:
  name: myapp-secrets
  namespace: myapp
type: Opaque
data:
  ConnectionStrings__DefaultConnection: <base64-encoded-connection-string>
  JwtSettings__SecretKey: <base64-encoded-jwt-secret>

---
# k8s/deployment.yaml
apiVersion: apps/v1
kind: Deployment
metadata:
  name: myapp
  namespace: myapp
  labels:
    app: myapp
spec:
  replicas: 3
  selector:
    matchLabels:
      app: myapp
  template:
    metadata:
      labels:
        app: myapp
    spec:
      containers:
        - name: myapp
          image: ghcr.io/myorganization/myapp:latest
          ports:
            - containerPort: 8080
          env:
            - name: ASPNETCORE_URLS
              value: "http://+:8080"
          envFrom:
            - configMapRef:
                name: myapp-config
            - secretRef:
                name: myapp-secrets
          resources:
            requests:
              memory: "256Mi"
              cpu: "250m"
            limits:
              memory: "512Mi"
              cpu: "500m"
          livenessProbe:
            httpGet:
              path: /health
              port: 8080
            initialDelaySeconds: 30
            periodSeconds: 10
            timeoutSeconds: 5
            failureThreshold: 3
          readinessProbe:
            httpGet:
              path: /health/ready
              port: 8080
            initialDelaySeconds: 5
            periodSeconds: 5
            timeoutSeconds: 3
            failureThreshold: 3
          startupProbe:
            httpGet:
              path: /health/startup
              port: 8080
            initialDelaySeconds: 10
            periodSeconds: 10
            timeoutSeconds: 5
            failureThreshold: 30

---
# k8s/service.yaml
apiVersion: v1
kind: Service
metadata:
  name: myapp-service
  namespace: myapp
spec:
  selector:
    app: myapp
  ports:
    - protocol: TCP
      port: 80
      targetPort: 8080
  type: ClusterIP

---
# k8s/ingress.yaml
apiVersion: networking.k8s.io/v1
kind: Ingress
metadata:
  name: myapp-ingress
  namespace: myapp
  annotations:
    kubernetes.io/ingress.class: "nginx"
    cert-manager.io/cluster-issuer: "letsencrypt-prod"
    nginx.ingress.kubernetes.io/rate-limit: "100"
    nginx.ingress.kubernetes.io/rate-limit-window: "1m"
spec:
  tls:
    - hosts:
        - myapp.example.com
      secretName: myapp-tls
  rules:
    - host: myapp.example.com
      http:
        paths:
          - path: /
            pathType: Prefix
            backend:
              service:
                name: myapp-service
                port:
                  number: 80

---
# k8s/hpa.yaml
apiVersion: autoscaling/v2
kind: HorizontalPodAutoscaler
metadata:
  name: myapp-hpa
  namespace: myapp
spec:
  scaleTargetRef:
    apiVersion: apps/v1
    kind: Deployment
    name: myapp
  minReplicas: 3
  maxReplicas: 10
  metrics:
    - type: Resource
      resource:
        name: cpu
        target:
          type: Utilization
          averageUtilization: 70
    - type: Resource
      resource:
        name: memory
        target:
          type: Utilization
          averageUtilization: 80
```

### Helm Chart

```yaml
# charts/myapp/Chart.yaml
apiVersion: v2
name: myapp
description: A Helm chart for MyApp
type: application
version: 1.0.0
appVersion: "1.0.0"

# charts/myapp/values.yaml
replicaCount: 3

image:
  repository: ghcr.io/myorganization/myapp
  pullPolicy: IfNotPresent
  tag: ""

service:
  type: ClusterIP
  port: 80

ingress:
  enabled: true
  className: "nginx"
  annotations:
    cert-manager.io/cluster-issuer: letsencrypt-prod
  hosts:
    - host: myapp.example.com
      paths:
        - path: /
          pathType: Prefix
  tls:
    - secretName: myapp-tls
      hosts:
        - myapp.example.com

resources:
  limits:
    cpu: 500m
    memory: 512Mi
  requests:
    cpu: 250m
    memory: 256Mi

autoscaling:
  enabled: true
  minReplicas: 3
  maxReplicas: 10
  targetCPUUtilizationPercentage: 70
  targetMemoryUtilizationPercentage: 80

# charts/myapp/templates/deployment.yaml
apiVersion: apps/v1
kind: Deployment
metadata:
  name: {{ include "myapp.fullname" . }}
  labels:
    {{- include "myapp.labels" . | nindent 4 }}
spec:
  {{- if not .Values.autoscaling.enabled }}
  replicas: {{ .Values.replicaCount }}
  {{- end }}
  selector:
    matchLabels:
      {{- include "myapp.selectorLabels" . | nindent 6 }}
  template:
    metadata:
      labels:
        {{- include "myapp.selectorLabels" . | nindent 8 }}
    spec:
      containers:
        - name: {{ .Chart.Name }}
          image: "{{ .Values.image.repository }}:{{ .Values.image.tag | default .Chart.AppVersion }}"
          imagePullPolicy: {{ .Values.image.pullPolicy }}
          ports:
            - name: http
              containerPort: 8080
              protocol: TCP
          livenessProbe:
            httpGet:
              path: /health
              port: http
            initialDelaySeconds: 30
            periodSeconds: 10
          readinessProbe:
            httpGet:
              path: /health/ready
              port: http
            initialDelaySeconds: 5
            periodSeconds: 5
          resources:
            {{- toYaml .Values.resources | nindent 12 }}
```

## Production Monitoring

### Application Insights Integration

```csharp
// Monitoring and telemetry
public static class MonitoringExtensions
{
    public static IServiceCollection AddMonitoring(this IServiceCollection services, IConfiguration configuration)
    {
        // Application Insights
        services.AddApplicationInsightsTelemetry(options =>
        {
            options.ConnectionString = configuration.GetConnectionString("ApplicationInsights");
            options.EnableAdaptiveSampling = true;
            options.EnableQuickPulseMetricStream = true;
        });

        // Custom telemetry
        services.AddSingleton<ITelemetryInitializer, CustomTelemetryInitializer>();
        services.AddSingleton<CustomMetrics>();

        // Health checks
        services.AddHealthChecks()
            .AddCheck<DatabaseHealthCheck>("database")
            .AddCheck<ExternalServiceHealthCheck>("external-service")
            .AddApplicationInsightsPublisher();

        return services;
    }
}

public class CustomTelemetryInitializer : ITelemetryInitializer
{
    public void Initialize(ITelemetry telemetry)
    {
        telemetry.Context.Cloud.RoleName = "MyApp";
        telemetry.Context.GlobalProperties["Environment"] = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Unknown";
        telemetry.Context.GlobalProperties["Version"] = Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? "Unknown";
    }
}

public class CustomMetrics
{
    private readonly TelemetryClient _telemetryClient;
    private readonly ILogger<CustomMetrics> _logger;

    public CustomMetrics(TelemetryClient telemetryClient, ILogger<CustomMetrics> logger)
    {
        _telemetryClient = telemetryClient;
        _logger = logger;
    }

    public void TrackBusinessMetric(string metricName, double value, Dictionary<string, string>? properties = null)
    {
        _telemetryClient.TrackMetric(metricName, value, properties);
        _logger.LogInformation("Business metric tracked: {MetricName} = {Value}", metricName, value);
    }

    public void TrackUserAction(string actionName, string userId, Dictionary<string, string>? properties = null)
    {
        var eventProperties = new Dictionary<string, string>(properties ?? new Dictionary<string, string>())
        {
            ["UserId"] = userId,
            ["ActionName"] = actionName
        };

        _telemetryClient.TrackEvent("UserAction", eventProperties);
    }

    public void TrackPerformance(string operationName, TimeSpan duration, bool success = true)
    {
        var properties = new Dictionary<string, string>
        {
            ["OperationName"] = operationName,
            ["Success"] = success.ToString()
        };

        _telemetryClient.TrackMetric("OperationDuration", duration.TotalMilliseconds, properties);

        if (!success)
        {
            _telemetryClient.TrackEvent("OperationFailure", properties);
        }
    }
}

// Health checks
public class DatabaseHealthCheck : IHealthCheck
{
    private readonly ApplicationDbContext _context;

    public DatabaseHealthCheck(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            await _context.Database.CanConnectAsync(cancellationToken);
            return HealthCheckResult.Healthy("Database connection is healthy");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("Database connection failed", ex);
        }
    }
}

public class ExternalServiceHealthCheck : IHealthCheck
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;

    public ExternalServiceHealthCheck(HttpClient httpClient, IConfiguration configuration)
    {
        _httpClient = httpClient;
        _configuration = configuration;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            var externalServiceUrl = _configuration["ExternalServices:HealthCheckUrl"];
            var response = await _httpClient.GetAsync(externalServiceUrl, cancellationToken);

            if (response.IsSuccessStatusCode)
            {
                return HealthCheckResult.Healthy("External service is healthy");
            }

            return HealthCheckResult.Degraded($"External service returned {response.StatusCode}");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("External service check failed", ex);
        }
    }
}
```

### Structured Logging with Serilog

```csharp
// Serilog configuration
public static class LoggingExtensions
{
    public static IHostBuilder UseStructuredLogging(this IHostBuilder host)
    {
        return host.UseSerilog((context, services, configuration) =>
        {
            configuration
                .ReadFrom.Configuration(context.Configuration)
                .ReadFrom.Services(services)
                .Enrich.FromLogContext()
                .Enrich.WithProperty("Application", "MyApp")
                .Enrich.WithProperty("Environment", context.HostingEnvironment.EnvironmentName)
                .WriteTo.Console(outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {SourceContext}: {Message:lj} {Properties:j}{NewLine}{Exception}")
                .WriteTo.ApplicationInsights(services.GetRequiredService<TelemetryConfiguration>(), TelemetryConverter.Traces);

            if (context.HostingEnvironment.IsProduction())
            {
                var seqUrl = context.Configuration.GetConnectionString("Seq");
                if (!string.IsNullOrEmpty(seqUrl))
                {
                    configuration.WriteTo.Seq(seqUrl);
                }
            }
        });
    }
}

// Usage in controllers
[ApiController]
[Route("api/[controller]")]
public class ProductsController : ControllerBase
{
    private readonly IProductService _productService;
    private readonly ILogger<ProductsController> _logger;
    private readonly CustomMetrics _metrics;

    public ProductsController(IProductService productService, ILogger<ProductsController> logger, CustomMetrics metrics)
    {
        _productService = productService;
        _logger = logger;
        _metrics = metrics;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<Product>>> GetProducts([FromQuery] ProductQueryOptions options)
    {
        using var activity = _logger.BeginScope("GetProducts with {@Options}", options);
        var stopwatch = Stopwatch.StartNew();

        try
        {
            var products = await _productService.GetProductsAsync(options);

            stopwatch.Stop();
            _logger.LogInformation("Retrieved {Count} products in {Duration}ms", products.Count(), stopwatch.ElapsedMilliseconds);
            _metrics.TrackPerformance("GetProducts", stopwatch.Elapsed, true);

            return Ok(products);
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            _logger.LogError(ex, "Failed to retrieve products with options {@Options}", options);
            _metrics.TrackPerformance("GetProducts", stopwatch.Elapsed, false);

            return StatusCode(500, "An error occurred while retrieving products");
        }
    }
}
```

## Best Practices Summary

### Deployment Best Practices

1. **Environment Parity** - Keep development, staging, and production as similar as possible
2. **Configuration Management** - Use environment variables and secrets management
3. **Health Checks** - Implement comprehensive health checks for all dependencies
4. **Graceful Shutdown** - Handle shutdown signals properly for zero-downtime deployments
5. **Database Migrations** - Automate and test database migrations
6. **Monitoring and Alerting** - Set up comprehensive monitoring from day one
7. **Security** - Use HTTPS, scan for vulnerabilities, and follow security best practices
8. **Performance** - Optimize for production workloads and monitor performance metrics
9. **Backup and Recovery** - Implement backup strategies and test recovery procedures
10. **Documentation** - Document deployment procedures and runbooks

### Docker Best Practices

1. **Multi-stage Builds** - Use multi-stage builds to reduce image size
2. **Non-root User** - Run applications as non-root users
3. **Layer Caching** - Optimize layer caching for faster builds
4. **Health Checks** - Include health checks in Docker images
5. **Security Scanning** - Scan images for vulnerabilities
6. **Resource Limits** - Set appropriate resource limits

### CI/CD Best Practices

1. **Fast Feedback** - Keep build times short
2. **Test Automation** - Automate all testing levels
3. **Security Scanning** - Include security scans in the pipeline
4. **Artifact Management** - Properly version and store artifacts
5. **Environment Promotion** - Use consistent promotion process
6. **Rollback Strategy** - Have a plan for rolling back deployments

This comprehensive guide provides the foundation for successfully deploying .NET applications to production environments with proper DevOps practices, monitoring, and maintenance strategies.

## Conclusion

Congratulations! You've completed the comprehensive .NET learning guide. You now have the knowledge and tools needed to:

- Build robust .NET applications with modern C# features
- Implement web APIs and applications with ASP.NET Core
- Work with databases using Entity Framework Core
- Implement security with authentication and authorization
- Write comprehensive tests
- Optimize application performance
- Deploy applications to production environments

Continue practicing with real projects and stay updated with the latest .NET developments through the official Microsoft documentation and community resources.
