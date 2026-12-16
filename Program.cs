using System.Reflection;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Server;
using AspNetCoreAiTutor.Commands;
using AspNetCoreAiTutor.Services;

// Check for init command (auto-configure IDE mcp.json)
if (args.Any(a => a.Equals("init", StringComparison.OrdinalIgnoreCase) || a.Equals("--init", StringComparison.OrdinalIgnoreCase)))
{
    return InitCommand.Execute(args);
}

// Check for help flag
if (args.Any(a => a.Equals("--help", StringComparison.OrdinalIgnoreCase) || a.Equals("-h", StringComparison.OrdinalIgnoreCase)))
{
    Console.WriteLine("""
    AspNetCoreAiTutor - ASP.NET Core AI Tutor MCP Server (.NET 10 LTS)

    Usage:
      aspnetcore-ai-tutor init [options]     Auto-configure IDE mcp.json in current project
      aspnetcore-ai-tutor [options]          Start MCP server (stdio by default)
      dotnet AspNetCoreAiTutor.dll [options]

    Commands:
      init                       Create or update MCP config in the current project.
        --rider                  Create/update mcp.json (JetBrains Rider).
        --cursor                 Create/update .cursor/mcp.json (Cursor).
        --vscode                 Create/update .vscode/mcp.json (VS Code "servers" schema).
        --vs                     Create/update .mcp.json (Visual Studio "servers" schema).
        --claude                 Configure Claude Desktop app config.
        --scaffold               Scaffold a starter ASP.NET Core MVC project if empty.
        --absolute-path          Write full tool path instead of portable command name.

    Options:
      --transport <stdio|http>   Transport protocol to use (default: stdio).
      --http                     Shorthand to start in HTTP/SSE mode.
      --port <port>              Port to listen on in HTTP mode (default: 5000 or $PORT).
      --api-key <key>            Optional API key for securing HTTP remote endpoints ($MCP_API_KEY).
      -h, --help                 Show this help message.

    Transports:
      stdio (default):
        Used for local IDE integration (Rider, Visual Studio, Cursor, VS Code, Claude Desktop).
        Standard Input/Output carries JSON-RPC MCP messages; diagnostics go to stderr.

      http:
        Used for remote hosting (Docker, Azure App Service, Railway, Fly.io).
        Hosts Server-Sent Events (SSE) and HTTP POST endpoints on /mcp.
    """);
    return 0;
}

// Determine transport mode
var isHttp = args.Any(a => a.Equals("--http", StringComparison.OrdinalIgnoreCase) ||
                           a.Equals("http", StringComparison.OrdinalIgnoreCase)) ||
             args.Any(a => a.StartsWith("--transport=http", StringComparison.OrdinalIgnoreCase)) ||
             args.Any(a => a.Equals("--transport", StringComparison.OrdinalIgnoreCase) &&
                           args.ElementAtOrDefault(Array.IndexOf(args, a) + 1)?.Equals("http", StringComparison.OrdinalIgnoreCase) == true) ||
             string.Equals(Environment.GetEnvironmentVariable("MCP_TRANSPORT"), "http", StringComparison.OrdinalIgnoreCase);

if (isHttp)
{
    // ==========================================
    // HTTP / SSE Transport (Remote / Docker / Cloud)
    // ==========================================
    var webBuilder = WebApplication.CreateBuilder(args);

    // Resolve port (CLI arg -> PORT env var -> default 5000)
    var port = Environment.GetEnvironmentVariable("PORT") ?? "5000";
    for (int i = 0; i < args.Length; i++)
    {
        if (args[i].Equals("--port", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
        {
            port = args[i + 1];
        }
    }

    // Resolve optional API key protection
    var apiKey = Environment.GetEnvironmentVariable("MCP_API_KEY");
    for (int i = 0; i < args.Length; i++)
    {
        if (args[i].Equals("--api-key", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
        {
            apiKey = args[i + 1];
        }
    }

    webBuilder.Services.AddHttpContextAccessor();
    webBuilder.Services.AddSingleton<ICurriculumService, CurriculumService>();
    webBuilder.Services.AddScoped<IProgressService, HttpSessionProgressService>();
    webBuilder.Services.AddSingleton<IVerifierService>(_ => new VerifierService(new DotNetBuildRunner(), allowWorkspaceScan: false));

    webBuilder.Services
        .AddMcpServer()
        .WithHttpTransport()
        .WithToolsFromAssembly();

    var app = webBuilder.Build();

    // API Key authentication middleware (if configured)
    if (!string.IsNullOrWhiteSpace(apiKey))
    {
        app.Use(async (context, next) =>
        {
            // Allow health and root metadata checks without auth
            if (context.Request.Path == "/" || context.Request.Path == "/health")
            {
                await next();
                return;
            }

            var authHeader = context.Request.Headers.Authorization.ToString();
            var xApiKey = context.Request.Headers["X-API-Key"].ToString();

            var token = authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
                ? authHeader["Bearer ".Length..].Trim()
                : (string.IsNullOrEmpty(xApiKey) ? authHeader : xApiKey);

            if (!string.Equals(token, apiKey, StringComparison.Ordinal))
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await context.Response.WriteAsJsonAsync(new { error = "Unauthorized: Invalid or missing API key." });
                return;
            }

            await next();
        });
    }

    // Root metadata endpoint
    app.MapGet("/", (ICurriculumService curriculum) => Results.Ok(new
    {
        server = "AspNetCoreAiTutor",
        description = "ASP.NET Core AI Tutor MCP Server (.NET 10 LTS)",
        version = Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? "1.0.0",
        transport = "http",
        endpoint = "/mcp",
        totalModules = curriculum.GetAllModules().Count,
        sampleProject = "BudgetFlow"
    }));

    // Health check endpoint
    app.MapGet("/health", () => Results.Ok(new
    {
        status = "Healthy",
        timestamp = DateTime.UtcNow
    }));

    // Map MCP endpoint
    app.MapMcp("/mcp");

    Console.Error.WriteLine($"[AspNetCoreAiTutor] HTTP MCP server listening on http://0.0.0.0:{port}/mcp");
    if (!string.IsNullOrWhiteSpace(apiKey))
    {
        Console.Error.WriteLine("[AspNetCoreAiTutor] API Key authentication is enabled.");
    }

    await app.RunAsync($"http://0.0.0.0:{port}");
    return 0;
}
else
{
    // ==========================================
    // Stdio Transport (Local IDE / CLI)
    // ==========================================
    var builder = Host.CreateApplicationBuilder(args);

    // Route all diagnostic console logs to stderr so stdout is reserved for JSON-RPC
    builder.Logging.ClearProviders();
    builder.Logging.AddConsole(options =>
    {
        options.LogToStandardErrorThreshold = LogLevel.Trace;
    });

    builder.Services.AddSingleton<ICurriculumService, CurriculumService>();
    builder.Services.AddSingleton<IProgressService, ProgressService>();
    builder.Services.AddSingleton<IVerifierService, VerifierService>();

    builder.Services
        .AddMcpServer()
        .WithStdioServerTransport()
        .WithToolsFromAssembly();

    var host = builder.Build();
    await host.RunAsync();
    return 0;
}
