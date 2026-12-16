using System.Diagnostics;
using AspNetCoreAiTutor.Models;

namespace AspNetCoreAiTutor.Services;

public interface IProjectBuildRunner
{
    BuildCheckResult RunBuild(string projectDirectory);
}

public class DotNetBuildRunner : IProjectBuildRunner
{
    private const int TimeoutMs = 30_000;

    public BuildCheckResult RunBuild(string projectDirectory)
    {
        if (string.IsNullOrWhiteSpace(projectDirectory) || !Directory.Exists(projectDirectory))
        {
            return new BuildCheckResult
            {
                Executed = false,
                Succeeded = true,
                Summary = "No project directory found (snippet-only check)."
            };
        }

        var hasProjectFile =
            Directory.GetFiles(projectDirectory, "*.sln", SearchOption.TopDirectoryOnly).Length > 0 ||
            Directory.GetFiles(projectDirectory, "*.csproj", SearchOption.TopDirectoryOnly).Length > 0;

        if (!hasProjectFile)
        {
            return new BuildCheckResult
            {
                Executed = false,
                Succeeded = true,
                Summary = "No .csproj or .sln found (snippet-only check)."
            };
        }

        var attempt = ExecuteDotNetBuild(projectDirectory, noRestore: true);
        if (!attempt.Succeeded && attempt.RawOutput.Contains("NETSDK1004", StringComparison.OrdinalIgnoreCase))
        {
            attempt = ExecuteDotNetBuild(projectDirectory, noRestore: false);
        }

        var diagnostics = attempt.RawOutput
            .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries)
            .Select(l => l.Trim())
            .Where(l => l.Contains(": error ", StringComparison.OrdinalIgnoreCase) ||
                        l.StartsWith("error ", StringComparison.OrdinalIgnoreCase))
            .Distinct()
            .Take(10)
            .ToList();

        if (!attempt.Succeeded && diagnostics.Count == 0 && !string.IsNullOrWhiteSpace(attempt.RawOutput))
        {
            diagnostics = attempt.RawOutput
                .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries)
                .Select(l => l.Trim())
                .TakeLast(5)
                .ToList();
        }

        return new BuildCheckResult
        {
            Executed = true,
            Succeeded = attempt.Succeeded,
            Diagnostics = diagnostics,
            Summary = attempt.Succeeded
                ? "dotnet build succeeded with 0 errors."
                : $"dotnet build failed ({diagnostics.Count} error diagnostic(s))."
        };
    }

    private static (bool Succeeded, string RawOutput) ExecuteDotNetBuild(string workingDir, bool noRestore)
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = "dotnet",
                Arguments = noRestore
                    ? "build --no-restore --disable-build-servers -p:UseSharedCompilation=false --nologo -v minimal"
                    : "build --disable-build-servers -p:UseSharedCompilation=false --nologo -v minimal",
                WorkingDirectory = workingDir,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var process = Process.Start(psi);
            if (process == null)
            {
                return (false, "error: Failed to start 'dotnet build'.");
            }

            var stdoutTask = process.StandardOutput.ReadToEndAsync();
            var stderrTask = process.StandardError.ReadToEndAsync();

            if (!process.WaitForExit(TimeoutMs))
            {
                try { process.Kill(entireProcessTree: true); } catch { }
                return (false, "error: dotnet build timed out after 30 seconds.");
            }

            Task.WaitAll(stdoutTask, stderrTask);
            var combined = $"{stdoutTask.Result}\n{stderrTask.Result}";
            return (process.ExitCode == 0, combined);
        }
        catch (Exception ex)
        {
            return (false, $"error: Unable to execute dotnet build ({ex.Message}).");
        }
    }
}
