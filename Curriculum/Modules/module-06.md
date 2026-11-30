# Module 6: C# Delegates, Lambdas & Advanced LINQ to Entities

Welcome to **Module 6**! A personal finance app is only as good as its insights. In this module, you will understand how C# language mechanics (delegates, lambdas, and expression trees) power LINQ to Entities, and build a high-performance analytics reporting engine.

---

## 1. C# Foundations: Delegates, Func, Action & Lambdas

Before LINQ can translate C# code into SQL, it relies on foundational functional programming primitives in .NET:

### 1. Delegates: Function Pointers for Loose Coupling
Calling a function directly by its hardcoded name creates tight coupling. A **delegate** is a type-safe function pointer: it holds the memory address of a method, allowing you to pass behavior as arguments.

### 2. Standard Generic Delegates in .NET
Instead of declaring custom delegate types, .NET provides universal built-in generic delegates:
- **`Action<T>`**: Points to a method that accepts parameter(s) and returns `void` (no return value).
  ```csharp
  Action<string> logMessage = msg => Console.WriteLine($"[Audit] {msg}");
  ```
- **`Func<T, TResult>`**: Points to a method that accepts parameter(s) and **returns a value** of type `TResult`. The last generic argument is always the return type!
  ```csharp
  Func<decimal, decimal, decimal> calculateTax = (amount, rate) => amount * rate;
  ```
- **`Predicate<T>`**: Shorthand for `Func<T, bool>` — a function that tests an input against a condition.

### 3. Lambdas vs Expression Trees
- **Lambda (`Func<Transaction, bool>`)**: Compiles to raw IL executable code. Executes in memory.
- **Expression Tree (`Expression<Func<Transaction, bool>>`)**: Compiles to an **Abstract Syntax Tree (AST)** data structure. EF Core reads this tree at runtime and translates your C# logic into raw SQL `WHERE` clauses!

---

## 2. Server-Side LINQ to Entities Best Practices

When querying relational databases through EF Core:

1. **`IQueryable<T>` vs `IEnumerable<T>`**:
   - `IQueryable`: Builds the SQL query expression tree on the database server.
   - `IEnumerable`: Pulls the entire table across the network into RAM first! Never use `IEnumerable` for database queries.
2. **`AsNoTracking()`**:
   Read-only queries bypass EF Core's change tracker, reducing memory allocation by ~40-60%.
3. **Eager Loading (`Include` & `ThenInclude`)**:
   Load related entities in a single SQL JOIN:
   ```csharp
   var transactions = await db.Transactions
       .AsNoTracking()
       .Include(t => t.Category)
       .ToListAsync();
   ```
4. **Server-side Aggregation**:
   Use `.GroupBy()`, `.Sum()`, `.Average()`, `.Count()`, and `.Select()` to let the database engine compute financial breakdowns.

---

## 3. Small Example: Category Breakdown Query

```csharp
public record CategorySpendingDto(string CategoryName, decimal TotalSpent, int TransactionCount, decimal AverageAmount);

public async Task<List<CategorySpendingDto>> GetMonthlySpendingByCategoryAsync(
    BudgetFlowDbContext db, int year, int month, CancellationToken ct = default)
{
    var startDate = new DateTime(year, month, 1);
    var endDate = startDate.AddMonths(1).AddTicks(-1);

    return await db.Transactions
        .AsNoTracking()
        .Where(t => t.IsExpense && t.Date >= startDate && t.Date <= endDate)
        .GroupBy(t => t.Category.Name)
        .Select(g => new CategorySpendingDto(
            g.Key,
            g.Sum(t => t.Amount),
            g.Count(),
            g.Average(t => t.Amount)
        ))
        .OrderByDescending(dto => dto.TotalSpent)
        .ToListAsync(ct);
}
```

---

## 4. The BudgetFlow Exercise

1. **Build a Generic Filter Helper**:
   - Create a helper or extension method that accepts a `Func<Transaction, bool>` or `Expression<Func<Transaction, bool>>` to filter transactions dynamically.
2. **Implement Analytics Reporting**:
   - Calculate total income, total expenses, and average transaction amount for a selected date range.
   - Query category spending with `.GroupBy(t => t.Category.Name)`, `.Sum()`, and `.Count()`.
   - Calculate net savings rate: `((TotalIncome - TotalExpenses) / TotalIncome) * 100`.
3. **Optimize with `AsNoTracking()`**:
   - Ensure all read-only analytics queries apply `.AsNoTracking()` and `.Include(t => t.Category)`.

---

## 5. Verification

Submit your code or run locally, then call `check_exercise(moduleId: "module-06")`.
