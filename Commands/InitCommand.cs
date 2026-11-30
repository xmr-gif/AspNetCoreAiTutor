using System.Text.Json;
using System.Text.Json.Nodes;

namespace AspNetCoreAiTutor.Commands;

public static class InitCommand
{
    public static int Execute(string[] args)
    {
        Console.WriteLine("""
        ============================================================
           AspNetCoreAiTutor - Instant MCP Server Configuration
        ============================================================
        """);

        var cwd = Directory.GetCurrentDirectory();
        Console.WriteLine($"[1/3] Detecting environment in: {cwd}");

        // Determine tool command
        // Check if dotnet-tools.json exists in this folder or .config
        var hasLocalManifest = File.Exists(Path.Combine(cwd, ".config", "dotnet-tools.json")) ||
                               File.Exists(Path.Combine(cwd, "dotnet-tools.json"));

        string command;
        string[]? commandArgs = null;

        if (hasLocalManifest)
        {
            Console.WriteLine(" -> Found local .NET tool manifest (.config/dotnet-tools.json).");
            command = "dotnet";
            commandArgs = ["tool", "run", "aspnetcore-ai-tutor"];
        }
        else
        {
            // Check global tool path
            var userHome = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            var globalToolPath = Path.Combine(userHome, ".dotnet", "tools", "aspnetcore-ai-tutor");
            if (OperatingSystem.IsWindows())
            {
                globalToolPath += ".exe";
            }

            if (File.Exists(globalToolPath))
            {
                Console.WriteLine($" -> Found global tool at: {globalToolPath}");
                command = globalToolPath;
            }
            else
            {
                Console.WriteLine(" -> Using PATH command: aspnetcore-ai-tutor");
                command = "aspnetcore-ai-tutor";
            }
        }

        var mcpConfig = new JsonObject
        {
            ["mcpServers"] = new JsonObject
            {
                ["aspnetcore-ai-tutor"] = new JsonObject
                {
                    ["command"] = command
                }
            }
        };

        if (commandArgs != null && commandArgs.Length > 0)
        {
            var arr = new JsonArray();
            foreach (var a in commandArgs) arr.Add(a);
            mcpConfig["mcpServers"]!["aspnetcore-ai-tutor"]!["args"] = arr;
        }

        var jsonOptions = new JsonSerializerOptions { WriteIndented = true };
        var jsonString = mcpConfig.ToJsonString(jsonOptions);

        Console.WriteLine("[2/3] Generating IDE configuration files...");

        // 1. Root mcp.json (Used by Rider and Cursor)
        var rootMcpPath = Path.Combine(cwd, "mcp.json");
        WriteOrUpdateMcpJson(rootMcpPath, command, commandArgs);
        Console.WriteLine($"  ✓ Created/Updated: {rootMcpPath}");

        // 2. Cursor: .cursor/mcp.json (if .cursor dir exists or created)
        var cursorDir = Path.Combine(cwd, ".cursor");
        if (Directory.Exists(cursorDir) || args.Any(a => a.Equals("--cursor", StringComparison.OrdinalIgnoreCase)))
        {
            Directory.CreateDirectory(cursorDir);
            var cursorMcp = Path.Combine(cursorDir, "mcp.json");
            WriteOrUpdateMcpJson(cursorMcp, command, commandArgs);
            Console.WriteLine($"  ✓ Created/Updated: {cursorMcp}");
        }

        // 3. VS Code: .vscode/mcp.json
        var vscodeDir = Path.Combine(cwd, ".vscode");
        if (Directory.Exists(vscodeDir) || args.Any(a => a.Equals("--vscode", StringComparison.OrdinalIgnoreCase)))
        {
            Directory.CreateDirectory(vscodeDir);
            var vscodeMcp = Path.Combine(vscodeDir, "mcp.json");
            WriteOrUpdateMcpJson(vscodeMcp, command, commandArgs);
            Console.WriteLine($"  ✓ Created/Updated: {vscodeMcp}");
        }

        // 4. Claude Desktop: if --claude specified
        if (args.Any(a => a.Equals("--claude", StringComparison.OrdinalIgnoreCase)))
        {
            ConfigureClaudeDesktop(command, commandArgs);
        }

        Console.WriteLine("""

        [3/3] Ready to go!
        ------------------------------------------------------------
        How to start in your IDE:
          • JetBrains Rider:
              Open Settings (Cmd+,) -> Tools -> Model Context Protocol (MCP)
              The server will be detected from mcp.json!
              Open AI Assistant chat and type:
              "Start the ASP.NET Core AI tutor for beginner level."

          • Cursor / VS Code:
              Open AI Chat and type:
              "Call start_tutor to begin my ASP.NET Core learning path."

        Need hints or check your progress anytime:
          Use `get_module`, `check_exercise`, or `get_hint`.
        ============================================================
        """);

        return 0;
    }

    private static void WriteOrUpdateMcpJson(string path, string command, string[]? args)
    {
        JsonObject root;
        if (File.Exists(path))
        {
            try
            {
                var existing = File.ReadAllText(path);
                root = JsonNode.Parse(existing)?.AsObject() ?? new JsonObject();
            }
            catch
            {
                root = new JsonObject();
            }
        }
        else
        {
            root = new JsonObject();
        }

        if (!root.ContainsKey("mcpServers") || root["mcpServers"] is not JsonObject)
        {
            root["mcpServers"] = new JsonObject();
        }

        var serverConfig = new JsonObject
        {
            ["command"] = command
        };

        if (args != null && args.Length > 0)
        {
            var arr = new JsonArray();
            foreach (var a in args) arr.Add(a);
            serverConfig["args"] = arr;
        }

        root["mcpServers"]!["aspnetcore-ai-tutor"] = serverConfig;

        var jsonOptions = new JsonSerializerOptions { WriteIndented = true };
        File.WriteAllText(path, root.ToJsonString(jsonOptions));
    }

    private static void ConfigureClaudeDesktop(string command, string[]? args)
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

        try
        {
            var dir = Path.GetDirectoryName(configPath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

            WriteOrUpdateMcpJson(configPath, command, args);
            Console.WriteLine($"  ✓ Configured Claude Desktop: {configPath}");
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"  ✗ Could not write Claude Desktop configuration: {ex.Message}");
        }
    }
}
