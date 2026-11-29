# Module 7: Pagination, Sorting & Filtering

Welcome to **Module 7**! When transaction history grows into thousands of entries, fetching the entire table crashes browser performance and exhausts server memory. We need scalable server-side pagination and safe dynamic sorting.

---

## 1. Concept: Server-Side Pagination & Safe Sorting

1. **`Skip` and `Take`**:
   Translates directly to SQL `OFFSET` and `FETCH NEXT` (or `LIMIT` and `OFFSET` in SQLite).
2. **`PaginatedList<T>` Pattern**:
   A reusable, generic wrapper holding:
   - Current items for page `p`
   - `PageIndex` and `TotalPages`
   - Navigation booleans: `HasPreviousPage`, `HasNextPage`
3. **Safe Sorting**:
   Never concatenate arbitrary query strings into SQL. Map trusted sort keys (e.g. `date_desc`, `amount_asc`) via pattern matching or expression trees.

---

## 2. Small Example: Reusable PaginatedList<T>

```csharp
public class PaginatedList<T> : List<T>
{
    public int PageIndex { get; }
    public int TotalPages { get; }
    public int TotalCount { get; }

    public PaginatedList(List<T> items, int count, int pageIndex, int pageSize)
    {
        PageIndex = pageIndex;
        TotalPages = (int)Math.Ceiling(count / (double)pageSize);
        TotalCount = count;
        AddRange(items);
    }

    public bool HasPreviousPage => PageIndex > 1;
    public bool HasNextPage => PageIndex < TotalPages;

    public static async Task<PaginatedList<T>> CreateAsync(
        IQueryable<T> source, int pageIndex, int pageSize, CancellationToken ct = default)
    {
        var count = await source.CountAsync(ct);
        var items = await source
            .Skip((pageIndex - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return new PaginatedList<T>(items, count, pageIndex, pageSize);
    }
}
```

---

## 3. The BudgetFlow Exercise

1. Create the generic `PaginatedList<T>` class with asynchronous factory method.
2. Build a transaction query endpoint accepting `pageIndex`, `pageSize`, `searchString`, and `sortOrder`.
3. Support sorting by Date (asc/desc), Amount (asc/desc), and Category.
4. Render UI controls for Previous Page, Next Page, and current page status (`Page X of Y`).

---

## 4. Verification

Submit your code or run locally, then call `check_exercise(moduleId: "module-07")`.
