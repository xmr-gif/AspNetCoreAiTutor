# <img src="assets/dotnet-logo.svg" alt=".NET" width="40" height="40" align="absmiddle" /> AspNetCoreAiTutor

[![NuGet Package](https://img.shields.io/badge/nuget-AspNetCoreAiTutor-004880?logo=nuget&logoColor=white)](https://www.nuget.org/packages/AspNetCoreAiTutor)
[![NuGet Version](https://img.shields.io/nuget/v/AspNetCoreAiTutor.svg?logo=nuget&logoColor=white&label=NuGet)](https://www.nuget.org/packages/AspNetCoreAiTutor)
[![Target: .NET 10 LTS](https://img.shields.io/badge/.NET-10.0%20LTS-512BD4?logo=dotnet)](https://dotnet.microsoft.com/)
[![MCP: Official SDK](https://img.shields.io/badge/MCP-ModelContextProtocol-24292e?logo=anthropic)](https://modelcontextprotocol.io/)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)

**AspNetCoreAiTutor** is an interactive Model Context Protocol (MCP) server written in C# / .NET 10 that guides software engineers through mastering ASP.NET Core backend development by building **BudgetFlow** (a personal finance tracker).

![AspNetCoreAiTutor Architecture and Learning Cycle](assets/tutor-workflow.svg)

---

## <img src="assets/icons/quickstart.svg" alt="" width="20" height="20" align="absmiddle" /> Quickstart (Under 2 Minutes)

**Prerequisite:** [.NET 10 SDK](https://dot.net) (also compatible with .NET 9 SDK).

### 1. Install the global tool
```bash
dotnet tool install -g AspNetCoreAiTutor
```

### 2. Initialize inside your learning folder
Starting from scratch? Scaffold a clean starter ASP.NET Core project and generate your IDE MCP config in one step:
```bash
mkdir BudgetFlow && cd BudgetFlow
aspnetcore-ai-tutor init --scaffold
```
*(Or inside an existing project, target your specific IDE: `--rider`, `--cursor`, `--vscode`, `--vs`, or `--claude`.)*

### 3. Start tutoring in your IDE chat
Open AI Chat in Rider, Visual Studio, Cursor, VS Code, or Claude Desktop and say:
> *"Start the ASP.NET Core tutor"*

---

## <img src="assets/icons/tools.svg" alt="" width="20" height="20" align="absmiddle" /> Core Tools Reference

| Tool | Description | Parameters |
| :--- | :--- | :--- |
| `start_tutor` | Initializes session, loads tutor persona, BudgetFlow overview, and student progress | *none* |
| `get_module` | Returns explanation, example, and exercise for a module | `moduleId` *(e.g. `"module-01"`, `"1"`, or `"layouts"`)* |
| `get_example` | Returns idiomatic C# / ASP.NET Core reference code for a topic | `topic` *(e.g. `"layouts"`, `"efcore"`, `"jwt"`, `"webapi"`)* |
| `check_exercise` | Runs `dotnet build` on your project, strips comments, verifies structural patterns, and updates `.aspnetcore-tutor.json` | `moduleId`, `code` *(optional)*, `notes` *(optional)*, `project_path` *(optional)* |
| `get_hint` | Delivers progressive hints (`1` = Nudge, `2` = Architecture, `3` = Code) | `moduleId`, `level` |
| `list_modules` | Displays the 13-module learning path and completion status | *none* |
| `set_experience_level` | Adapts guidance depth (`Beginner`, `Intermediate`, `Advanced`) | `level` |

---

## <img src="assets/icons/ide.svg" alt="" width="20" height="20" align="absmiddle" /> IDE Configuration Reference

### JetBrains Rider (`mcp.json`)
`aspnetcore-ai-tutor init --rider` creates `mcp.json`:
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
Enable **Trust this server** in **Settings → Tools → AI Assistant → MCP Servers** for smooth verification runs.

### Cursor (`.cursor/mcp.json`)
`aspnetcore-ai-tutor init --cursor` creates `.cursor/mcp.json`:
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

### VS Code (`.vscode/mcp.json`) & Visual Studio (`.mcp.json`)
VS Code and Visual Studio use the **`"servers"`** schema with `"type": "stdio"`. Run `aspnetcore-ai-tutor init --vscode` or `aspnetcore-ai-tutor init --vs`:
```json
{
  "servers": {
    "aspnetcore-ai-tutor": {
      "type": "stdio",
      "command": "aspnetcore-ai-tutor",
      "args": []
    }
  }
}
```

### Claude Desktop
Run `aspnetcore-ai-tutor init --claude` to configure `~/Library/Application Support/Claude/claude_desktop_config.json` (macOS) or `%APPDATA%\Claude\claude_desktop_config.json` (Windows).

---

## <img src="assets/icons/docker.svg" alt="" width="20" height="20" align="absmiddle" /> Docker & Remote HTTP/SSE Hosting

Run the server remotely over HTTP/SSE (`--transport http` or `--http`):
```bash
docker build -t aspnetcore-ai-tutor .
docker run -p 5000:5000 -e MCP_API_KEY="your-secret-key" aspnetcore-ai-tutor
```
- **Endpoint**: `http://localhost:5000/mcp` (health check at `/health`).
- **Session Isolation**: Pass `X-Student-Id` (or `Mcp-Session-Id`) header so each student's progress is stored in an isolated session file. Note that remote HTTP mode verifies snippets passed via `code` and does not scan server disk paths.

---

## Alternative Install Options

<details>
<summary>1-Line Install Scripts, Local Tool Manifest, and Building from Source</summary>

### 1-Line Installer Scripts
**macOS / Linux:**
```bash
curl -fsSL https://raw.githubusercontent.com/xmr-gif/AspNetCoreAiTutor/main/install.sh | bash
```
**Windows (PowerShell):**
```powershell
irm https://raw.githubusercontent.com/xmr-gif/AspNetCoreAiTutor/main/install.ps1 | iex
```

### Local Tool Manifest (No Global PATH Required)
```bash
dotnet new tool-manifest
dotnet tool install AspNetCoreAiTutor
dotnet tool run aspnetcore-ai-tutor init
```

### Build & Pack from Source
```bash
git clone https://github.com/xmr-gif/AspNetCoreAiTutor.git
cd AspNetCoreAiTutor
dotnet build -c Release
dotnet pack -c Release --no-build -o ./nupkg
dotnet tool install -g --add-source ./nupkg AspNetCoreAiTutor
```

</details>

---

## <img src="assets/icons/roadmap.svg" alt="" width="20" height="20" align="absmiddle" /> Curriculum Roadmap (13 Modules)

1. **Layouts & Dashboard Architecture** — `_ViewStart`, `_Layout`, `@RenderBody`, `@RenderSection`, summary cards.
2. **Forms, Model Binding, Validation & DTO Architecture** — ViewModels, Tag Helpers, Data Annotations, `IFormFile`, over-posting protection.
3. **State Management & Post-Redirect-Get** — PRG pattern, `TempData`, `ISession`, HTTP-only cookies.
4. **Middleware, Action Filters & Clean Program.cs** — Pipeline middleware, audit filters, `IServiceCollection` extensions.
5. **Data Access: ADO.NET, SQL Injection Defense & EF Core** — Parameterized `SqlCommand`, Fluent API, relationships, optimistic concurrency.
6. **Advanced LINQ Queries, Delegates & Aggregations** — `Func`/`Action`, Expression Trees, `AsNoTracking()`, `GroupBy`.
7. **Pagination, Sorting & Dynamic Partial Views** — Razor Partial Views, AJAX `fetch()`, `PaginatedList<T>`.
8. **SOLID Principles & Clean Architecture** — SRP, OCP, LSP, ISP, DIP, Repository & Service layers.
9. **RESTful Web APIs, Status Codes & Minimal APIs** — `TypedResults`, RFC 7807 `ProblemDetails`, CORS, route groups.
10. **Authentication & Authorization with JWT** — HMAC-SHA256 tokens, `alg: "none"` defense, `TokenValidationParameters`.
11. **Caching & Background Processing** — `IMemoryCache`, `IDistributedCache`, `BackgroundService` + `IServiceScopeFactory`.
12. **Microservices, API Gateway (YARP) & Event-Driven Architecture** — YARP reverse proxy, token offloading, Transactional Outbox.
13. **Production Deployment, Docker & Cloud Hosting** — Multi-stage Dockerfiles, health checks, migration bundles, CI/CD.

---

## <img src="assets/icons/tests.svg" alt="" width="20" height="20" align="absmiddle" /> Running Tests

Run the automated xUnit test suite (`CurriculumService`, `ProgressService`, `VerifierService` + `DotNetBuildRunner`, and `InitCommand`):

```bash
dotnet test tests/AspNetCoreAiTutor.Tests/AspNetCoreAiTutor.Tests.csproj
```
