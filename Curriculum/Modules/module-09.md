# Module 9: RESTful Web APIs & Minimal APIs

Welcome to **Module 9**! Modern frontend applications (React, Angular, mobile apps) communicate with backend services over HTTP REST APIs. In this module, you will expose BudgetFlow using high-performance **Minimal APIs** in ASP.NET Core (.NET 10).

---

## 1. Concept: Minimal APIs vs Controllers

1. **Minimal APIs**:
   - Lambda-based endpoint routing introduced in .NET 6 and expanded with OpenAPI and TypedResults in .NET 8/9/10.
   - Near-zero allocation and superior throughput compared to full MVC controller pipelines.
2. **`TypedResults`**:
   Return strongly typed HTTP results for compile-time safety and automatic OpenAPI schema generation:
   - `TypedResults.Ok(data)` -> 200 OK
   - `TypedResults.Created($"/api/transactions/{id}", data)` -> 201 Created
   - `TypedResults.NotFound()` -> 404 Not Found
   - `TypedResults.ValidationProblem(errors)` -> 400 Bad Request
3. **Route Groups (`app.MapGroup`)**:
   Organize endpoints under common prefixes (e.g., `/api/v1/transactions`) with shared filters and authorization.

---

## 2. Small Example: Minimal API Endpoint Group

```csharp
public static class TransactionApi
{
    public static RouteGroupBuilder MapTransactionEndpoints(this RouteGroupBuilder group)
    {
        group.MapGet("/", async (ITransactionRepository repo, int page = 1, int size = 20) =>
        {
            var results = await repo.GetPaginatedAsync(page, size);
            return TypedResults.Ok(results);
        })
        .WithName("GetTransactions")
        .WithSummary("Retrieves paginated transactions");

        group.MapPost("/", async (CreateTransactionDto dto, ITransactionService service) =>
        {
            var created = await service.CreateAsync(dto);
            return TypedResults.Created($"/api/v1/transactions/{created.Id}", created);
        })
        .WithName("CreateTransaction")
        .WithSummary("Records a new financial transaction");

        return group;
    }
}

// In Program.cs:
app.MapGroup("/api/v1/transactions")
   .WithTags("Transactions")
   .MapTransactionEndpoints();
```

---

## 3. The BudgetFlow Exercise

1. Create a versioned route group: `/api/v1/transactions`.
2. Implement:
   - `GET /` (paginated list with page and pageSize query parameters).
   - `GET /{id}` (returns single transaction or 404).
   - `POST /` (validates DTO, creates record, returns 201 Created with Location header).
   - `DELETE /{id}` (removes record, returns 204 NoContent or 404).
3. Ensure entity models are NEVER exposed directly; use DTO records for requests and responses.

---

## 4. Verification

Submit your code or run locally, then call `check_exercise(moduleId: "module-09")`.
