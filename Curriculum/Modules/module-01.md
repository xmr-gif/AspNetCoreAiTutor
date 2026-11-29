# Module 1: Layouts & Dashboard Architecture

Welcome to **Module 1** of BudgetFlow! In this module, you will build the foundational user interface shell and financial dashboard of our personal finance tracker.

---

## 1. Concept: The ASP.NET Core Layout Engine

ASP.NET Core Razor uses a layout hierarchy to eliminate boilerplate HTML (HTML headers, CSS/JS includes, navigation bars, footers) across views:

1. **`_ViewStart.cshtml`**: Executed before every Razor view. It typically assigns the default layout:
   ```csharp
   @{
       Layout = "_Layout";
   }
   ```
2. **`_Layout.cshtml`**: The master template. It defines the common HTML shell and designates where the child view renders using:
   ```html
   <main role="main" class="container">
       @RenderBody()
   </main>
   ```
3. **Sections (`@RenderSection`)**: Allows child views to inject scripts, stylesheets, or page-specific breadcrumbs into specific slots in the layout:
   ```html
   @await RenderSectionAsync("Scripts", required: false)
   ```

---

## 2. Small Example: Clean Dashboard Layout

```html
<!-- Views/Shared/_Layout.cshtml -->
<!DOCTYPE html>
<html lang="en">
<head>
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1.0" />
    <title>@ViewData["Title"] - BudgetFlow</title>
    <link rel="stylesheet" href="~/css/site.css" />
</head>
<body class="bg-gray-50 text-gray-900">
    <header class="navbar navbar-dark bg-dark">
        <div class="container-fluid">
            <a class="navbar-brand font-bold" href="/">BudgetFlow</a>
            <nav>
                <a class="nav-link text-white" href="/">Dashboard</a>
                <a class="nav-link text-white" href="/Transactions">Transactions</a>
            </nav>
        </div>
    </header>

    <div class="container my-4">
        @RenderBody()
    </div>

    @await RenderSectionAsync("Scripts", required: false)
</body>
</html>
```

---

## 3. The BudgetFlow Exercise

Create the primary layout for BudgetFlow and implement the home **Dashboard view** (`Index.cshtml`):

1. Ensure `_ViewStart.cshtml` and `_Layout.cshtml` exist in `Views/Shared` (or `Pages/Shared` if using Razor Pages).
2. The layout must have:
   - Header with BudgetFlow branding and navigation links (Dashboard, Transactions).
   - `@RenderBody()` for view content.
   - Optional `@RenderSectionAsync("Scripts", required: false)`.
3. In `Index.cshtml`, create three summary metric cards:
   - **Total Balance** (e.g., `$12,450.00`)
   - **Monthly Income** (e.g., `$4,200.00`)
   - **Monthly Expenses** (e.g., `$1,850.00`)
4. Add a "Quick Action" button linking to `/Transactions/Create`.

---

## 4. Verification

When complete, call `check_exercise(moduleId: "module-01")`. The tutor will verify your layout structure, section rendering, and dashboard metrics!
