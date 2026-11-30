# Module 7: Pagination, Partial Views & Dynamic AJAX Filtering

Welcome to **Module 7**! When transaction history grows into thousands of records, fetching the entire table crashes browser performance and exhausts server memory. Furthermore, forcing a full page reload every time the user clicks "Next Page" or filters by category ruins user experience.

In this module, you will build scalable server-side pagination with generic types (`<T>`) and dynamic partial-page rendering with AJAX.

---

## 1. Concept: Server-Side Pagination & Partial Rendering

### 1. `Skip` and `Take` (SQL Offset & Fetch)
Never paginate in memory after calling `.ToList()`. Apply `.Skip((pageIndex - 1) * pageSize).Take(pageSize)` directly on the database `IQueryable`. The database engine returns *only* the requested page rows.

### 2. Partial Views (`_TransactionTablePartial.cshtml`)
A **Partial View** renders a reusable fragment of HTML without duplicating the master `_Layout.cshtml` header and footer.
- Controller return: `return PartialView("_TransactionTablePartial", model);`
- In Razor: `<partial name="_TransactionTablePartial" model="Model.Transactions" />`

### 3. Dynamic Partial Updates with AJAX (No Full Page Reload)
Instead of submitting full form requests that reload the entire webpage:
```javascript
// Using fetch or jQuery to reload only the transaction table
async function loadPage(pageIndex) {
    const response = await fetch(`/Transactions/TablePartial?pageIndex=${pageIndex}`);
    const html = await response.text();
    document.getElementById("transaction-table-container").innerHTML = html;
}
```

### 4. Cascading Dropdowns via Partial AJAX
When a user selects a primary Category (e.g. "Housing"), an asynchronous request fetches the dependent sub-categories (e.g. "Rent", "Electricity", "Internet") and updates the subcategory dropdown dynamically without reloading the page.

---

## 2. Small Example: Generic `PaginatedList<T>`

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

1. **Implement Generic `PaginatedList<T>`**:
   - Create `PaginatedList<T>` with `HasPreviousPage`, `HasNextPage`, and asynchronous `CreateAsync` factory.
2. **Build Partial View for Transaction Grid**:
   - Extract the transaction HTML table into `Views/Transactions/_TransactionTablePartial.cshtml`.
   - Add a controller action `TablePartial(int pageIndex, string sortOrder)` returning `PartialView`.
3. **Add Asynchronous Pagination via JavaScript / Fetch**:
   - Wire pagination buttons with client-side `fetch()` to update the table container dynamically without reloading the entire page.
4. **Implement Dynamic Category Filtering (Cascading)**:
   - Add an AJAX endpoint returning subcategories or filtered results based on selected category.

---

## 4. Verification

Submit your code or run locally, then call `check_exercise(moduleId: "module-07")`.
