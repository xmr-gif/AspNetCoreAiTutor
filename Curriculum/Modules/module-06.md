# Module 6: Advanced Queries with LINQ

Welcome to **Module 6**! A personal finance app is only as good as its insights. In this module, you will build an analytics reporting engine using advanced **LINQ** queries translated to SQL.

---

## 1. Concept: Server-Side LINQ Execution

1. **`IQueryable<T>` vs `IEnumerable<T>`**:
   - `IQueryable` builds an expression tree that EF Core translates directly into efficient SQL queries.
   - `IEnumerable` loads rows into local memory first and filters in C# (disastrous for large financial datasets).
2. **`AsNoTracking()`**:
   Read-only queries bypass EF Core's change tracker, reducing memory allocation by ~40-60%.
3. **Server-side Aggregation**:
   Use `.GroupBy()`, `.Sum()`, and `.Select()` to let the database engine compute category breakdowns.

---

## 2. Small Example: Category Breakdown Query

```csharp
public record CategorySpendingDto(string CategoryName, decimal TotalSpent, int TransactionCount);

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
            g.Count()
        ))
        .OrderByDescending(dto => dto.TotalSpent)
        .ToListAsync(ct);
}
```

---

## 3. The BudgetFlow Exercise

1. Implement an analytics service method that calculates:
   - Total income and total expenses for a selected date range.
   - Category spending breakdown with total amount and transaction count.
   - Net savings rate: `((TotalIncome - TotalExpenses) / TotalIncome) * 100`.
2. Ensure all queries apply `AsNoTracking()` for read operations.
3. Validate that queries translate to SQL without triggering client-side evaluation warnings.

---

## 4. Verification

Submit your code or run locally, then call `check_exercise(moduleId: "module-06")`.
