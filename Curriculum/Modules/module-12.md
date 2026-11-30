# Module 12: Microservices, API Gateway (YARP) & Event-Driven Architecture

Welcome to **Module 12**! In this capstone module, you will learn how enterprise platforms scale beyond a single monolith into a distributed **Microservices Architecture**. You will build an **API Gateway with YARP (Yet Another Reverse Proxy)**, implement **Centralized Token Offloading**, and guarantee reliable asynchronous communication with the **Transactional Outbox Pattern**.

---

## 1. Concept: Monolith vs Microservices & The Need for an API Gateway

In a monolithic architecture, everything (Auth, Transactions, Budgets, Notifications) lives inside one process. In a microservices architecture, each domain is an independent, independently deployable service.

However, exposing internal microservices directly to client applications causes serious problems:
- **Port and URL Chaos**: Clients must know the host/port for every service (`localhost:5001`, `localhost:5002`...).
- **Security Exposure**: Exposes internal service network topologies and IP addresses.
- **CORS & Auth Duplication**: Every service must handle CORS and duplicate JWT validation logic.

### Solution: The API Gateway Pattern
An API Gateway sits as the single strategic perimeter in front of all microservices:
1. **Security & IP Masking**: Hides downstream microservice IPs from the public internet.
2. **SSL Termination**: Terminates HTTPS certificates at the gateway.
3. **Load Balancing & Canary Releases**: Distributes traffic across replicas or splits traffic (e.g. 90% V1, 10% V2).
4. **Rate Limiting**: Protects downstream services from denial-of-service abuse.
5. **Centralized Authentication Offloading**: Authenticates users once at the gateway and injects verified identity headers downstream.

---

## 2. API Gateway with YARP (Yet Another Reverse Proxy)

**YARP** is an open-source, ultra-high-performance reverse proxy library engineered by Microsoft for ASP.NET Core:
```bash
dotnet add package Yarp.ReverseProxy
```

### 2.1 Configuring YARP in `appsettings.json`
YARP separates traffic management into **Routes** (which URLs to intercept) and **Clusters** (where to forward them):

```json
{
  "ReverseProxy": {
    "Routes": {
      "auth-route": {
        "ClusterId": "auth-cluster",
        "Match": {
          "Path": "/api/auth/{**catch-all}"
        }
      },
      "transactions-route": {
        "ClusterId": "transactions-cluster",
        "AuthorizationPolicy": "AuthenticatedPolicy",
        "Match": {
          "Path": "/api/transactions/{**catch-all}"
        },
        "Transforms": [
          { "RequestHeader": "X-User-Id", "Set": "{Claim:sub}" },
          { "RequestHeader": "X-User-Role", "Set": "{Claim:role}" }
        ]
      }
    },
    "Clusters": {
      "auth-cluster": {
        "Destinations": {
          "auth-service-1": { "Address": "http://localhost:5101" }
        }
      },
      "transactions-cluster": {
        "Destinations": {
          "transactions-service-1": { "Address": "http://localhost:5102" }
        }
      }
    }
  }
}
```

### 2.2 Program.cs in the Gateway
```csharp
var builder = WebApplication.CreateBuilder(args);

// Register YARP Reverse Proxy loaded from appsettings
builder.Services.AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(/* JWT configuration */);

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AuthenticatedPolicy", policy => policy.RequireAuthenticatedUser());
});

var app = builder.Build();

app.UseAuthentication();
app.UseAuthorization();

// Route all requests through YARP
app.MapReverseProxy();

app.Run();
```

---

## 3. Centralized Token Offloading (The Token Offload Pattern)

In a naive architecture, the Gateway passes the raw JWT token downstream, forcing **every downstream microservice** to re-parse, cryptographically verify, and extract claims from the token. This wastes CPU cycles and duplicates authentication configuration across every service.

> [!TIP]
> **The Token Offloading Pattern**:
> 1. The Gateway validates the JWT token at the edge using `AddJwtBearer()`.
> 2. YARP applies a **Transform** that extracts the user's claims (`sub`, `role`) and injects them into downstream HTTP request headers:
>    ```
>    X-User-Id: 42
>    X-User-Role: Admin
>    ```
> 3. Downstream microservices no longer need JWT libraries or token validation keys! They simply read:
>    ```csharp
>    var userId = context.Request.Headers["X-User-Id"].ToString();
>    ```
> 4. Internal services are placed on a private network, inaccessible from the public internet.

---

## 4. Asynchronous Events & The Transactional Outbox Pattern

While client ingress is synchronous HTTP via the YARP Gateway, inter-service communication between microservices should be **asynchronous** and event-driven.

### The Dual-Write Problem
If a service saves a transaction to the database and immediately sends an event to a message broker (RabbitMQ/Kafka), a crash or network drop between the two actions causes state inconsistency.

### The Solution: Transactional Outbox
1. Write both the `Transaction` entity and an `OutboxMessage` in the **same atomic database transaction**.
2. A background worker (`BackgroundService`) continuously reads pending outbox messages, publishes them to the message broker, and marks them as processed.

---

## 5. Small Example: Outbox Entity & Dispatcher

```csharp
public class OutboxMessage
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string EventType { get; set; } = string.Empty;
    public string Payload { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ProcessedAtUtc { get; set; }
}

public async Task SaveTransactionWithOutboxAsync(BudgetFlowDbContext db, Transaction tx)
{
    using var transaction = await db.Database.BeginTransactionAsync();

    db.Transactions.Add(tx);

    var integrationEvent = new TransactionCreatedIntegrationEvent(
        tx.Id, tx.Amount, tx.Description, DateTime.UtcNow);

    db.Set<OutboxMessage>().Add(new OutboxMessage
    {
        EventType = nameof(TransactionCreatedIntegrationEvent),
        Payload = JsonSerializer.Serialize(integrationEvent)
    });

    await db.SaveChangesAsync();
    await transaction.CommitAsync();
}
```

---

## 6. The BudgetFlow Exercise

1. **YARP API Gateway Configuration**:
   - Create an `appsettings.json` section for `ReverseProxy` defining routes for `/api/transactions` and `/api/auth` routing to corresponding clusters.
2. **Token Offloading**:
   - Configure YARP request transforms to inject `X-User-Id` downstream from the authenticated user's `sub` claim.
3. **Transactional Outbox**:
   - Create an `OutboxMessage` table/entity.
   - Implement an atomic write operation saving the financial transaction and an outbox event within a single database transaction.
   - Implement an `OutboxDispatcherWorker` background service that polls for pending outbox items and marks them processed.

---

## 7. Verification

Submit your code or run locally, then call `check_exercise(moduleId: "module-12")`.
Great work! Ready to take BudgetFlow live? Proceed to **Module 13: Production Deployment, Docker & Cloud Hosting**.
