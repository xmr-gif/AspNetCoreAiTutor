# Module 3: State Management & Post-Redirect-Get

Welcome to **Module 3**! In financial applications, double-submitting a transaction by accidentally refreshing a completed POST request can cause accidental double charges.

---

## 1. Concept: PRG, TempData, and Preferences

1. **Post-Redirect-Get (PRG) Pattern**:
   - `POST /Transactions/Create` processes the submission.
   - On success, it issues an HTTP 302/303 redirect to `GET /Transactions`.
   - The browser issues a safe GET request. Pressing F5 only refreshes the list, preventing duplicate data.
2. **TempData**:
   - Stores data across a single HTTP redirect.
   - Internally backed by cookies or session state.
   - Example:
     ```csharp
     TempData["SuccessMessage"] = "Transaction recorded successfully!";
     return RedirectToAction(nameof(Index));
     ```
3. **Cookie Preferences**:
   - Store user preferences (currency symbol, theme, default view) in secure HTTP-only cookies:
     ```csharp
     Response.Cookies.Append("BudgetFlow_Currency", "EUR", new CookieOptions
     {
         HttpOnly = true,
         SameSite = SameSiteMode.Lax,
         Expires = DateTimeOffset.UtcNow.AddDays(365)
     });
     ```

---

## 2. Small Example: PRG & Cookie Helper

```csharp
[HttpPost]
[ValidateAntiForgeryToken]
public IActionResult Create(TransactionCreateViewModel model)
{
    if (!ModelState.IsValid)
    {
        return View(model);
    }

    _transactionStore.Add(model);

    TempData["AlertMessage"] = $"Added '{model.Description}' for {model.Amount:C}!";
    TempData["AlertType"] = "success";

    return RedirectToAction(nameof(Index));
}

[HttpPost]
public IActionResult SetCurrency(string currency)
{
    Response.Cookies.Append("BudgetFlow_Currency", currency, new CookieOptions
    {
        HttpOnly = true,
        SameSite = SameSiteMode.Lax,
        Expires = DateTimeOffset.UtcNow.AddYears(1)
    });

    return RedirectToAction("Index", "Dashboard");
}
```

---

## 3. The BudgetFlow Exercise

1. Update your transaction creation endpoint to implement the **Post-Redirect-Get** pattern.
2. Display a dismissible notification in your `_Layout.cshtml` or `Index.cshtml` whenever `TempData["AlertMessage"]` exists.
3. Allow the user to select their currency preference (`USD`, `EUR`, `GBP`) via a dropdown or endpoint, storing the selection in a cookie.
4. Read the cookie in your dashboard views to format financial amounts with the chosen currency symbol.

---

## 4. Verification

Submit your code or test locally, then call `check_exercise(moduleId: "module-03")`.
