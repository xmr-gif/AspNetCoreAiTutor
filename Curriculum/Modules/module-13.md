# Module 13: Production Deployment, Docker & Cloud Hosting

Welcome to **Module 13**! Building a feature-rich, high-performance financial backend is only half the battle. In this capstone module, you will master taking BudgetFlow from your local machine to **production online**: containerizing with Docker, running safe zero-downtime database migrations, wiring cloud health probes, and automating deployments with CI/CD.

---

## 1. Concept: The Journey from Localhost to Production

When moving from `localhost` to the cloud, applications face new real-world challenges:
- **Environment Invariance ("Works on my machine")**: Different OS packages, .NET SDK versions, or timezone mismatches between dev and production.
- **Horizontal Scalability**: In the cloud, your app might run 5 or 50 identical instances behind a load balancer simultaneously.
- **Zero-Downtime Deployment**: Users cannot experience service interruptions while new code deploys.

### 1.1 Managing Production Secrets
Never, under any circumstances, commit production database connection strings, payment gateway keys, or JWT private keys into Git repositories or `appsettings.Production.json`.

In production, ASP.NET Core automatically reads configuration from **Environment Variables**, where double underscores (`__`) represent nested JSON objects:

| JSON Key in appsettings | Environment Variable Equivalent |
|:---|:---|
| `ConnectionStrings:DefaultConnection` | `ConnectionStrings__DefaultConnection` |
| `Jwt:Key` | `Jwt__Key` |
| `ASPNETCORE_ENVIRONMENT` | `Production` |
| `ASPNETCORE_HTTP_PORTS` | `8080` (Standard non-root port in .NET 8/9/10) |

---

## 2. Multi-Stage Docker Containerization

A naive Docker build copies the entire .NET SDK into the final image, resulting in a bloated, insecure container exceeding **800 MB**. 

With a **Multi-Stage Build**, you separate the heavy compilation environment from a tiny, hardened runtime environment (~**100 MB**):

```dockerfile
# -------------------------------------------------------------
# Stage 1: Build & Publish (Using heavy .NET SDK)
# -------------------------------------------------------------
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Step 1: Copy only project files first to leverage Docker layer caching for NuGet packages
COPY ["budgetflow/budgetflow.csproj", "budgetflow/"]
RUN dotnet restore "budgetflow/budgetflow.csproj"

# Step 2: Copy remaining source code and publish
COPY . .
WORKDIR "/src/budgetflow"
RUN dotnet publish "budgetflow.csproj" -c Release -o /app/publish /p:UseAppHost=false

# -------------------------------------------------------------
# Stage 2: Final Production Runtime (Slim & Hardened)
# -------------------------------------------------------------
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
WORKDIR /app

# Run as non-root user for security compliance
USER app

# Copy published binaries from build stage
COPY --from=build /app/publish .

# Expose standard non-root port
EXPOSE 8080
ENV ASPNETCORE_HTTP_PORTS=8080
ENV ASPNETCORE_ENVIRONMENT=Production

ENTRYPOINT ["dotnet", "budgetflow.dll"]
```

### Essential `.dockerignore`
Ensure you place a `.dockerignore` file next to your `Dockerfile` so local build artifacts, Git history, and secrets are never sent to the Docker daemon:
```
**/.git
**/.vs
**/.idea
**/bin
**/obj
**/*.user
appsettings.Development.json
```

---

## 3. Production Database Migrations: The Multi-Instance Trap

> [!CAUTION]
> **The Multi-Instance Migration Disaster**:
> In development, developers often call `dbContext.Database.Migrate()` inside `Program.cs` on startup. 
> In a containerized cloud deployment (e.g. Kubernetes, Azure Container Apps, AWS ECS), if 3 new container replicas start up at the exact same moment, **all 3 will attempt to apply database schema migrations simultaneously**.
> This causes SQL deadlocks, corrupted migration history tables (`__EFMigrationsHistory`), and crashed instances!

### Safe Production Migration Strategies

1. **Idempotent SQL Scripts (Recommended for CI/CD)**:
   Generate an idempotent SQL script that checks if a migration was already applied before running it:
   ```bash
   dotnet ef migrations script -i -o migrations.sql
   ```
   Apply this script via your CI/CD pipeline or database administrator before deploying new container versions.

