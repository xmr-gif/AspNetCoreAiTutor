# Module 4: Middleware & Action Filters

Welcome to **Module 4**! Production financial platforms require cross-cutting concerns: performance timing, security headers, request logging, and audit tracking.

---

## 1. Concept: The ASP.NET Core Request Pipeline

ASP.NET Core processes requests through an ordered pipeline of **Middleware**:

```
Request ---> [ Middleware 1: Logging ]
               ---> [ Middleware 2: Security Headers ]
                      ---> [ Routing / Filters ]
                             ---> [ Controller / Endpoint ]
```

1. **Custom Middleware**:
   Executes before and after downstream components. Ideal for request-wide operations like latency tracking.
   ```csharp
   public class RequestTimingMiddleware
   {
       private readonly RequestDelegate _next;
       public RequestTimingMiddleware(RequestDelegate next) => _next = next;

       public async Task InvokeAsync(HttpContext context)
       {
           var sw = Stopwatch.StartNew();
           context.Response.OnStarting(() => {
               sw.Stop();
               context.Response.Headers["X-Response-Time-Ms"] = sw.ElapsedMilliseconds.ToString();
               return Task.CompletedTask;
           });
           await _next(context);
       }
   }
   ```
2. **Action Filters (`ActionFilterAttribute`)**:
   Scoped to MVC / API actions. Can inspect action arguments, modify action results, and record audit trails.

---

## 2. Small Example: Audit Action Filter

```csharp
// Filters/AuditLogActionFilter.cs
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Logging;

public class AuditLogActionFilter : ActionFilterAttribute
{
    private readonly ILogger<AuditLogActionFilter> _logger;

    public AuditLogActionFilter(ILogger<AuditLogActionFilter> logger)
    {
        _logger = logger;
    }

    public override void OnActionExecuting(ActionExecutingContext context)
    {
        var action = context.ActionDescriptor.DisplayName;
        var method = context.HttpContext.Request.Method;
        var ip = context.HttpContext.Connection.RemoteIpAddress?.ToString();

        _logger.LogInformation("AUDIT: Financial action {Action} invoked via {Method} from {IP}",
            action, method, ip);

        base.OnActionExecuting(context);
    }
}
```

---

## 3. The BudgetFlow Exercise

1. Create a `RequestTimingMiddleware` that measures request processing time and adds an `X-Response-Time-Ms` header to the response.
2. Register the middleware in `Program.cs` via `app.UseMiddleware<RequestTimingMiddleware>()`.
3. Create an `AuditLogActionFilter` that logs mutating actions (POST, PUT, DELETE) on financial transactions.
4. Apply the audit filter either globally or directly to transaction mutation actions.

---

## 4. Verification

Submit your code or test locally, then call `check_exercise(moduleId: "module-04")`.
