# Module 9: RESTful Web APIs, Status Codes & Minimal APIs

Welcome to **Module 9**! Modern frontend applications (React, Angular, Vue, Mobile apps) decouple their UI by consuming backend Web APIs over HTTP exchanging JSON. In this module, you will build production-grade, RESTful endpoints using both **API Controllers** and high-performance **Minimal APIs** in ASP.NET Core (.NET 10).

---

## 1. Concept: RESTful Standards & Architectural Constraints

An API that simply exchanges JSON is an *API simple*. To be truly **RESTful**, a service must adhere to the 6 core architectural constraints defined by Roy Fielding:

1. **Client-Server**: The frontend (V) is completely separated from backend data/logic (MC). They communicate strictly via JSON or XML over HTTP.
2. **Stateless (Sans état)**: The server stores NO client session state between requests. Every single HTTP request must contain all the context, headers, and authentication tokens required to understand and process it.
3. **Cacheable (Mise en cache)**: Responses must explicitly define whether they can be cached by clients or intermediaries (e.g., `Cache-Control` headers) to reduce server load and latency.
4. **Layered System (Système en couches)**: The client cannot tell whether it is connected directly to the end server or to an intermediary (API Gateway, reverse proxy, load balancer).
5. **Uniform Interface (Interface Uniforme)**: Resources are identified by standard URIs (nouns, not verbs: `/api/transactions`, NOT `/api/getTransactions`), manipulated through representations, and self-descriptive.
6. **Code on Demand** (Optional): Servers can temporarily extend client functionality by transferring executable code (e.g., scripts).

---

## 2. HTTP Verbs & Exact Status Codes Matrix

A professional RESTful API strictly aligns HTTP verbs with idempotent semantics and standard RFC status codes:

| HTTP Verb | Safe? | Idempotent? | Expected Success Code | Failure Codes | Purpose |
|:---|:---:|:---:|:---:|:---:|:---|
| **GET** | ✅ Yes | ✅ Yes | `200 OK` | `404 Not Found` | Read resource collection or single item |
| **POST** | ❌ No | ❌ No | `201 Created` *(Must include `Location` header)* | `400 Bad Request` | Create a new resource |
| **PUT** | ❌ No | ✅ Yes | `200 OK` or `204 NoContent` | `400 Bad Request`, `404 Not Found`, `409 Conflict` | Full replacement/update of resource |
| **PATCH**| ❌ No | ❌ No | `200 OK` or `204 NoContent` | `400 Bad Request`, `404 Not Found` | Partial update of resource fields |
| **DELETE**| ❌ No | ✅ Yes | `204 NoContent` | `404 Not Found`, `409 Conflict` (FK constraint) | Delete resource |

> [!IMPORTANT]
> **The `201 Created` Contract**:
> When a `POST` creates a resource, returning `200 OK` is a REST antipattern! You must return `201 Created` accompanied by a `Location` response header indicating the URI of the newly created resource:
> ```csharp
> return CreatedAtAction(nameof(GetById), new { id = transaction.Id }, responseDto);
> // Or in Minimal APIs:
> return TypedResults.Created($"/api/transactions/{transaction.Id}", responseDto);
> ```

---

## 3. RFC 7807: Standard `ProblemDetails`

When errors occur (validation failures, conflicts, or unhandled exceptions), returning raw strings or unstructured errors breaks frontend error parsers. ASP.NET Core natively implements **RFC 7807 `ProblemDetails`**:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "detail": "Amount must be greater than zero.",
  "instance": "/api/v1/transactions",
  "traceId": "00-84a1d8234-b9c1-00"
}
```

Enable standard ProblemDetails in `Program.cs`:
```csharp
builder.Services.AddProblemDetails();
```

---

## 4. Cross-Origin Resource Sharing (CORS)

When a web browser executes JavaScript (e.g., React on `http://localhost:3000`) requesting your API on `https://localhost:7001`, the browser's **Same-Origin Policy** blocks the response unless your API explicitly returns CORS response headers.

