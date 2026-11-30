# Module 2: Forms, Model Binding & Validation

Welcome to **Module 2** of BudgetFlow! Financial applications require strict input validation to avoid corruption, negative values where not permitted, and bad data.

---

## 1. Concept: Model Binding & Validation

ASP.NET Core binds incoming HTTP request data (form fields, query strings, route data) directly to C# models.

1. **Tag Helpers**:
   - `asp-for`: Couples an HTML input to a model property (sets `id`, `name`, and current value).
   - `asp-validation-for`: Renders property-level validation error messages.
   - `asp-validation-summary`: Displays top-level or model-level errors.
2. **Data Annotations**:
   Decorate ViewModel properties with validation rules:
   - `[Required(ErrorMessage = "Description is required")]`
   - `[Range(0.01, 1_000_000, ErrorMessage = "Amount must be greater than zero")]`
   - `[DataType(DataType.Date)]`
3. **Server Validation**:
   Never trust the client alone. In your action:
   ```csharp
   if (!ModelState.IsValid)
   {
       return View(model); // Re-renders the form with user inputs and errors!
   }
   ```

---

## 2. Small Example: Transaction ViewModel & Form

```csharp
// Models/TransactionCreateViewModel.cs
using System.ComponentModel.DataAnnotations;

public record TransactionCreateViewModel
{
    [Required(ErrorMessage = "Please provide a description")]
    [StringLength(100, ErrorMessage = "Description cannot exceed 100 characters")]
    public string Description { get; init; } = string.Empty;

    [Required]
    [Range(0.01, 1_000_000, ErrorMessage = "Amount must be between 0.01 and 1,000,000")]
    public decimal Amount { get; init; }

    [Required]
    public string Category { get; init; } = "General";

    [Required]
    [DataType(DataType.Date)]
    public DateTime Date { get; init; } = DateTime.Today;

    public bool IsExpense { get; init; } = true;

    // Optional receipt upload (Module 2 bonus: File Uploads via IFormFile)
    public IFormFile? Receipt { get; init; }
}
```

### File Uploads with `IFormFile` (Receipt Attachments)
When handling file uploads in HTML forms:
1. Always set `enctype="multipart/form-data"` on the `<form>`.
2. Securely validate uploaded files on the server:
   - Check file presence & size (`file.Length > 0 && file.Length <= 5 * 1024 * 1024`).
   - Validate extensions against an allowlist (`.jpg`, `.jpeg`, `.png`, `.pdf`). Never trust the client filename!
   - Generate a unique filename using `Guid.NewGuid() + extension` to prevent path traversal and overwriting existing files.
   - Save via `await file.CopyToAsync(fileStream)`.

```html
<!-- Views/Transactions/Create.cshtml -->
@model TransactionCreateViewModel

<h2>Record New Transaction</h2>

<form asp-action="Create" method="post" enctype="multipart/form-data" class="space-y-4">
    <div asp-validation-summary="ModelOnly" class="text-danger"></div>

    <div class="form-group">
        <label asp-for="Description"></label>
        <input asp-for="Description" class="form-control" />
        <span asp-validation-for="Description" class="text-danger"></span>
    </div>

    <div class="form-group">
        <label asp-for="Amount"></label>
        <input asp-for="Amount" class="form-control" type="number" step="0.01" />
        <span asp-validation-for="Amount" class="text-danger"></span>
    </div>

    <div class="form-group">
        <label asp-for="Receipt">Attach Receipt (Optional: JPG, PNG, PDF)</label>
        <input asp-for="Receipt" class="form-control" type="file" />
    </div>

    <button type="submit" class="btn btn-primary">Save Transaction</button>
</form>
```

---

## 3. The BudgetFlow Exercise

1. Create a `TransactionCreateViewModel` with validation attributes for Description, Amount, Category, and Date (and optional `IFormFile? Receipt`).
2. Build the `Create.cshtml` view using Tag Helpers (`asp-for`, `asp-validation-for`, and `enctype="multipart/form-data"`).
3. Implement the `[HttpPost]` action in your controller (or Razor Page handler):
   - Check `ModelState.IsValid`.
   - If invalid, return the view with the model.
   - If valid, validate receipt extension if present, store the transaction (in memory for now), and redirect.

---

## 4. Architect's Story: The "Over-Posting" Incident & Why We Use DTOs

> **Imagine this:** BudgetFlow is deployed to production. To save time, an engineer binds the HTTP form directly to the core database entity: `Transaction`.
>
> That database entity has sensitive fields: `Id`, `Amount`, `Description`, `UserId`, and an internal flag `IsAdminVerified`.
>
> A curious user opens their browser DevTools, inspects the form, and injects:
> `<input type="hidden" name="IsAdminVerified" value="true" />` and `<input type="hidden" name="UserId" value="admin" />`.
>
> When they click **Submit**, ASP.NET Core dutifully binds every matching property. The user just elevated their privileges! This classic enterprise vulnerability is known as an **Over-Posting (or Mass Assignment) attack**.
>
> Furthermore, when the server returns the raw entity back in a JSON response, internal database IDs and security tokens get leaked to the client.

### The Solution: Request and Response DTOs
This is why professional .NET architects **never expose raw database or domain models** across the HTTP boundary. Instead, we use **DTOs (Data Transfer Objects)**:

1. **Request DTOs (`TransactionCreateRequestDto` / `TransactionCreateViewModel`)**:
   - Act as a **strict security filter** at the front door.
   - Accepts *only* the specific fields the client is permitted to provide (`Amount`, `Description`, `Category`, `Date`). Any extra properties injected by a malicious user are cleanly ignored.
2. **Response DTOs (`TransactionSummaryResponseDto`)**:
   - Acts as a **curated delivery package**.
   - Shapes and exposes *only* the safe, formatted data the consumer needs to display (e.g. `Id`, `FormattedAmount`, `CategoryName`), keeping database internals private.
3. **Core Domain Model (`Transaction`)**:
   - Remains safe, private, and encapsulated inside your business logic and database layer.

---

## 5. Verification

Submit your code or run in your project, then call `check_exercise(moduleId: "module-02")`.
