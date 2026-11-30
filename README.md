# AspNetCoreAiTutor – Model Context Protocol (MCP) Server

[![NuGet Package](https://img.shields.io/badge/nuget-AspNetCoreAiTutor-004880?logo=nuget&logoColor=white)](https://www.nuget.org/packages/AspNetCoreAiTutor)
[![NuGet Version](https://img.shields.io/nuget/v/AspNetCoreAiTutor.svg?logo=nuget&logoColor=white&label=NuGet)](https://www.nuget.org/packages/AspNetCoreAiTutor)
[![Target: .NET 10 LTS](https://img.shields.io/badge/.NET-10.0%20LTS-512BD4?logo=dotnet)](https://dotnet.microsoft.com/)
[![MCP: Official SDK](https://img.shields.io/badge/MCP-ModelContextProtocol-24292e?logo=anthropic)](https://modelcontextprotocol.io/)
[![Version: 1.0.10](https://img.shields.io/badge/version-1.0.10-green.svg)](https://github.com/xmr-gif/AspNetCoreAiTutor/releases)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)
[![FuGet Documentation](https://img.shields.io/badge/docs-FuGet%20Explorer-004880?logo=nuget)](https://www.fuget.org/packages/AspNetCoreAiTutor)

**AspNetCoreAiTutor** is an interactive AI Tutor MCP server written in C# / .NET 10 that guides software engineers through mastering enterprise ASP.NET Core backend development.

Instead of writing code for you, the tutor mentors you through building a complete, incremental portfolio project — **BudgetFlow** (a personal finance tracker) — strictly adhering to the **active-learning cycle**:

```mermaid
flowchart LR
    A["1. Explain Concept"] --> B["2. Show Small Example"]
    B --> C["3. Give Exercise"]
    C --> D["4. Student Implements"]
    D --> E["5. Tutor Checks Code"]
    E --> F["6. Progressive Hints on Demand"]
```

---

## Technology Stack

- **Framework**: .NET 10 LTS (`net10.0`) with .NET 9 fallback support
- **MCP SDK**: Official `ModelContextProtocol` & `ModelContextProtocol.AspNetCore`
- **Hosting**: `Microsoft.Extensions.Hosting`
- **Transports**:
  - `stdio` (Standard input/output for IDEs like JetBrains Rider, Cursor, VS Code, Visual Studio, Claude Desktop)
  - `HTTP/SSE` (Server-Sent Events for containerized cloud deployments)
- **Curriculum**: Embedded Markdown and JSON resources compiled directly into the binary
- **Progress Tracking**: Local `.aspnetcore-tutor.json` state machine in the student's project root

---

## 📦 NuGet Package & Documentation Links

The package and its documentation are indexed across the .NET ecosystem:

- 🌐 **Official NuGet Package**: [nuget.org/packages/AspNetCoreAiTutor](https://www.nuget.org/packages/AspNetCoreAiTutor)
- 📖 **FuGet Package & API Explorer**: [fuget.org/packages/AspNetCoreAiTutor](https://www.fuget.org/packages/AspNetCoreAiTutor)
- 🐙 **GitHub Repository & Source**: [github.com/xmr-gif/AspNetCoreAiTutor](https://github.com/xmr-gif/AspNetCoreAiTutor)
- 🏷️ **Releases & Binary Assets**: [github.com/xmr-gif/AspNetCoreAiTutor/releases](https://github.com/xmr-gif/AspNetCoreAiTutor/releases)

---

## Core Tools Reference

The server exposes 7 core tools conforming to the Model Context Protocol specification:

| Tool | Description | Parameters |
| :--- | :--- | :--- |
| `start_tutor` | Initializes session, loads tutor persona, BudgetFlow overview, and student progress | *none* |
| `get_module` | Returns full conceptual explanation, architecture, code sample, and hands-on exercise | `moduleId` *(e.g. `"module-01"`, `"1"`, or `"layouts"`)* |
| `get_example` | Returns idiomatic C# / ASP.NET Core reference code for a requested topic | `topic` *(e.g. `"layouts"`, `"solid"`, `"adonet"`, `"jwt"`, `"webapi"`, `"deployment"`)* |
| `check_exercise` | Validates student code or workspace against expected outcomes and advances progress | `moduleId`, `code` *(optional)*, `notes` *(optional)*, `project_path` *(optional)* |
| `get_hint` | Delivers progressive hints (Level 1: Nudge, Level 2: Architecture, Level 3: Code) | `moduleId`, `level` *(1, 2, or 3)* |
| `list_modules` | Displays the complete 13-module learning path with completion badges and active module | *none* |
| `set_experience_level` | Adapts explanations and guidance depth (`Beginner`, `Intermediate`, `Advanced`) | `level` |

---

## BudgetFlow Curriculum Roadmap (13 Modules)

The curriculum guides students step-by-step from fundamental architecture to production cloud deployment:

1. **Layouts & Dashboard Architecture**  
   `_ViewStart.cshtml` layout resolution, `_Layout.cshtml`, `@RenderBody()`, `@RenderSection()`, and responsive financial summary metric cards.
2. **Forms, Model Binding, Validation & DTO Architecture**  
   Strongly typed ViewModels, Tag Helpers, Data Annotations, `ModelState.IsValid`, `IFormFile` file upload handling, and the Senior Architect DTO story (preventing over-posting attacks).
3. **State Management & Post-Redirect-Get**  
   Post-Redirect-Get (PRG) pattern to eliminate duplicate form submissions, `TempData`, `ISession`, and secure HTTP-only cookies.
4. **Middleware, Action Filters & Clean Program.cs**  
   Request pipeline mechanics, latency measurement middleware, audit trail action filters, **"Soulager Program.cs"** via `IServiceCollection` extension methods in `Extensions/`, global exception handling middleware, and HTTP response caching/compression.
5. **Data Access: ADO.NET, SQL Injection Defense & EF Core**  
   ADO.NET connected mode (`SqlConnection`, `SqlCommand`, `SqlDataReader`) vs SQL Injection defense via parameterized queries (`@Param`), Code-First EF Core relationships (1-1, 1-N, N-N with join entity payload), and Optimistic Concurrency with `[Timestamp]` byte arrays.
6. **Advanced LINQ Queries, Delegates & Aggregations**  
   C# function pointers and delegates (`Func`, `Action`, `Predicate`), Lambdas vs Expression Trees (`Expression<Func<T, bool>>`), `.AsNoTracking()`, and server-side `GroupBy` financial aggregations.
7. **Pagination, Sorting & Dynamic Partial Views**  
   Razor Partial Views (`_TransactionTablePartial.cshtml`), dynamic AJAX updates via JavaScript `fetch()`, dynamic cascading dropdowns without full page reloads, and generic `PaginatedList<T>`.
8. **SOLID Principles & Clean Architecture**  
   Uncle Bob's clean architecture rules, SRP (Tom & Jerry analogy, decomposing God controllers), OCP (privilege cards, polymorphic sports engines), LSP (Barbara Liskov definition, Penguin flying exception paradox), ISP (Zoo animals/plants walking paradox, 3-in-1 printer), and DIP (Car with Diesel/Gasoline `IMoteur` constructor injection).
9. **RESTful Web APIs, Status Codes & Minimal APIs**  
   The 6 REST architectural constraints, exact HTTP verb semantics, status codes (200 OK, 201 Created with `Location` header, 204 NoContent, 400 BadRequest, 404 NotFound, 409 Conflict), RFC 7807 `ProblemDetails`, CORS configuration, and Minimal APIs (`TypedResults`) vs `[ApiController]`.
10. **Authentication & Authorization with JWT**  
    Why distributed systems require stateless JWTs, JWT internal cryptographic anatomy (`Header.Payload.Signature` Base64Url), defending against the infamous `alg: "none"` security flaw, payload security rules, client storage tradeoffs (`HttpOnly` cookie vs `localStorage`), and `TokenValidationParameters`.
11. **Caching & Background Processing**  
    `IMemoryCache` with LRU eviction algorithms, `IDistributedCache` for multi-instance scaling, and recurring `BackgroundService` with `IServiceScopeFactory`.
12. **Microservices, API Gateway (YARP) & Event-Driven Architecture**  
    Monolith to Microservices decomposition, API Gateway with **YARP (Yet Another Reverse Proxy)**, Routes and Clusters configuration in `appsettings.json`, **Centralized Token Offloading** injecting downstream `X-User-Id` headers, real IP forwarding (`X-Forwarded-For`), and the Transactional Outbox pattern.
13. **Production Deployment, Docker & Cloud Hosting**  
    Multi-stage Docker builds (`sdk` build stage vs slim non-root `USER app` runtime image), port `8080` configuration (`ASPNETCORE_HTTP_PORTS`), cloud secrets via environment variables (`ConnectionStrings__DefaultConnection`), safe production database migration strategies (idempotent SQL scripts / migration bundles vs multi-replica startup deadlocks), health checks (`/healthz/live` & `/healthz/ready`), and GitHub Actions CI/CD automation.

---

## Installation & Setup

### ⚡ Option A: Instant 1-Line Installer (Recommended)

Run inside your ASP.NET Core project root:

**macOS / Linux:**
```bash
curl -fsSL https://raw.githubusercontent.com/xmr-gif/AspNetCoreAiTutor/main/install.sh | bash
```

**Windows (PowerShell):**
```powershell
irm https://raw.githubusercontent.com/xmr-gif/AspNetCoreAiTutor/main/install.ps1 | iex
```

*What this does:*
1. Installs or updates the global .NET tool `AspNetCoreAiTutor`.
2. Automatically detects your workspace and generates/updates `mcp.json` tailored for your IDE.

---

### 📦 Option B: .NET Global Tool + Auto-Init

```bash
# 1. Install or update the global tool
dotnet tool install -g AspNetCoreAiTutor || dotnet tool update -g AspNetCoreAiTutor

# 2. In your project directory, generate IDE configuration:
aspnetcore-ai-tutor init
```

**Flags for `init`:**
- `aspnetcore-ai-tutor init`: Creates `mcp.json` in project root (auto-discovered by Rider and Cursor).
- `aspnetcore-ai-tutor init --cursor`: Generates/updates `.cursor/mcp.json`.
- `aspnetcore-ai-tutor init --vscode`: Generates/updates `.vscode/mcp.json`.
- `aspnetcore-ai-tutor init --claude`: Generates Claude Desktop configuration.

---

### 🛠️ Option C: Local Tool-Manifest (No Global PATH Required)

If you prefer keeping tools strictly local to your repository:

```bash
dotnet new tool-manifest
dotnet tool install AspNetCoreAiTutor
dotnet tool run aspnetcore-ai-tutor init
```

---

### 💻 Option D: Building from Source (Local Development)

```bash
# 1. Clone repository
git clone https://github.com/xmr-gif/AspNetCoreAiTutor.git
cd AspNetCoreAiTutor

# 2. Build and pack release package
dotnet build -c Release
dotnet pack -c Release --no-build -o ./nupkg

# 3. Install locally
dotnet tool install -g --add-source ./nupkg AspNetCoreAiTutor
# Or update existing:
dotnet tool update -g --add-source ./nupkg AspNetCoreAiTutor
```

---

## IDE Setup Guides

### 1. JetBrains Rider
Rider supports Model Context Protocol (MCP) servers with zero manual JSON editing:

1. **Automatic Discovery**: If your project contains `mcp.json` (created by `aspnetcore-ai-tutor init`), Rider detects it automatically.
2. **Manual Configuration**:
   - Go to **Settings** (or **Preferences**) → **Tools** → **AI Assistant** → **MCP Servers** (or **Model Context Protocol**).
   - Click **Add (+) New MCP Server**.
   - Set **Command**: `aspnetcore-ai-tutor` (or full path `~/.dotnet/tools/aspnetcore-ai-tutor`).
   - Set **Arguments**: *(leave empty)*.
3. > **Smooth UX Tip**: In Rider's MCP settings, enable **"Always allow"** / **"Trust this server"** so the AI assistant executes verification and curriculum tools seamlessly without prompting you on every turn.

---

### 2. Cursor
Cursor supports MCP out of the box:

1. Open **Cursor Settings** → **Features** → **MCP** → **Add New MCP Server**:
   - **Name**: `aspnetcore-ai-tutor`
   - **Type**: `command` (stdio)
   - **Command**: `aspnetcore-ai-tutor`
2. Or ensure `.cursor/mcp.json` contains:
   ```json
   {
     "mcpServers": {
       "aspnetcore-ai-tutor": {
         "command": "aspnetcore-ai-tutor",
         "args": []
       }
     }
   }
   ```

---

### 3. Visual Studio Code & Visual Studio (2022 / 2025)
Add to `.vscode/mcp.json` in your workspace:

```json
{
  "mcpServers": {
    "aspnetcore-ai-tutor": {
      "command": "aspnetcore-ai-tutor",
      "args": []
    }
  }
}
```

---

### 4. Claude Desktop
Add to `~/Library/Application Support/Claude/claude_desktop_config.json` (macOS) or `%APPDATA%\Claude\claude_desktop_config.json` (Windows):

```json
{
  "mcpServers": {
    "aspnetcore-ai-tutor": {
      "command": "aspnetcore-ai-tutor",
      "args": []
    }
  }
}
```

---

## Starting a Tutoring Session

Once your MCP server is connected, open your AI chat assistant in your IDE and say:

> *"Start the ASP.NET Core tutor"*

The tutor will:
1. Initialize via `start_tutor`.
2. Inspect your current project directory.
3. Review your completed modules in `.aspnetcore-tutor.json`.
4. Walk you through concepts, provide architecture blueprints, give hands-on exercises, and verify your implementation!
