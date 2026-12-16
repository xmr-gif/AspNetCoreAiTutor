using System.Text;
using System.Text.RegularExpressions;
using AspNetCoreAiTutor.Models;

namespace AspNetCoreAiTutor.Services;

public interface IVerifierService
{
    VerificationResult VerifyExercise(
        LearningModule module,
        string? studentCode = null,
        string? studentNotes = null,
        string? projectPath = null);
}

public class VerifierService : IVerifierService
{
    private readonly IProjectBuildRunner _buildRunner;
    private readonly bool _allowWorkspaceScan;

    private static readonly char[] CodePunctuation = ['(', ')', '{', '}', '[', ']', '<', '>', '@', '=', ';', ':'];

    public VerifierService(IProjectBuildRunner? buildRunner = null, bool allowWorkspaceScan = true)
    {
        _buildRunner = buildRunner ?? new DotNetBuildRunner();
        _allowWorkspaceScan = allowWorkspaceScan;
    }

    public VerificationResult VerifyExercise(
        LearningModule module,
        string? studentCode = null,
        string? studentNotes = null,
        string? projectPath = null)
    {
        var result = new VerificationResult();
        var rawCode = studentCode ?? string.Empty;
        string? scannedProjectDir = null;

        if (string.IsNullOrWhiteSpace(rawCode))
        {
            if (!_allowWorkspaceScan)
            {
                result.Passed = false;
                result.Summary = $"No code was provided for {module.Title}.";
                result.Feedback = "Remote HTTP mode cannot scan your local disk. Pass your implementation via the `code` parameter.";
                result.MissingChecks.AddRange(module.ExpectedOutcomes);
                result.NextStepRecommendation = "Submit your C#/Razor code using the `code` parameter in `check_exercise`.";
                return result;
            }

            (rawCode, scannedProjectDir) = ScanProjectFiles(projectPath);
        }

        // Only include notes if they actually look like C#/Razor code
        if (!string.IsNullOrWhiteSpace(studentNotes) &&
            (studentNotes.Contains('{') || studentNotes.Contains("class ") || studentNotes.Contains('@')))
        {
            rawCode += "\n" + studentNotes;
        }

        if (string.IsNullOrWhiteSpace(rawCode))
        {
            result.Passed = false;
            result.Summary = $"No code was submitted and no local project files were found for {module.Title}.";
            result.Feedback = "Please submit your implementation code via the `code` parameter, pass `project_path`, or run this tool inside your BudgetFlow project directory.";
            result.MissingChecks.AddRange(module.ExpectedOutcomes);
            result.NextStepRecommendation = "Implement the exercise outlined in the module and submit your code or files for review.";
            return result;
        }

        // Strip comments so students cannot bypass verification via comments
        var strippedCode = StripComments(rawCode);

        // Run real `dotnet build` gate when verifying a workspace project on disk
        if (_allowWorkspaceScan && !string.IsNullOrWhiteSpace(scannedProjectDir))
        {
            var buildResult = _buildRunner.RunBuild(scannedProjectDir);
            result.BuildResult = buildResult;

            if (buildResult.Executed && !buildResult.Succeeded)
            {
                result.Passed = false;
                result.Summary = $"Build failed for {module.Title}: `dotnet build` reported compiler errors.";
                result.MissingChecks.AddRange(module.ExpectedOutcomes);
                result.Feedback = GenerateBuildFailureFeedback(module, buildResult);
                result.NextStepRecommendation = "Fix the compiler errors listed above so your project builds cleanly, then re-run `check_exercise`.";
                return result;
            }
        }

        if (string.IsNullOrWhiteSpace(strippedCode) || !HasCodeStructure(strippedCode))
        {
            result.Passed = false;
            result.Summary = $"Submitted input for {module.Title} does not contain executable code (comments or plain text only).";
            result.MissingChecks.AddRange(module.ExpectedOutcomes);
            result.Feedback = GenerateConstructiveFeedback(module, result.MissingChecks);
            result.NextStepRecommendation = "Implement real C#, Razor, or Dockerfile code and call `check_exercise` again.";
            return result;
        }

        var passedChecks = new List<string>();
        var missingChecks = new List<string>();

        foreach (var outcome in module.ExpectedOutcomes)
        {
            if (MatchesOutcome(outcome, strippedCode))
            {
                passedChecks.Add(outcome);
            }
            else
            {
                missingChecks.Add(outcome);
            }
        }

        result.PassedChecks = passedChecks;
        result.MissingChecks = missingChecks;

        var passRatio = module.ExpectedOutcomes.Count > 0
            ? (double)passedChecks.Count / module.ExpectedOutcomes.Count
            : 1.0;

        result.Passed = passRatio >= 0.75;

        if (result.Passed)
        {
            result.Summary = $"Congratulations! You have successfully completed {module.Title} ({passedChecks.Count}/{module.ExpectedOutcomes.Count} criteria met).";
            result.Feedback = GeneratePositiveFeedback(module, passedChecks, missingChecks, result.BuildResult);
            result.NextStepRecommendation = "Great work! Proceed to the next module using `get_module` or check your overall journey with `list_modules`.";
        }
        else
        {
            result.Summary = $"Almost there! {passedChecks.Count} of {module.ExpectedOutcomes.Count} checks passed for {module.Title}.";
            result.Feedback = GenerateConstructiveFeedback(module, missingChecks);
            result.NextStepRecommendation = "Refine the missing parts indicated in the feedback, or use `get_hint` with level 1 or 2 if you would like a nudge.";
        }

        return result;
    }

