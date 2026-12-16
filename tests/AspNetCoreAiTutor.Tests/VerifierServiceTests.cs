using AspNetCoreAiTutor.Models;
using AspNetCoreAiTutor.Services;
using Xunit;

namespace AspNetCoreAiTutor.Tests;

public class VerifierServiceTests : IDisposable
{
    private readonly string _tempDir;
    private readonly CurriculumService _curriculum = new();

    public VerifierServiceTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"tutor-verifier-tests-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
    }

    public void Dispose()
    {
        try { Directory.Delete(_tempDir, recursive: true); } catch { }
    }

    private sealed class StubBuildRunner(BuildCheckResult result) : IProjectBuildRunner
    {
        public BuildCheckResult RunBuild(string projectDirectory) => result;
    }

    [Fact]
    public void RejectsCommentOnlyKeywordCheating()
    {
        var mod5 = _curriculum.GetModuleById("module-05")!;
        var verifier = new VerifierService(new StubBuildRunner(new BuildCheckResult { Executed = false, Succeeded = true }));

        var fakeComments = """
            // BudgetFlowDbContext DbSet<Transaction> DbSet<Category>
            /* HasPrecision(18, 2) SqlConnection SqlCommand Parameters.AddWithValue HasData */
            """;

        var result = verifier.VerifyExercise(mod5, studentCode: fakeComments);

        Assert.False(result.Passed);
    }

    [Fact]
    public void FailsWhenBuildRunnerReportsCompilerErrors()
    {
        var mod1 = _curriculum.GetModuleById("module-01")!;
        File.WriteAllText(Path.Combine(_tempDir, "Test.csproj"), "<Project Sdk=\"Microsoft.NET.Sdk\"></Project>");
        File.WriteAllText(Path.Combine(_tempDir, "_Layout.cshtml"), "@RenderBody() @RenderSection(\"Scripts\", false)");

        var failingBuild = new BuildCheckResult
        {
            Executed = true,
            Succeeded = false,
            Diagnostics = ["Program.cs(5,1): error CS0246: The type or namespace name 'Missing' could not be found"],
            Summary = "dotnet build failed (1 error diagnostic(s))."
        };

        var verifier = new VerifierService(new StubBuildRunner(failingBuild), allowWorkspaceScan: true);
        var result = verifier.VerifyExercise(mod1, projectPath: _tempDir);

        Assert.False(result.Passed);
        Assert.Contains("CS0246", result.Feedback);
    }

    [Fact]
    public void PassesValidEfCoreCodeAndIncludesModule02StoryFromCurriculum()
    {
        var mod2 = _curriculum.GetModuleById("module-02")!;
        var verifier = new VerifierService(new StubBuildRunner(new BuildCheckResult { Executed = true, Succeeded = true, Summary = "dotnet build succeeded with 0 errors." }));

        var validCode = """
            using System.ComponentModel.DataAnnotations;
            public class TransactionCreateViewModel
            {
                [Required]
                [Range(0.01, 1000000)]
                public decimal Amount { get; set; }
            }
            // <form asp-action="Create"><input asp-for="Amount" /><span asp-validation-for="Amount"></span></form>
            """;
        // Include real Razor form outside comments
        validCode = validCode.Replace("// ", "") + "\nif (!ModelState.IsValid) { return View(model); }";

        var result = verifier.VerifyExercise(mod2, studentCode: validCode);

        Assert.True(result.Passed);
        Assert.Contains("Over-Posting", result.Feedback);
    }

    [Fact]
    public void RemoteHttpModeBlocksWorkspaceScanWhenCodeIsOmitted()
    {
        var mod1 = _curriculum.GetModuleById("module-01")!;
        var verifier = new VerifierService(allowWorkspaceScan: false);

        var result = verifier.VerifyExercise(mod1, studentCode: null, projectPath: _tempDir);

        Assert.False(result.Passed);
        Assert.Contains("Remote HTTP mode cannot scan your local disk", result.Feedback);
    }

    [Fact]
    public void RealDotNetBuildRunnerCatchesCompileErrorAndAcceptsValidBuild()
    {
        var tfm = Environment.Version.Major >= 10 ? "net10.0" : "net9.0";
        File.WriteAllText(Path.Combine(_tempDir, "Sample.csproj"),
            $"<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>{tfm}</TargetFramework></PropertyGroup></Project>");
        File.WriteAllText(Path.Combine(_tempDir, "Program.cs"), "BrokenSyntaxHere xyz = 123;");

        // Pre-generate project.assets.json offline (no PackageReferences needed)
        var restorePsi = new System.Diagnostics.ProcessStartInfo
        {
            FileName = "dotnet",
            Arguments = $"restore --source \"{_tempDir}\" --disable-build-servers",
            WorkingDirectory = _tempDir,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        using (var restoreProc = System.Diagnostics.Process.Start(restorePsi))
        {
            restoreProc?.WaitForExit(15_000);
        }

        var runner = new DotNetBuildRunner();
        var broken = runner.RunBuild(_tempDir);

        Assert.True(broken.Executed);
        Assert.False(broken.Succeeded);
        Assert.NotEmpty(broken.Diagnostics);

        File.WriteAllText(Path.Combine(_tempDir, "Program.cs"), "System.Console.WriteLine(\"ok\");");
        var fixedBuild = runner.RunBuild(_tempDir);

        Assert.True(fixedBuild.Executed);
        Assert.True(fixedBuild.Succeeded);
    }
}