> [!WARNING]
> **Production Security**:
> `AllowAnyOrigin()` is convenient in local development, but in production, **never** allow wildcard origins! Always whitelist explicit allowed origins:

```csharp
builder.Services.AddCors(options =>
{
    options.AddPolicy("FrontendPolicy", policy =>
    {
        policy.WithOrigins("https://app.budgetflow.com", "http://localhost:3000")
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

// Middleware pipeline placement (After Routing, BEFORE Authorization):
app.UseRouting();
app.UseCors("FrontendPolicy");
app.UseAuthorization();
```

---

## 5. Architectural Approaches: Minimal APIs vs Controllers

ASP.NET Core supports two primary API styles:

1. **Minimal APIs**:
   - Lambda-based endpoint routing introduced in .NET 6 and expanded in .NET 8/9/10.
   - Near-zero allocations, blazing fast throughput, perfect for microservices.
   - Uses `TypedResults` for compile-time type checking and automated OpenAPI schema extraction.
2. **API Controllers (`[ApiController]`)**:
   - Class-based with attribute routing (`[Route("api/[controller]")]`).
   - Ideal for large, multi-team enterprise applications with complex model binding and filters.

---

## 6. Small Example: Minimal API with TypedResults & DTOs

```csharp
public static class TransactionApiEndpoints
{
    public static RouteGroupBuilder MapTransactionApi(this RouteGroupBuilder group)
    {
        // GET /api/v1/transactions
        group.MapGet("/", async (ITransactionRepository repo, int page = 1, int size = 20) =>
        {
            var results = await repo.GetPaginatedAsync(page, size);
            return TypedResults.Ok(results);
        })
        .WithName("GetTransactions")
        .WithSummary("Retrieves paginated transactions");

        // GET /api/v1/transactions/{id}
        group.MapGet("/{id:int}", async (int id, ITransactionRepository repo) =>
        {
            var tx = await repo.GetByIdAsync(id);
            return tx is not null
                ? TypedResults.Ok(tx)
                : (IResult)TypedResults.NotFound();
        })
        .WithName("GetTransactionById");

        // POST /api/v1/transactions
        group.MapPost("/", async (CreateTransactionRequest dto, ITransactionService service) =>
        {
            if (dto.Amount <= 0)
            {
                return Results.ValidationProblem(new Dictionary<string, string[]>
                {
                    ["Amount"] = ["Amount must be positive."]
                });
            }

            var created = await service.CreateAsync(dto);
            return TypedResults.Created($"/api/v1/transactions/{created.Id}", created);
        })
        .WithName("CreateTransaction");

        // DELETE /api/v1/transactions/{id}
        group.MapDelete("/{id:int}", async (int id, ITransactionRepository repo) =>
        {
            var deleted = await repo.DeleteAsync(id);
            return deleted ? TypedResults.NoContent() : (IResult)TypedResults.NotFound();
        })
        .WithName("DeleteTransaction");

        return group;
    }
}
```

---

## 7. The BudgetFlow Exercise

1. **Route Group**: Create a versioned route group: `/api/v1/transactions`.
2. **Implement Complete REST CRUD**:
   - `GET /` (paginated list with page and pageSize, returns 200 OK).
   - `GET /{id}` (returns single item with 200 OK, or 404 Not Found).
   - `POST /` (validates DTO, creates record, returns `201 Created` with `Location` header).
   - `PUT /{id}` (updates record, returns `200 OK` or `204 NoContent`, returns `400 Bad Request` if route ID doesn't match body ID, or `404 Not Found`).
   - `DELETE /{id}` (removes record, returns `204 NoContent` or `404 Not Found`).
3. **CORS & ProblemDetails**:
   - Configure a CORS policy whitelisting your frontend client.
   - Register `AddProblemDetails()` for standard RFC 7807 error formatting.
4. **Never Expose Database Entities**: Use request and response DTO records exclusively.

---

## 8. Verification

Submit your code or run locally, then call `check_exercise(moduleId: "module-09")`.
