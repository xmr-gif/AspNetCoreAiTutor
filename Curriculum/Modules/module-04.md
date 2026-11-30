# Module 4: Middleware, Action Filters & Clean Program.cs

Welcome to **Module 4**! Production financial platforms require robust cross-cutting concerns: performance timing, security headers, request logging, centralized error handling, and a clean, maintainable startup architecture.

---

## 1. Concept: The ASP.NET Core Request Pipeline

ASP.NET Core processes requests through an ordered pipeline of **Middleware**:

```
Request ---> [ Middleware 1: Exception Handling ]
               ---> [ Middleware 2: Timing & Security Headers ]
                      ---> [ Routing / Action Filters ]
                             ---> [ Controller / Minimal Endpoint ]
```

### 1.1 Custom Middleware
Middleware executes before and after downstream components. Ideal for request-wide operations like latency tracking:
```csharp
public class RequestTimingMiddleware(RequestDelegate next, ILogger<RequestTimingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var sw = Stopwatch.StartNew();
        context.Response.OnStarting(() =>
        {
            sw.Stop();
            context.Response.Headers["X-Response-Time-Ms"] = sw.ElapsedMilliseconds.ToString();
            return Task.CompletedTask;
        });

        await next(context);
    }
}
```

### 1.2 Action Filters (`ActionFilterAttribute`)
Filters execute around specific controller actions or endpoints. They inspect arguments, validate ModelState, and record audit trails for sensitive financial mutations:
```csharp
public class AuditLogActionFilter(ILogger<AuditLogActionFilter> logger) : ActionFilterAttribute
{
    public override void OnActionExecuting(ActionExecutingContext context)
    {
        var action = context.ActionDescriptor.DisplayName;
        var method = context.HttpContext.Request.Method;
        var user = context.HttpContext.User.Identity?.Name ?? "Anonymous";

        logger.LogInformation("AUDIT: Financial operation {Action} invoked via {Method} by {User}",
            action, method, user);

        base.OnActionExecuting(context);
    }
}
```

### 1.3 Best Practice: "Soulager Program.cs" via Extension Methods
In team projects, keeping all service registrations and middleware wiring directly inside `Program.cs` turns it into an unmaintainable "God file" that causes frequent Git merge conflicts.

> [!TIP]
> **Extension Methods on `IServiceCollection`**:
> Group related registrations into dedicated extension methods inside an `Extensions/` folder (e.g. `ServiceCollectionExtensions.cs`).
>
> ⚠️ **Design Warning**: Extend `IServiceCollection` (or `IApplicationBuilder`), **not** `WebApplicationBuilder` directly. Extending `WebApplicationBuilder` couples your extension to the host builder rather than the service container, violating the Single Responsibility Principle (SRP).

```csharp
// Extensions/ServiceCollectionExtensions.cs
public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddBudgetFlowInfrastructure(
        this IServiceCollection services, IConfiguration configuration)
    {
        // Database, repositories, caching, and custom services
        services.AddScoped<AuditLogActionFilter>();
        return services;
    }
}

// In Program.cs:
builder.Services.AddBudgetFlowInfrastructure(builder.Configuration);
```

### 1.4 Global Exception Handling & Compression
- **Global Error Handling**: An `ExceptionMiddleware` catches unhandled exceptions uniformly, preventing raw stack traces or internal DB connection strings from leaking to clients in production.
- **HTTP Compression & Response Caching**:
  - `builder.Services.AddResponseCompression()` (Brotli/GZip) reduces network payload size.
  - `[ResponseCache(Duration = 60, Location = ResponseCacheLocation.Client)]` prevents repeated database queries for rarely changing data (like category lists).

---

## 2. Small Example: Clean Pipeline & Middleware Extension

```csharp
// Extensions/ApplicationBuilderExtensions.cs
public static class ApplicationBuilderExtensions
{
    public static IApplicationBuilder UseRequestTiming(this IApplicationBuilder app)
    {
        return app.UseMiddleware<RequestTimingMiddleware>();
    }
}

// Program.cs remains clean and readable (Uncle Bob clean code):
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add<AuditLogActionFilter>(); // Global financial audit
});
builder.Services.AddBudgetFlowInfrastructure(builder.Configuration);

var app = builder.Build();

app.UseRequestTiming();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthorization();
app.MapDefaultControllerRoute();

app.Run();
```

---

## 3. The BudgetFlow Exercise

1. **Request Timing Middleware**: Create `RequestTimingMiddleware` that measures processing time and appends the `X-Response-Time-Ms` response header.
2. **Audit Filter**: Create an `AuditLogActionFilter` that logs the HTTP method, action name, and user for financial operations.
3. **Clean Program.cs**: Create an `Extensions/ServiceCollectionExtensions.cs` class with an extension method on `IServiceCollection` (e.g., `AddBudgetFlowServices`) to decouple service registration from `Program.cs`.
4. Register the middleware and filter cleanly in your pipeline.

---

## 4. Verification

Submit your code or test locally, then call `check_exercise(moduleId: "module-04")`.
