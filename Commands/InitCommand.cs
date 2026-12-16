using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace AspNetCoreAiTutor.Commands;

public static class InitCommand
{
    private static readonly JsonDocumentOptions LenientJsonOptions = new()
    {
        AllowTrailingCommas = true,
        CommentHandling = JsonCommentHandling.Skip
    };

    private static readonly JsonSerializerOptions WriteJsonOptions = new()
    {
        WriteIndented = true
    };

    public static int Execute(string[] args)
    {
        Console.WriteLine("""
        ============================================================
           AspNetCoreAiTutor - MCP Server Setup
        ============================================================
        """);

        var cwd = Directory.GetCurrentDirectory();
        Console.WriteLine($"[1/3] Detecting environment in: {cwd}");

        var exitCode = ConfigureWorkspace(cwd, args);
        if (exitCode != 0)
        {
            return exitCode;
        }

        Console.WriteLine("""

        [3/3] Ready to go!
        ------------------------------------------------------------
        Open your IDE AI Chat and say:
          "Start the ASP.NET Core tutor"

        Optional flags for `aspnetcore-ai-tutor init`:
          --rider      Configure Rider (mcp.json)
          --cursor     Configure Cursor (.cursor/mcp.json)
          --vscode     Configure VS Code (.vscode/mcp.json)
          --vs         Configure Visual Studio (.mcp.json)
          --claude     Configure Claude Desktop app
          --scaffold   Create a starter ASP.NET Core MVC project here
        ============================================================
        """);

        return 0;
    }

    public static int ConfigureWorkspace(string cwd, string[] args)
    {
        if (args.Any(a => a.Equals("--scaffold", StringComparison.OrdinalIgnoreCase) ||
                          a.Equals("--new-project", StringComparison.OrdinalIgnoreCase)))
        {
            ScaffoldStarterProject(cwd);
        }

        var hasLocalManifest = File.Exists(Path.Combine(cwd, ".config", "dotnet-tools.json")) ||
                               File.Exists(Path.Combine(cwd, "dotnet-tools.json"));

        var useAbsolutePath = args.Any(a => a.Equals("--absolute-path", StringComparison.OrdinalIgnoreCase));

        string command;
        string[] commandArgs;

        if (hasLocalManifest)
        {
            Console.WriteLine(" -> Found local .NET tool manifest.");
            command = "dotnet";
            commandArgs = ["tool", "run", "aspnetcore-ai-tutor"];
        }
        else if (useAbsolutePath)
        {
            command = ResolveGlobalToolPath() ?? "aspnetcore-ai-tutor";
            commandArgs = [];
        }
        else
        {
            // Keep workspace config portable (no /Users/<name> leak in Git repos)
            command = "aspnetcore-ai-tutor";
            commandArgs = [];
        }

        var wantRider = args.Any(a => a.Equals("--rider", StringComparison.OrdinalIgnoreCase));
        var wantCursor = args.Any(a => a.Equals("--cursor", StringComparison.OrdinalIgnoreCase));
        var wantVsCode = args.Any(a => a.Equals("--vscode", StringComparison.OrdinalIgnoreCase));
        var wantVs = args.Any(a => a.Equals("--vs", StringComparison.OrdinalIgnoreCase));
        var wantClaude = args.Any(a => a.Equals("--claude", StringComparison.OrdinalIgnoreCase));

        var anyIdeFlag = wantRider || wantCursor || wantVsCode || wantVs || wantClaude;
        if (!anyIdeFlag)
        {
            // Default out-of-the-box setup: Rider + Cursor + VS Code
            wantRider = true;
            wantCursor = true;
            wantVsCode = true;
        }

        Console.WriteLine("[2/3] Generating IDE configuration files...");

        try
        {
            if (wantRider)
            {
                var riderPath = Path.Combine(cwd, "mcp.json");
                WriteOrUpdateMcpJson(riderPath, rootKey: "mcpServers", includeTypeStdio: false, command, commandArgs);
                Console.WriteLine($"  ✓ Rider: {riderPath}");
            }

            if (wantCursor)
            {
                var cursorDir = Path.Combine(cwd, ".cursor");
                Directory.CreateDirectory(cursorDir);
                var cursorPath = Path.Combine(cursorDir, "mcp.json");
                WriteOrUpdateMcpJson(cursorPath, rootKey: "mcpServers", includeTypeStdio: false, command, commandArgs);
                Console.WriteLine($"  ✓ Cursor: {cursorPath}");
            }

            if (wantVsCode)
            {
                var vscodeDir = Path.Combine(cwd, ".vscode");
                Directory.CreateDirectory(vscodeDir);
                var vscodePath = Path.Combine(vscodeDir, "mcp.json");
                WriteOrUpdateMcpJson(vscodePath, rootKey: "servers", includeTypeStdio: true, command, commandArgs);
                Console.WriteLine($"  ✓ VS Code: {vscodePath}");
            }

            if (wantVs)
            {
                var vsPath = Path.Combine(cwd, ".mcp.json");
                WriteOrUpdateMcpJson(vsPath, rootKey: "servers", includeTypeStdio: true, command, commandArgs);
                Console.WriteLine($"  ✓ Visual Studio: {vsPath}");
            }

            if (wantClaude)
            {
                var claudeCommand = hasLocalManifest ? command : (ResolveGlobalToolPath() ?? command);
                ConfigureClaudeDesktop(claudeCommand, commandArgs);
            }

            return 0;
        }
        catch (InvalidOperationException ex)
        {
            Console.Error.WriteLine($"  ✗ {ex.Message}");
            return 1;
        }
    }

