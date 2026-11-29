using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Server;
using AspNetCoreAiTutor.Services;

var isHttp = args.Any(a => a.Equals("--http", StringComparison.OrdinalIgnoreCase) ||
                           a.Equals("http", StringComparison.OrdinalIgnoreCase)) ||
             args.Any(a => a.StartsWith("--transport=http", StringComparison.OrdinalIgnoreCase)) ||
             args.Any(a => a.Equals("--transport", StringComparison.OrdinalIgnoreCase));

if (isHttp)
{
    // Remote / Web HTTP Server with SSE transport
    var webBuilder = WebApplication.CreateBuilder(args);

    var port = "5000";
    for (int i = 0; i < args.Length; i++)
    {
        if (args[i].Equals("--port", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
        {
            port = args[i + 1];
        }
    }

    webBuilder.Services.AddSingleton<ICurriculumService, CurriculumService>();
    webBuilder.Services.AddSingleton<IProgressService, ProgressService>();
    webBuilder.Services.AddSingleton<IVerifierService, VerifierService>();

    webBuilder.Services
        .AddMcpServer()
        .WithHttpTransport()
        .WithToolsFromAssembly();

    var app = webBuilder.Build();

    app.MapGet("/", () => Results.Ok(new
    {
        name = "AspNetCoreAiTutor",
        status = "running",
        transport = "http",
        endpoint = "/mcp"
    }));

    app.MapMcp("/mcp");

    Console.Error.WriteLine($"AspNetCoreAiTutor HTTP MCP server running on http://localhost:{port}/mcp");
    await app.RunAsync($"http://0.0.0.0:{port}");
}
else
{
    // Local stdio transport (Primary mode for Rider, Visual Studio, Cursor, Claude Desktop)
    var builder = Host.CreateApplicationBuilder(args);

    // Route all diagnostic console logs to stderr so stdout is purely JSON-RPC messages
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
}