    public static string StripComments(string code)
    {
        if (string.IsNullOrEmpty(code)) return string.Empty;

        // Razor comments @* ... *@
        var cleaned = Regex.Replace(code, @"@\*[\s\S]*?\*@", " ");
        // HTML comments <!-- ... -->
        cleaned = Regex.Replace(cleaned, @"<!--[\s\S]*?-->", " ");
        // C# block comments /* ... */
        cleaned = Regex.Replace(cleaned, @"/\*[\s\S]*?\*/", " ");
        // C# single-line comments // ... (excluding URL schemes like http:// or https://)
        cleaned = Regex.Replace(cleaned, @"(?<!:)//[^\r\n]*", " ");
        return cleaned;
    }

    private static bool HasCodeStructure(string strippedCode)
    {
        return strippedCode.IndexOfAny(CodePunctuation) >= 0 ||
               Regex.IsMatch(strippedCode, @"(?im)^\s*FROM\s+\S+");
    }

    private static bool MatchesOutcome(string outcome, string strippedCode)
    {
        var lowerOutcome = outcome.ToLowerInvariant();

        // Structural pattern checks on comment-stripped code
        if (lowerOutcome.Contains("layout"))
            return Regex.IsMatch(strippedCode, @"@RenderBody\s*\(\s*\)|Layout\s*=\s*""_Layout""|@RenderSection", RegexOptions.IgnoreCase);

        if (lowerOutcome.Contains("rendersection"))
            return Regex.IsMatch(strippedCode, @"RenderSection(Async)?\s*\(|@section\s+\w+", RegexOptions.IgnoreCase);

        if (lowerOutcome.Contains("viewstart"))
            return Regex.IsMatch(strippedCode, @"Layout\s*=\s*""_Layout""", RegexOptions.IgnoreCase);

        if (lowerOutcome.Contains("validation") || lowerOutcome.Contains("modelstate"))
            return Regex.IsMatch(strippedCode, @"ModelState\.IsValid|asp-validation-(for|summary)|\[(Required|Range|StringLength|DataType)", RegexOptions.IgnoreCase);

        if (lowerOutcome.Contains("form"))
            return Regex.IsMatch(strippedCode, @"<form\b[^>]*>|asp-for\s*=|asp-action\s*=", RegexOptions.IgnoreCase);

        if (lowerOutcome.Contains("file") || lowerOutcome.Contains("upload") || lowerOutcome.Contains("receipt"))
            return Regex.IsMatch(strippedCode, @"\bIFormFile\b|multipart/form-data|CopyToAsync\s*\(", RegexOptions.IgnoreCase);

        if (lowerOutcome.Contains("session"))
            return Regex.IsMatch(strippedCode, @"\bISession\b|HttpContext\.Session|\.(Get|Set)(String|Int32)\s*\(|AddSession\s*\(", RegexOptions.IgnoreCase);

        if (lowerOutcome.Contains("tempdata"))
            return Regex.IsMatch(strippedCode, @"TempData\s*\[|TempData\.ContainsKey", RegexOptions.IgnoreCase);

        if (lowerOutcome.Contains("cookie") || lowerOutcome.Contains("currency"))
            return Regex.IsMatch(strippedCode, @"Cookies\.Append\s*\(|new\s+CookieOptions\b|Request\.Cookies\[", RegexOptions.IgnoreCase);

        if (lowerOutcome.Contains("redirect") || lowerOutcome.Contains("prg"))
            return Regex.IsMatch(strippedCode, @"RedirectToAction\s*\(|RedirectToPage\s*\(|TypedResults\.Redirect", RegexOptions.IgnoreCase);

        if (lowerOutcome.Contains("filter"))
            return Regex.IsMatch(strippedCode, @":\s*(ActionFilterAttribute|IActionFilter|IAsyncActionFilter|IFilterMetadata)|OnActionExecuting\s*\(", RegexOptions.IgnoreCase);

        if (lowerOutcome.Contains("middleware"))
            return Regex.IsMatch(strippedCode, @"\bRequestDelegate\b|\bIMiddleware\b|UseMiddleware<|InvokeAsync\s*\(\s*HttpContext|app\.Use\s*\(", RegexOptions.IgnoreCase);

        if (lowerOutcome.Contains("servicecollection") || lowerOutcome.Contains("program.cs"))
            return Regex.IsMatch(strippedCode, @"this\s+IServiceCollection\b|IApplicationBuilder\b|builder\.Services\.", RegexOptions.IgnoreCase);

        if (lowerOutcome.Contains("cors"))
            return Regex.IsMatch(strippedCode, @"AddCors\s*\(|UseCors\s*\(|WithOrigins\s*\(|AllowAnyOrigin\s*\(", RegexOptions.IgnoreCase);

        if (lowerOutcome.Contains("ado") || lowerOutcome.Contains("sqlcommand") || lowerOutcome.Contains("sqlconnection"))
            return Regex.IsMatch(strippedCode, @"\b(SqlConnection|SqliteConnection|SqlCommand|SqlDataReader)\b|Parameters\.Add(WithValue)?\s*\(", RegexOptions.IgnoreCase);

        if (lowerOutcome.Contains("dbcontext") || lowerOutcome.Contains("ef core") || lowerOutcome.Contains("migration"))
            return Regex.IsMatch(strippedCode, @":\s*DbContext\b|DbSet<\s*\w+\s*>|IEntityTypeConfiguration<|HasPrecision\s*\(\s*18\s*,\s*2\s*\)|AddDbContext<", RegexOptions.IgnoreCase);

        if (lowerOutcome.Contains("decimal") || lowerOutcome.Contains("precision"))
            return Regex.IsMatch(strippedCode, @"HasPrecision\s*\(\s*18\s*,\s*2\s*\)|decimal\s*\(\s*18\s*,\s*2\s*\)", RegexOptions.IgnoreCase);

        if (lowerOutcome.Contains("seed"))
            return Regex.IsMatch(strippedCode, @"HasData\s*\(|UseSeeding|EnsureCreated", RegexOptions.IgnoreCase);

        if (lowerOutcome.Contains("linq") || lowerOutcome.Contains("groupby"))
            return Regex.IsMatch(strippedCode, @"\.(Where|GroupBy|Select|Sum|SumAsync|OrderByDescending)\s*\(|AsNoTracking\s*\(", RegexOptions.IgnoreCase);

        if (lowerOutcome.Contains("asnotracking"))
            return Regex.IsMatch(strippedCode, @"\.AsNoTracking\s*\(\s*\)", RegexOptions.IgnoreCase);

        if (lowerOutcome.Contains("pagination") || lowerOutcome.Contains("paginatedlist"))
            return Regex.IsMatch(strippedCode, @"\.Skip\s*\(.*\)\s*\.Take\s*\(|class\s+PaginatedList<|HasPreviousPage|HasNextPage", RegexOptions.IgnoreCase | RegexOptions.Singleline);

        if (lowerOutcome.Contains("solid") || lowerOutcome.Contains("repository") || lowerOutcome.Contains("interface"))
            return Regex.IsMatch(strippedCode, @"\binterface\s+I\w+|AddScoped<\s*I\w+\s*,", RegexOptions.IgnoreCase);

        if (lowerOutcome.Contains("problemdetails") || lowerOutcome.Contains("typedresults"))
            return Regex.IsMatch(strippedCode, @"\bProblemDetails\b|ValidationProblem\s*\(|TypedResults\.\w+\s*\(|CreatedAtAction\s*\(", RegexOptions.IgnoreCase);

        if (lowerOutcome.Contains("api") || lowerOutcome.Contains("mapgroup") || lowerOutcome.Contains("openapi"))
            return Regex.IsMatch(strippedCode, @"Map(Group|Get|Post|Put|Delete)\s*\(|\[ApiController\]|\[(HttpGet|HttpPost|HttpPut|HttpDelete)", RegexOptions.IgnoreCase);

        if (lowerOutcome.Contains("jwt") || lowerOutcome.Contains("authorize") || lowerOutcome.Contains("token"))
            return Regex.IsMatch(strippedCode, @"AddJwtBearer\s*\(|TokenValidationParameters|SymmetricSecurityKey|\[Authorize\]|RequireAuthorization\s*\(|ClaimTypes\.NameIdentifier", RegexOptions.IgnoreCase);

        if (lowerOutcome.Contains("cache") || lowerOutcome.Contains("eviction"))
            return Regex.IsMatch(strippedCode, @"\b(IMemoryCache|IDistributedCache)\b|GetOrCreateAsync\s*\(|\.(Remove|Set)\s*\(", RegexOptions.IgnoreCase);

        if (lowerOutcome.Contains("background") || lowerOutcome.Contains("worker") || lowerOutcome.Contains("iscopes") || lowerOutcome.Contains("servicescope"))
            return Regex.IsMatch(strippedCode, @":\s*BackgroundService\b|IServiceScopeFactory|CreateScope\s*\(|PeriodicTimer", RegexOptions.IgnoreCase);

        if (lowerOutcome.Contains("yarp") || lowerOutcome.Contains("reverseproxy") || lowerOutcome.Contains("gateway"))
            return Regex.IsMatch(strippedCode, @"AddReverseProxy\s*\(|MapReverseProxy\s*\(|X-User-Id|ReverseProxy", RegexOptions.IgnoreCase);

        if (lowerOutcome.Contains("microservice") || lowerOutcome.Contains("outbox") || lowerOutcome.Contains("event"))
            return Regex.IsMatch(strippedCode, @"\bOutboxMessage\b|IntegrationEvent|BeginTransactionAsync\s*\(|IHttpClientFactory|AddHttpClient", RegexOptions.IgnoreCase);

        if (lowerOutcome.Contains("docker") || lowerOutcome.Contains("container"))
            return Regex.IsMatch(strippedCode, @"(?im)^\s*FROM\s+\S+|\bENTRYPOINT\s*\[|ASPNETCORE_HTTP_PORTS|dotnet\s+publish", RegexOptions.IgnoreCase);

        if (lowerOutcome.Contains("healthcheck") || lowerOutcome.Contains("health"))
            return Regex.IsMatch(strippedCode, @"AddHealthChecks\s*\(|MapHealthChecks\s*\(", RegexOptions.IgnoreCase);

        // Strict fallback: require code structure AND >= 65% of meaningful technical tokens in stripped code
        var lowerCode = strippedCode.ToLowerInvariant();
        var keywords = lowerOutcome.Split([' ', ',', '(', ')', '.', ':', '-', '/', '`', '"', '\''], StringSplitOptions.RemoveEmptyEntries)
            .Where(w => w.Length > 4 && !new[] { "should", "using", "implement", "create", "support", "provide", "verify", "based", "without", "within", "during" }.Contains(w))
            .Distinct()
            .ToList();

        if (keywords.Count == 0) return false;
        var matchCount = keywords.Count(k => Regex.IsMatch(lowerCode, $@"\b{Regex.Escape(k)}\b"));
        return matchCount >= Math.Ceiling(keywords.Count * 0.65);
    }

