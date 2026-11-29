# Module 10: Authentication & Authorization with JWT

Welcome to **Module 10**! Financial data is strictly confidential. In this module, you will secure BudgetFlow using **JSON Web Tokens (JWT)** and claims-based authorization so users only access their own transactions.

---

## 1. Concept: JWT Authentication Pipeline

1. **Authentication vs Authorization**:
   - Authentication: *Who are you?* (Validated by JWT signature and claims).
   - Authorization: *What are you permitted to do?* (Policies, roles, scopes).
2. **Middleware Ordering**:
   In `Program.cs`, authentication MUST run before authorization:
   ```csharp
   app.UseAuthentication();
   app.UseAuthorization();
   ```
3. **Claims & User Context**:
   The token contains claims like `sub` (User ID) and `email`. Endpoints extract the authenticated user identity via `ClaimsPrincipal`:
   ```csharp
   var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
   ```

---

## 2. Small Example: JWT Configuration & Token Generation

```csharp
// 1. Program.cs setup
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]!))
        };
    });
builder.Services.AddAuthorization();

// 2. Securing Minimal APIs
app.MapGroup("/api/v1/transactions")
   .RequireAuthorization()
   .MapTransactionEndpoints();
```

---

## 3. The BudgetFlow Exercise

1. Configure JWT Bearer authentication in `Program.cs` with valid TokenValidationParameters.
2. Implement an `ITokenService` that generates a signed JWT containing Subject (User ID), Email, and expiry.
3. Protect transaction endpoints with `.RequireAuthorization()` (or `[Authorize]`).
4. Ensure transaction queries automatically scope to the authenticated user's ID so User A cannot read User B's transactions.

---

## 4. Verification

Submit your code or run locally, then call `check_exercise(moduleId: "module-10")`.
