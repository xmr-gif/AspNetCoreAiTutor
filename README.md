# AspNetCoreAiTutor – Model Context Protocol (MCP) Server

[![Target: .NET 10 LTS](https://img.shields.io/badge/.NET-10.0%20LTS-512BD4?logo=dotnet)](https://dotnet.microsoft.com/)
[![MCP: Official SDK](https://img.shields.io/badge/MCP-ModelContextProtocol-24292e?logo=anthropic)](https://modelcontextprotocol.io/)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)

**AspNetCoreAiTutor** is an interactive AI Tutor MCP server written in C# / .NET 10 that guides software engineers through mastering enterprise ASP.NET Core backend development.

Instead of writing code for you, the tutor mentors you through building a complete, incremental portfolio project — **BudgetFlow** (a personal finance tracker) — adhering to the **critical-thinking cycle**:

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

- **Framework**: .NET 10 LTS (`net10.0`)
- **MCP SDK**: Official `ModelContextProtocol` & `ModelContextProtocol.AspNetCore`
- **Hosting**: `Microsoft.Extensions.Hosting`
- **Transports**:
  - `stdio` (primary mode for IDEs like Rider, Visual Studio, Cursor, Claude Desktop)
  - `HTTP/SSE` (for remote hosting in Docker, Azure, Railway, Fly.io)
- **Curriculum**: Embedded Markdown and JSON resources
- **Progress Tracking**: Local `.aspnetcore-tutor.json` in the student's project root

---

## Core Tools Reference

The server exposes 7 core tools conforming to the MCP specification:

| Tool | Description | Parameters |
| :--- | :--- | :--- |
| `start_tutor` | Initializes session, loads tutor persona, BudgetFlow overview, and student progress | *none* |
| `get_module` | Returns full conceptual explanation, architecture, code sample, and hands-on exercise | `moduleId` *(e.g. `"module-01"`, `"1"`, or `"layouts"`)* |
| `get_example` | Returns idiomatic C# / ASP.NET Core reference code for a requested topic | `topic` *(e.g. `"layouts"`, `"efcore"`, `"jwt"`, `"webapi"`)* |
| `check_exercise` | Validates student code or workspace against expected outcomes and advances progress | `moduleId`, `code` *(optional)*, `notes` *(optional)*, `project_path` *(optional)* |
| `get_hint` | Delivers progressive hints (Level 1: Nudge, Level 2: Architecture, Level 3: Code) | `moduleId`, `level` *(1, 2, or 3)* |
| `list_modules` | Displays the complete 12-module learning path with completion badges and active module | *none* |
| `set_experience_level` | Adapts explanations and guidance depth (`Beginner`, `Intermediate`, `Advanced`) | `level` |

---

## BudgetFlow Curriculum Roadmap

The curriculum guides students through 12 incremental modules from UI layouts to microservices:

1. **Layouts & Dashboard Architecture** – Razor layout hierarchy, `_ViewStart`, `_Layout`, sections, responsive financial summary dashboard.
2. **Forms, Model Binding & Validation** – Strongly typed ViewModels, Tag Helpers, Data Annotations, and `ModelState.IsValid`.
3. **State Management & Post-Redirect-Get** – PRG pattern to prevent duplicate transactions, `TempData`, and secure cookie preferences.
4. **Middleware & Action Filters** – Request pipeline mechanics, latency measurement middleware, audit trail action filters.
5. **Data Access with EF Core & Migrations** – Code-First `DbContext`, Fluent API mappings, decimal precision, SQLite/PostgreSQL migrations.
6. **Advanced LINQ Queries & Aggregations** – Server-side `GroupBy`, `Sum`, `AsNoTracking()`, category spending breakdown and savings rate.
7. **Pagination, Sorting & Filtering** – Reusable generic `PaginatedList<T>`, SQL `Skip`/`Take`, safe dynamic sorting.
8. **SOLID Principles & Clean Architecture** – Decoupling layers with Repository and Service patterns, avoiding captive DI dependencies.
9. **RESTful Web APIs & Minimal APIs** – High-performance Minimal APIs, route groups (`/api/v1/transactions`), `TypedResults`, DTO projections.
10. **Authentication & Authorization with JWT** – Identity integration, HMAC-SHA256 token issuance, claims-based authorization, multi-tenant user scoping.
11. **Caching & Background Processing** – `IMemoryCache` with proactive eviction, recurring `BackgroundService` with `PeriodicTimer` and scoped factories.
12. **Microservices & Event-Driven Architecture** – Domain events vs Integration events, Transactional Outbox pattern, resilient HTTP clients.

---

## Installation & Quick Start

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

This installs the tool and automatically generates `mcp.json` tailored for your IDE.

---

### 📦 Option B: .NET Global Tool + Auto-Init

```bash
# 1. Install global tool
dotnet tool install -g AspNetCoreAiTutor

# 2. In your project directory, run init to generate mcp.json
aspnetcore-ai-tutor init
```

Flags for `init`:
- `aspnetcore-ai-tutor init --cursor`: Also configures `.cursor/mcp.json`.
- `aspnetcore-ai-tutor init --vscode`: Also configures `.vscode/mcp.json`.
- `aspnetcore-ai-tutor init --claude`: Also configures Claude Desktop app.

---

### 🛠️ Option C: Local Tool-Manifest (No PATH Setup Required)

If you prefer not altering your global PATH:

```bash
dotnet new tool-manifest
dotnet tool install AspNetCoreAiTutor
dotnet tool run aspnetcore-ai-tutor init
```

---

### 🐳 Option D: Docker Container (Remote / Cloud Hosting)

Run the containerized HTTP/SSE server:

```bash
docker build -t aspnetcore-ai-tutor .
docker run -p 5000:5000 -e MCP_API_KEY="your-secret-key" aspnetcore-ai-tutor
```

Test the health endpoint:
```bash
curl http://localhost:5000/health
```

---

## IDE Setup Guides

### 1. JetBrains Rider
Rider supports MCP servers under AI Assistant / Tools settings:

1. Navigate to **Settings** (or **Preferences**) → **Tools** → **AI Assistant** → **MCP Servers** (or **Model Context Protocol**).
2. Click **Add (+) New MCP Server**.
3. Configure the command:
   ```json
   {
     "aspnetcore-ai-tutor": {
       "command": "aspnetcore-ai-tutor",
       "args": []
     }
   }
   ```
   *(Or if running the DLL directly)*:
   ```json
   {
     "aspnetcore-ai-tutor": {
       "command": "dotnet",
       "args": ["/path/to/AspNetCoreAiTutor/bin/Release/net10.0/AspNetCoreAiTutor.dll"]
     }
   }
   ```

### 2. Visual Studio (2022 / 2025)
Configure in `mcp.json` (or via GitHub Copilot Chat MCP extension settings):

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

### 3. Cursor & VS Code
In Cursor: **Cursor Settings** → **Features** → **MCP** → **Add New MCP Server**:
- **Name**: `aspnetcore-ai-tutor`
- **Type**: `command` (stdio)
- **Command**: `aspnetcore-ai-tutor`

In `~/.cursor/mcp.json` or `.vscode/mcp.json`:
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

## Publishing as a .NET Global Tool

To package and publish to NuGet:

```bash
# 1. Pack the project
dotnet pack -c Release -o ./nupkg

# 2. Push to NuGet
dotnet nuget push ./nupkg/AspNetCoreAiTutor.1.0.0.nupkg --api-key YOUR_NUGET_API_KEY --source https://api.nuget.org/v3/index.json
```

---

## Progress Tracking (`.aspnetcore-tutor.json`)

When a student works in their project directory, the tutor maintains progress in `.aspnetcore-tutor.json`:

```json
{
  "ExperienceLevel": 0,
  "CurrentModuleId": "module-01",
  "StartedAt": "2026-11-29T19:45:00Z",
  "LastActiveAt": "2026-11-29T19:55:00Z",
  "Modules": {
    "module-01": {
      "ModuleId": "module-01",
      "Status": 2,
      "HintsUsed": 0,
      "StartedAt": "2026-11-29T19:46:00Z",
      "CompletedAt": "2026-11-29T19:54:00Z",
      "Notes": "Built master shell and responsive dashboard cards."
    }
  }
}
```

---

## Getting Started as a Student

In your favorite IDE with the MCP server configured, start by telling your AI assistant:

> *"Start the ASP.NET Core tutor"*

The tutor will initialize `start_tutor`, introduce BudgetFlow, assess your experience level, and guide you through Module 1!