    private static (string Code, string? ProjectDir) ScanProjectFiles(string? customPath = null)
    {
        try
        {
            var searchRoots = new List<string>();

            if (!string.IsNullOrWhiteSpace(customPath) && Directory.Exists(customPath))
            {
                searchRoots.Add(Path.GetFullPath(customPath));
            }

            searchRoots.Add(Directory.GetCurrentDirectory());

            var envDirs = new[] { "WORKSPACE_ROOT", "PROJECT_DIR", "IDEA_INITIAL_DIRECTORY" };
            foreach (var envVar in envDirs)
            {
                var val = Environment.GetEnvironmentVariable(envVar);
                if (!string.IsNullOrWhiteSpace(val) && Directory.Exists(val))
                {
                    searchRoots.Add(val);
                }
            }

            string? projectDir = null;
            foreach (var root in searchRoots)
            {
                if (Directory.GetFiles(root, "*.csproj", SearchOption.TopDirectoryOnly).Length > 0 ||
                    Directory.GetFiles(root, "*.sln", SearchOption.TopDirectoryOnly).Length > 0)
                {
                    projectDir = root;
                    break;
                }

                try
                {
                    foreach (var sub in Directory.GetDirectories(root))
                    {
                        if (Directory.GetFiles(sub, "*.csproj", SearchOption.TopDirectoryOnly).Length > 0)
                        {
                            projectDir = sub;
                            break;
                        }
                    }
                }
                catch { }

                if (projectDir != null) break;
            }

            var targetDir = projectDir ?? searchRoots[0];
            var extensions = new[] { "*.cs", "*.cshtml", "*.json", "*Dockerfile*", "*.dockerignore", "*.yml", "*.yaml" };
            var candidateFiles = new List<string>();

            foreach (var ext in extensions)
            {
                var files = Directory.GetFiles(targetDir, ext, SearchOption.AllDirectories)
                    .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}") &&
                                !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") &&
                                !f.Contains($"{Path.DirectorySeparatorChar}.git{Path.DirectorySeparatorChar}") &&
                                !f.Contains($"{Path.DirectorySeparatorChar}.nuget{Path.DirectorySeparatorChar}"))
                    .Take(40);
                candidateFiles.AddRange(files);
            }

