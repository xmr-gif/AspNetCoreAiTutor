# Module 10: Authentication & Authorization with JWT (JSON Web Tokens)

Welcome to **Module 10**! In a distributed financial application, security is paramount. In this module, you will master **JSON Web Tokens (JWT)**: understanding their internal cryptographic anatomy, preventing notorious security flaws, and securing BudgetFlow endpoints with claims-based authorization.

---

## 1. Concept: Why JWT over Traditional Sessions?

In monolithic architectures, user logins are typically tracked via **Server Sessions** (storing user state in server memory or Redis, sending a `SESSION_ID` cookie).

In modern microservices and RESTful APIs, traditional sessions break down:
- **Violates REST Statelessness**: Microservice instances must not share server memory.
- **Network Overhead**: If 5 microservices need to check "Is this user logged in?", each would have to query a central session store, choking the network.
- **JWT Solution**: A JWT is **self-contained, stateless, and cryptographically signed**. Every microservice can independently verify the token's validity and extract user claims using only the shared secret key, without database or network roundtrips!

---

## 2. JWT Cryptographic Anatomy: Header.Payload.Signature

A JWT consists of three Base64Url-encoded strings separated by dots:
```
eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJzdWIiOiIxMjM0NTYiLCJuYW1lIjoiQWxpY2UiLCJyb2xlIjoiQWRtaW4iLCJleHAiOjE3MDAwMDAwMDB9.k8x...
[-------------- HEADER -------------].[-------------------- PAYLOAD -------------------].[----- SIGNATURE -----]
```

### 2.1 Part 1: Header
Contains the token metadata and cryptographic algorithm:
```json
{
  "alg": "HS256",
  "typ": "JWT"
}
```

### 2.2 Part 2: Payload (Claims)
Contains the identity and permission statements (Claims):
- **RFC Standard Claims**:
  - `sub` (Subject): The unique user identifier (e.g. `Guid` or `UserId`).
  - `iss` (Issuer): The authority that issued the token (e.g. `https://auth.budgetflow.com`).
  - `aud` (Audience): The intended recipient services (e.g. `budgetflow-api`).
  - `exp` (Expiration Time): Unix timestamp after which the token is invalid.
  - `iat` (Issued At): When the token was created.
- **Custom Claims**: `email`, `role`, `spending_limit`.

> [!CAUTION]
> **Payload Security Warning**:
> A JWT is **signed**, NOT encrypted! The payload is merely Base64Url encoded—anyone can paste it into `jwt.io` and view every claim in plain text.
> **NEVER store passwords, bank account numbers, API secrets, or credit card info in a JWT payload!**

### 2.3 Part 3: Signature
The signature guarantees **integrity**. It is computed using HMAC-SHA256:
```
HMACSHA256(
    base64UrlEncode(header) + "." + base64UrlEncode(payload),
    secretKey
)
```
If an attacker alters even a single character in the payload (e.g. changing `"role": "User"` to `"role": "Admin"`), the cryptographic signature check fails immediately and ASP.NET Core rejects the request.

---

## 3. The Infamous `alg: "none"` Attack & Defense

In early, flawed JWT libraries, attackers could bypass authentication by setting `"alg": "none"` in the header, deleting the signature, and submitting a forged payload. Vulnerable servers accepted the token as valid!

In ASP.NET Core, you protect against this by strictly configuring `TokenValidationParameters`:
```csharp
options.TokenValidationParameters = new TokenValidationParameters
{
    ValidateIssuerSigningKey = true, // FORBIDS unsigned or "none" tokens
    RequireSignedTokens = true,
    ValidateIssuer = true,
    ValidateAudience = true,
    ValidateLifetime = true,
    ValidIssuer = builder.Configuration["Jwt:Issuer"],
    ValidAudience = builder.Configuration["Jwt:Audience"],
    IssuerSigningKey = new SymmetricSecurityKey(
        Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]!)),
    ClockSkew = TimeSpan.Zero // Eliminates default 5-minute clock drift allowance
};
```

---

## 4. Where to Store the Token on the Frontend?

| Storage Mechanism | Pros | Security Risks | Mitigation |
|:---|:---|:---|:---|
| **`HttpOnly` Cookie** | Automatically sent with requests; JavaScript cannot read it | Vulnerable to **CSRF** (Cross-Site Request Forgery) | Use `SameSite=Strict`, `Secure=true`, and Anti-CSRF tokens |
| **`LocalStorage`** | Simple to read and pass via `Authorization: Bearer <token>` in JS | Vulnerable to **XSS** (Cross-Site Scripting); any malicious script can steal it | Strict sanitization, Content-Security-Policy |
| **In-Memory + Refresh Token** | **Industry Best Practice**: Access token kept in JS variable memory; short-lived (15 min). Long-lived refresh token stored in `HttpOnly` cookie. | Tab refresh requires token renewal via cookie | Silent refresh endpoint rotates tokens securely |

---

## 5. Small Example: Token Generation & Verification Pipeline

```csharp
// 1. Token Generation Service
public class JwtTokenService(IConfiguration config)
{
    public string CreateToken(string userId, string email, string role)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(config["Jwt:Key"]!));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, userId),
            new Claim(JwtRegisteredClaimNames.Email, email),
            new Claim(ClaimTypes.Role, role),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        var descriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Expires = DateTime.UtcNow.AddMinutes(60),
            Issuer = config["Jwt:Issuer"],
            Audience = config["Jwt:Audience"],
            SigningCredentials = creds
        };

        var handler = new JwtSecurityTokenHandler();
        return handler.WriteToken(handler.CreateToken(descriptor));
    }
}

// 2. Program.cs Authentication Setup
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]!))
        };
    });
builder.Services.AddAuthorization();

// 3. Pipeline Order: Authentication MUST precede Authorization
app.UseAuthentication();
app.UseAuthorization();
```

---

## 6. The BudgetFlow Exercise

1. **Configure JWT Authentication**: Set up JWT Bearer authentication in `Program.cs` with strict `TokenValidationParameters` ensuring signature key validation is enabled.
2. **Implement Token Generation**: Create a service that issues signed JWTs with standard claims (`sub`, `email`, `role`, `exp`).
3. **Protect Endpoints**: Require authorization on transaction endpoints (`.RequireAuthorization()` or `[Authorize]`).
4. **Data Isolation**: In your repository or endpoint handler, extract the `sub` claim (`User.FindFirstValue(ClaimTypes.NameIdentifier)`) to ensure users can ONLY read and write their own transactions.

---

## 7. Verification

Submit your code or run locally, then call `check_exercise(moduleId: "module-10")`.
