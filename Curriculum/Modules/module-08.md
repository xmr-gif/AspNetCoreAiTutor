# Module 8: SOLID & Clean Architecture

Welcome to **Module 8**! As applications expand, putting database logic directly into controllers creates bloated, unmaintainable code that is nearly impossible to unit-test. Now we refactor BudgetFlow using **SOLID principles** and Clean Architecture layers.

---

## 1. Concept: Clean Layering & Dependency Inversion

1. **Single Responsibility Principle (SRP)**:
   - Controllers: HTTP routing, input acceptance, view/result generation.
   - Services: Business logic, budget threshold validation, balance calculation.
   - Repositories: Data persistence and query execution.
2. **Dependency Inversion Principle (DIP)**:
   High-level modules should depend on abstractions (`ITransactionRepository`, `ITransactionService`), not concrete implementations.
3. **DI Lifetimes**:
   - `Transient`: New instance every time it is requested.
   - `Scoped`: One instance per HTTP request (ideal for `DbContext` and repositories).
   - `Singleton`: One instance across the entire application lifetime.
   *Beware of captive dependencies: never inject a Scoped service into a Singleton!*

---

## 2. Small Example: Repository & Service Contracts

```csharp
public interface ITransactionRepository
{
    Task<Transaction?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<PaginatedList<Transaction>> GetPaginatedAsync(int page, int size, CancellationToken ct = default);
    Task AddAsync(Transaction transaction, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
}

public interface ITransactionService
{
    Task<TransactionResult> RecordTransactionAsync(TransactionCreateDto dto, CancellationToken ct = default);
    Task<BudgetHealthSummary> GetBudgetHealthAsync(CancellationToken ct = default);
}

// In Program.cs:
builder.Services.AddScoped<ITransactionRepository, TransactionRepository>();
builder.Services.AddScoped<ITransactionService, TransactionService>();
```

---

## 3. The BudgetFlow Exercise

1. Define `ITransactionRepository` and implement it using EF Core.
2. Define `ITransactionService` to encapsulate business logic (e.g. alert if spending exceeds monthly category budget).
3. Register your repository and service in `Program.cs` with `AddScoped`.
4. Refactor your controllers or API handlers to only accept injected interfaces.

---

## 4. Verification

Submit your code or run locally, then call `check_exercise(moduleId: "module-08")`.