            if (candidateFiles.Count == 0) return (string.Empty, projectDir);

            var aggregated = new StringBuilder();
            foreach (var file in candidateFiles)
            {
                try
                {
                    aggregated.AppendLine($"// File: {Path.GetFileName(file)}");
                    aggregated.AppendLine(File.ReadAllText(file));
                }
                catch { }
            }
            return (aggregated.ToString(), projectDir);
        }
        catch
        {
            return (string.Empty, null);
        }
    }

    private static string GenerateBuildFailureFeedback(LearningModule module, BuildCheckResult build)
    {
        var fb = new StringBuilder();
        fb.AppendLine($"Before checking patterns for **{module.Title}**, your project must compile cleanly.");
        fb.AppendLine($"\n**Build Status:** {build.Summary}");
        if (build.Diagnostics.Count > 0)
        {
            fb.AppendLine("\n**Compiler Diagnostics:**");
            foreach (var d in build.Diagnostics)
            {
                fb.AppendLine($"- `{d}`");
            }
        }
        return fb.ToString();
    }

    private static string GeneratePositiveFeedback(
        LearningModule module,
        List<string> passed,
        List<string> missing,
        BuildCheckResult? build)
    {
        var fb = new StringBuilder();
        fb.AppendLine($"Outstanding work on **{module.Title}**! You implemented the core mechanics cleanly.");
        if (build is { Executed: true, Succeeded: true })
        {
            fb.AppendLine($"\n**Build Check:** [x] {build.Summary}");
        }
        fb.AppendLine("\n**Verified Aspects:**");
        foreach (var p in passed)
        {
            fb.AppendLine($"- [x] {p}");
        }

        if (missing.Count > 0)
        {
            fb.AppendLine("\n**Optional Polish Ideas:**");
            foreach (var m in missing)
            {
                fb.AppendLine($"- Consider refining: {m}");
            }
        }

        if (!string.IsNullOrWhiteSpace(module.PostCompletionStory))
        {
            fb.AppendLine("\n---");
            fb.AppendLine(module.PostCompletionStory);
        }

        return fb.ToString();
    }

    private static string GenerateConstructiveFeedback(LearningModule module, List<string> missing)
    {
        var fb = new StringBuilder();
        fb.AppendLine($"Your solution for **{module.Title}** is taking shape, but key implementation elements are still missing:");
        fb.AppendLine("\n**Areas to Address:**");
        foreach (var m in missing)
        {
            fb.AppendLine($"- [ ] {m}");
        }
        fb.AppendLine("\n*Tip: Focus on one requirement at a time. Call `get_hint` if you need guidance on architectural syntax.*");
        return fb.ToString();
    }
}