2. **EF Core Migration Bundles**:
   Package your migrations into a standalone, lightweight executable that runs as an isolated step in your deployment pipeline:
   ```bash
   dotnet ef migrations bundle -o bundle --self-contained
   ./bundle --connection "Server=...;Database=BudgetFlow;..."
   ```

---

## 4. Health Checks & Cloud Probes

Cloud orchestrators (Kubernetes, Azure Container Apps, AWS ECS, Google Cloud Run) require endpoints to monitor your application's lifecycle:
- **Liveness Probe (`/healthz/live`)**: Is the web server alive? (If not, restart the container).
- **Readiness Probe (`/healthz/ready`)**: Is the database reachable and can the app accept customer traffic? (If not, hold traffic until ready).

### Configuring ASP.NET Core Health Checks
```csharp
// Program.cs
builder.Services.AddHealthChecks()
    .AddDbContextCheck<BudgetFlowDbContext>("database_health_check");

var app = builder.Build();

// Lightweight liveness check (responds 200 OK if server process is responding)
app.MapHealthChecks("/healthz/live", new HealthCheckOptions
{
    Predicate = _ => false
});

// Deep readiness check (verifies database connectivity)
app.MapHealthChecks("/healthz/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready") || true
});
```

---

## 5. Automated CI/CD Deployment with GitHub Actions

Here is a production-ready GitHub Actions workflow deploying to container platforms (such as Azure Container Apps, Render, Railway, or AWS App Runner):

```yaml
# .github/workflows/deploy.yml
name: Build & Deploy BudgetFlow Online

on:
  push:
    branches: [ main ]

jobs:
  build-and-deploy:
    runs-on: ubuntu-latest

    steps:
    - name: Checkout Code
      uses: actions/checkout@v4

    - name: Setup .NET
      uses: actions/setup-dotnet@v4
      with:
        dotnet-version: '9.0.x'

    - name: Run Unit & Integration Tests
      run: dotnet test --configuration Release --verbosity normal

    - name: Log in to Container Registry
      uses: docker/login-action@v3
      with:
        registry: ghcr.io
        username: ${{ github.actor }}
        password: ${{ secrets.GITHUB_TOKEN }}

    - name: Build and Push Docker Image
      uses: docker/build-push-action@v5
      with:
        context: .
        push: true
        tags: ghcr.io/${{ github.repository }}/budgetflow:latest
```

---

## 6. Small Example: Cloud-Ready Program.cs Configuration

```csharp
var builder = WebApplication.CreateBuilder(args);

// Read port from environment or fallback to 8080
builder.WebHost.ConfigureKestrel(options =>
{
    options.AddServerHeader = false; // Security: Hide Kestrel server version
});

builder.Services.AddControllers();
builder.Services.AddHealthChecks()
    .AddDbContextCheck<BudgetFlowDbContext>();

var app = builder.Build();

// Enable Forwarded Headers so ASP.NET Core detects client IP and HTTPS behind reverse proxies
app.UseForwardedHeaders(new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
});

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseAuthorization();

// Cloud Health Check Endpoint
app.MapHealthChecks("/healthz");

app.MapControllers();

app.Run();
```

---

## 7. The BudgetFlow Exercise

1. **Multi-Stage Dockerfile**: Write a production-grade multi-stage `Dockerfile` with separate `build` and `runtime` stages, non-root `USER app`, and `ASPNETCORE_HTTP_PORTS=8080`.
2. **Dockerignore**: Create a `.dockerignore` file excluding `bin/`, `obj/`, `.git/`, and environment secrets.
3. **Health Checks**: Register database health checks in `Program.cs` and expose the `/healthz` endpoint.
4. **Production Configuration**: Demonstrate configuring connection strings via environment variables (`ConnectionStrings__DefaultConnection`) and explain how to apply migrations safely without causing multi-instance startup deadlocks.

---

## 8. Verification

Submit your code or run locally, then call `check_exercise(moduleId: "module-13")`.
Congratulations on completing the entire BudgetFlow curriculum! You are now fully equipped to build, architect, test, secure, and deploy enterprise ASP.NET Core applications online.
