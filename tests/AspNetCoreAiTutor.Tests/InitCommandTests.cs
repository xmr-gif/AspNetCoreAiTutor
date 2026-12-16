using System.Text.Json.Nodes;
using AspNetCoreAiTutor.Commands;
using Xunit;

namespace AspNetCoreAiTutor.Tests;

public class InitCommandTests : IDisposable
{
    private readonly string _tempDir;

    public InitCommandTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"tutor-init-tests-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
    }

    public void Dispose()
    {
        try { Directory.Delete(_tempDir, recursive: true); } catch { }
    }

    [Fact]
    public void VsCodeFlagWritesServersSchemaWithTypeStdio()
    {
        var code = InitCommand.ConfigureWorkspace(_tempDir, ["--vscode"]);
        Assert.Equal(0, code);

        var vsCodePath = Path.Combine(_tempDir, ".vscode", "mcp.json");
        Assert.True(File.Exists(vsCodePath));

        var doc = JsonNode.Parse(File.ReadAllText(vsCodePath))!.AsObject();
        Assert.True(doc.ContainsKey("servers"));
        Assert.False(doc.ContainsKey("mcpServers"));

        var server = doc["servers"]!["aspnetcore-ai-tutor"]!.AsObject();
        Assert.Equal("stdio", server["type"]!.GetValue<string>());
        Assert.Equal("aspnetcore-ai-tutor", server["command"]!.GetValue<string>());
    }

    [Fact]
    public void VisualStudioFlagWritesDotMcpJsonWithServersSchema()
    {
        var code = InitCommand.ConfigureWorkspace(_tempDir, ["--vs"]);
        Assert.Equal(0, code);

        var vsPath = Path.Combine(_tempDir, ".mcp.json");
        Assert.True(File.Exists(vsPath));

        var doc = JsonNode.Parse(File.ReadAllText(vsPath))!.AsObject();
        Assert.Equal("stdio", doc["servers"]!["aspnetcore-ai-tutor"]!["type"]!.GetValue<string>());
    }

    [Fact]
    public void CursorFlagWritesPortableCommandWithoutLeakingUserHomePath()
    {
        var code = InitCommand.ConfigureWorkspace(_tempDir, ["--cursor"]);
        Assert.Equal(0, code);

        var cursorPath = Path.Combine(_tempDir, ".cursor", "mcp.json");
        Assert.True(File.Exists(cursorPath));

        var content = File.ReadAllText(cursorPath);
        Assert.Contains("\"mcpServers\"", content);
        Assert.Contains("\"aspnetcore-ai-tutor\"", content);
        Assert.DoesNotContain("/Users/", content);
        Assert.DoesNotContain("C:\\Users\\", content);
    }

    [Fact]
    public void PreservesExistingServersAndHandlesJsoncComments()
    {
        var vscodeDir = Path.Combine(_tempDir, ".vscode");
        Directory.CreateDirectory(vscodeDir);
        var path = Path.Combine(vscodeDir, "mcp.json");

        File.WriteAllText(path, """
            {
              // Existing user comment
              "servers": {
                "other-server": {
                  "type": "stdio",
                  "command": "npx",
                  "args": ["-y", "example"],
                }
              }
            }
            """);

        var code = InitCommand.ConfigureWorkspace(_tempDir, ["--vscode"]);
        Assert.Equal(0, code);

        var doc = JsonNode.Parse(File.ReadAllText(path))!.AsObject();
        Assert.NotNull(doc["servers"]!["other-server"]);
        Assert.NotNull(doc["servers"]!["aspnetcore-ai-tutor"]);
    }

    [Fact]
    public void RefusesToOverwriteCorruptJsonFile()
    {
        var path = Path.Combine(_tempDir, "mcp.json");
        var original = "{ invalid json ::: not closed";
        File.WriteAllText(path, original);

        var code = InitCommand.ConfigureWorkspace(_tempDir, ["--rider"]);

        Assert.NotEqual(0, code);
        Assert.Equal(original, File.ReadAllText(path));
    }
}