    public static void WriteOrUpdateMcpJson(
        string path,
        string rootKey,
        bool includeTypeStdio,
        string command,
        string[] args)
    {
        JsonObject root;
        if (File.Exists(path))
        {
            var existing = File.ReadAllText(path);
            if (string.IsNullOrWhiteSpace(existing))
            {
                root = new JsonObject();
            }
            else
            {
                try
                {
                    var parsed = JsonNode.Parse(existing, documentOptions: LenientJsonOptions);
                    if (parsed is not JsonObject obj)
                    {
                        throw new InvalidOperationException(
                            $"Refusing to overwrite '{path}': root JSON value is not an object.");
                    }
                    root = obj;
                }
                catch (JsonException ex)
                {
                    throw new InvalidOperationException(
                        $"Refusing to overwrite '{path}' because it contains invalid JSON ({ex.Message}). Fix it manually so existing servers are not lost.");
                }
            }
        }
        else
        {
            root = new JsonObject();
        }

        if (!root.ContainsKey(rootKey) || root[rootKey] is not JsonObject)
        {
            root[rootKey] = new JsonObject();
        }

        var serverConfig = new JsonObject();
        if (includeTypeStdio)
        {
            serverConfig["type"] = "stdio";
        }
        serverConfig["command"] = command;

        var arr = new JsonArray();
        foreach (var a in args) arr.Add(a);
        serverConfig["args"] = arr;

        root[rootKey]!["aspnetcore-ai-tutor"] = serverConfig;

        File.WriteAllText(path, root.ToJsonString(WriteJsonOptions));
    }

    private static string? ResolveGlobalToolPath()
    {
        var userHome = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var globalToolPath = Path.Combine(userHome, ".dotnet", "tools", "aspnetcore-ai-tutor");
        if (OperatingSystem.IsWindows())
        {
            globalToolPath += ".exe";
        }

        return File.Exists(globalToolPath) ? globalToolPath : null;
    }

    private static void ScaffoldStarterProject(string cwd)
    {
        var hasCsproj = Directory.GetFiles(cwd, "*.csproj", SearchOption.TopDirectoryOnly).Length > 0;
        if (hasCsproj)
        {
            Console.WriteLine(" -> Existing .csproj detected; skipping starter scaffold.");
            return;
        }

        Console.WriteLine(" -> Scaffolding starter BudgetFlow ASP.NET Core MVC project...");
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = "dotnet",
                Arguments = "new mvc -n BudgetFlow --output .",
                WorkingDirectory = cwd,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            using var proc = Process.Start(psi);
            proc?.WaitForExit(30_000);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"  ! Could not scaffold starter project automatically: {ex.Message}");
        }
    }

    private static void ConfigureClaudeDesktop(string command, string[] args)
    {
        string configPath;
        if (OperatingSystem.IsMacOS())
        {
            var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            configPath = Path.Combine(home, "Library", "Application Support", "Claude", "claude_desktop_config.json");
        }
        else if (OperatingSystem.IsWindows())
        {
            var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            configPath = Path.Combine(appData, "Claude", "claude_desktop_config.json");
        }
        else
        {
            var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            configPath = Path.Combine(home, ".config", "Claude", "claude_desktop_config.json");
        }

        var dir = Path.GetDirectoryName(configPath);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

        WriteOrUpdateMcpJson(configPath, rootKey: "mcpServers", includeTypeStdio: false, command, args);
        Console.WriteLine($"  ✓ Claude Desktop: {configPath}");
    }
}
