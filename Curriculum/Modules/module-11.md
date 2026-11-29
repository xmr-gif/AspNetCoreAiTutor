# Module 11: Caching & Background Processing

Welcome to **Module 11**! Calculating complex financial analytics on every single page request wastes database CPU. Furthermore, automated budget monitoring (e.g. checking if monthly spending exceeds limits) requires recurring asynchronous processing.

---

## 1. Concept: Caching & Background Workers

1. **`IMemoryCache` vs `IDistributedCache`**:
   - `IMemoryCache`: Fastest, in-process cache. Ideal for single-instance apps or immutable reference data.
   - `IDistributedCache`: Shared cache across multiple server replicas (e.g., Redis).
2. **Proactive Invalidation (Cache-Aside Pattern)**:
   - Check cache first. On miss, query database, store result with sliding/absolute expiration, and return.
   - When a transaction is added or deleted, evict or invalidate the cached analytics summary.
3. **`BackgroundService` & Scoped Resolution**:
   - `BackgroundService` is a Singleton running in the background.
   - To use `DbContext` or repositories (Scoped) inside a Singleton worker, you MUST inject `IServiceScopeFactory` and create an explicit scope:
     ```csharp
     using var scope = scopeFactory.CreateScope();
     var db = scope.ServiceProvider.GetRequiredService<BudgetFlowDbContext>();
     ```

---

## 2. Small Example: Periodic Background Worker

```csharp
public class DailyBudgetAuditWorker(
    IServiceScopeFactory scopeFactory,
    ILogger<DailyBudgetAuditWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var timer = new PeriodicTimer(TimeSpan.FromHours(24));

        while (!stoppingToken.IsCancellationRequested &&
               await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                logger.LogInformation("Running daily budget threshold analysis...");
                using var scope = scopeFactory.CreateScope();
                var service = scope.ServiceProvider.GetRequiredService<ITransactionService>();
                await service.EvaluateDailyBudgetLimitsAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error occurred during daily budget audit execution");
            }
        }
    }
}
```

---

## 3. The BudgetFlow Exercise

1. Wrap the monthly category spending report with `IMemoryCache` (5-minute expiration).
2. Implement cache eviction when new transactions are recorded.
3. Build a `DailyBudgetAlertWorker` extending `BackgroundService` using `PeriodicTimer`.
4. Properly resolve scoped dependencies using `IServiceScopeFactory` inside the worker loop.

---

## 4. Verification

Submit your code or run locally, then call `check_exercise(moduleId: "module-11")`.
