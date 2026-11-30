using AspNetCoreAiTutor.Models;

namespace AspNetCoreAiTutor.Services;

public interface IVerifierService
{
    VerificationResult VerifyExercise(LearningModule module, string? studentCode = null, string? studentNotes = null, string? projectPath = null);
}

public class VerifierService : IVerifierService
{
    public VerificationResult VerifyExercise(LearningModule module, string? studentCode = null, string? studentNotes = null, string? projectPath = null)
    {
        var result = new VerificationResult();
        var codeToScan = studentCode ?? string.Empty;

        // If no code was provided in the argument, look for relevant source files in the local workspace
        if (string.IsNullOrWhiteSpace(codeToScan))
        {
            codeToScan = ScanProjectFiles(projectPath);
        }

        // If studentNotes looks like code or contains C#/Razor, include it
        if (!string.IsNullOrWhiteSpace(studentNotes) && (studentNotes.Contains('{') || studentNotes.Contains("class ") || studentNotes.Contains("@")))
        {
            codeToScan += "\n" + studentNotes;
        }

        if (string.IsNullOrWhiteSpace(codeToScan) && string.IsNullOrWhiteSpace(studentNotes))
        {
            result.Passed = false;
            result.Summary = $"No code was submitted and no local project files were found for {module.Title}.";
            result.Feedback = "Please submit your implementation code via the `code` parameter, pass `project_path`, or run this tool inside your BudgetFlow project directory.";
            result.MissingChecks.AddRange(module.ExpectedOutcomes);
            result.NextStepRecommendation = "Implement the exercise outlined in the module and submit your code or files for review.";
            return result;
        }

        // Evaluate expected outcomes against code
        var passedChecks = new List<string>();
        var missingChecks = new List<string>();

        foreach (var outcome in module.ExpectedOutcomes)
        {
            if (MatchesOutcome(outcome, codeToScan, module.Id))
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

        // If at least 70% of checks pass, or if student code clearly implements the main goal
        var passRatio = module.ExpectedOutcomes.Count > 0
            ? (double)passedChecks.Count / module.ExpectedOutcomes.Count
            : 1.0;

        result.Passed = passRatio >= 0.70;

        if (result.Passed)
        {
            result.Summary = $"Congratulations! You have successfully completed {module.Title} ({passedChecks.Count}/{module.ExpectedOutcomes.Count} criteria met).";
            result.Feedback = GeneratePositiveFeedback(module, passedChecks, missingChecks);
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

    private static bool MatchesOutcome(string outcome, string code, string moduleId)
    {
        var lowerCode = code.ToLowerInvariant();
        var lowerOutcome = outcome.ToLowerInvariant();

        // Specific heuristic checks based on keywords
        if (lowerOutcome.Contains("layout") && (lowerCode.Contains("_layout") || lowerCode.Contains("@renderbody")))
            return true;
        if (lowerOutcome.Contains("rendersection") && (lowerCode.Contains("rendersection") || lowerCode.Contains("@section")))
            return true;
        if (lowerOutcome.Contains("viewstart") && lowerCode.Contains("_viewstart"))
            return true;
        if (lowerOutcome.Contains("validation") && (lowerCode.Contains("modelstate.isvalid") || lowerCode.Contains("asp-validation")))
            return true;
        if (lowerOutcome.Contains("form") && (lowerCode.Contains("asp-for") || lowerCode.Contains("asp-action") || lowerCode.Contains("<form")))
            return true;
        if ((lowerOutcome.Contains("file") || lowerOutcome.Contains("upload") || lowerOutcome.Contains("receipt")) && 
            (lowerCode.Contains("iformfile") || lowerCode.Contains("multipart/form-data") || lowerCode.Contains("copytoasync")))
            return true;
        if (lowerOutcome.Contains("session") && (lowerCode.Contains("isession") || lowerCode.Contains("getstring") || lowerCode.Contains("setstring") || lowerCode.Contains("session")))
            return true;
        if (lowerOutcome.Contains("tempdata") && lowerCode.Contains("tempdata"))
            return true;
        if (lowerOutcome.Contains("filter") && (lowerCode.Contains("actionfilter") || lowerCode.Contains("onactionexecuting") || lowerCode.Contains("ifilter")))
            return true;
        if (lowerOutcome.Contains("middleware") && (lowerCode.Contains("imiddleware") || lowerCode.Contains("usemiddleware") || lowerCode.Contains("requestdelegate") || lowerCode.Contains("app.use")))
            return true;
        if ((lowerOutcome.Contains("servicecollection") || lowerOutcome.Contains("program.cs")) && (lowerCode.Contains("iservicecollection") || lowerCode.Contains("iapplicationbuilder") || lowerCode.Contains("this iservicecollection") || lowerCode.Contains("services.")))
            return true;
        if (lowerOutcome.Contains("cors") && (lowerCode.Contains("addcors") || lowerCode.Contains("usecors") || lowerCode.Contains("withorigins") || lowerCode.Contains("allowanyorigin")))
            return true;
        if ((lowerOutcome.Contains("ado") || lowerOutcome.Contains("sqlcommand") || lowerOutcome.Contains("sqlconnection")) &&
            (lowerCode.Contains("sqlconnection") || lowerCode.Contains("sqlcommand") || lowerCode.Contains("parameters.add") || lowerCode.Contains("sqldatareader") || lowerCode.Contains("sqliteconnection")))
            return true;
        if (lowerOutcome.Contains("dbcontext") && (lowerCode.Contains("dbcontext") || lowerCode.Contains("dbset<")))
            return true;
        if (lowerOutcome.Contains("linq") && (lowerCode.Contains(".where(") || lowerCode.Contains(".groupby(") || lowerCode.Contains(".sum(") || lowerCode.Contains(".select(")))
            return true;
        if (lowerOutcome.Contains("pagination") && (lowerCode.Contains("skip(") || lowerCode.Contains("take(") || lowerCode.Contains("paginatedlist") || lowerCode.Contains("pageindex")))
            return true;
        if (lowerOutcome.Contains("solid") && (lowerCode.Contains("interface ") || lowerCode.Contains("addscoped<") || lowerCode.Contains("repository")))
            return true;
        if (lowerOutcome.Contains("problemdetails") && (lowerCode.Contains("problemdetails") || lowerCode.Contains("validationproblem") || lowerCode.Contains("typedresults") || lowerCode.Contains("createdataction")))
            return true;
        if (lowerOutcome.Contains("api") && (lowerCode.Contains("mapget") || lowerCode.Contains("mappost") || lowerCode.Contains("apicontroller") || lowerCode.Contains("httpget") || lowerCode.Contains("httpput") || lowerCode.Contains("httpdelete")))
            return true;
        if (lowerOutcome.Contains("jwt") && (lowerCode.Contains("jwtbearer") || lowerCode.Contains("authorize") || lowerCode.Contains("symmetricsecuritykey") || lowerCode.Contains("claimsidentity") || lowerCode.Contains("tokenvalidationparameters")))
            return true;
        if (lowerOutcome.Contains("cache") && (lowerCode.Contains("imemorycache") || lowerCode.Contains("idistributedcache") || lowerCode.Contains("getorcreate") || lowerCode.Contains("responsecache")))
            return true;
        if (lowerOutcome.Contains("yarp") || lowerOutcome.Contains("reverseproxy") || lowerOutcome.Contains("gateway"))
        {
            if (lowerCode.Contains("yarp") || lowerCode.Contains("reverseproxy") || lowerCode.Contains("mapreverseproxy") || lowerCode.Contains("transforms") || lowerCode.Contains("x-user-id"))
                return true;
        }
        if (lowerOutcome.Contains("microservice") || lowerOutcome.Contains("messaging") || lowerOutcome.Contains("outbox"))
        {
            if (lowerCode.Contains("event") || lowerCode.Contains("publish") || lowerCode.Contains("consumer") || lowerCode.Contains("message") || lowerCode.Contains("outbox"))
                return true;
        }
        if ((lowerOutcome.Contains("docker") || lowerOutcome.Contains("container")) && (lowerCode.Contains("from ") || lowerCode.Contains("entrypoint") || lowerCode.Contains("dockerfile") || lowerCode.Contains("aspnetcore_http_ports") || lowerCode.Contains("aspnet:") || lowerCode.Contains("dotnet publish")))
            return true;
        if (lowerOutcome.Contains("healthcheck") && (lowerCode.Contains("addhealthchecks") || lowerCode.Contains("maphealthchecks") || lowerCode.Contains("healthcheck") || lowerCode.Contains("/healthz")))
            return true;

        // Generic keyword matching: if any major key terms of the outcome are present in code
        var keywords = lowerOutcome.Split(new[] { ' ', ',', '(', ')', '.', ':', '-', '/' }, StringSplitOptions.RemoveEmptyEntries)
            .Where(w => w.Length > 4 && !new[] { "should", "using", "implement", "create", "support", "provide", "verify" }.Contains(w))
            .ToList();

        if (keywords.Count > 0)
        {
            var matchCount = keywords.Count(k => lowerCode.Contains(k));
            return matchCount >= Math.Ceiling(keywords.Count * 0.4);
        }

        return true;
    }

    private static string ScanProjectFiles(string? customPath = null)
    {
        try
        {
            var searchRoots = new List<string>();

            if (!string.IsNullOrWhiteSpace(customPath) && Directory.Exists(customPath))
            {
                searchRoots.Add(Path.GetFullPath(customPath));
            }

            var cwd = Directory.GetCurrentDirectory();
            searchRoots.Add(cwd);

            // Also check environment variables if set by IDEs
            var envDirs = new[] { "WORKSPACE_ROOT", "PROJECT_DIR", "IDEA_INITIAL_DIRECTORY" };
            foreach (var envVar in envDirs)
            {
                var val = Environment.GetEnvironmentVariable(envVar);
                if (!string.IsNullOrWhiteSpace(val) && Directory.Exists(val))
                {
                    searchRoots.Add(val);
                }
            }

            // Look for any directory containing a .csproj or .sln
            string? projectDir = null;
            foreach (var root in searchRoots)
            {
                if (Directory.GetFiles(root, "*.csproj", SearchOption.TopDirectoryOnly).Length > 0 ||
                    Directory.GetFiles(root, "*.sln", SearchOption.TopDirectoryOnly).Length > 0)
                {
                    projectDir = root;
                    break;
                }

                // Check 1 level down
                try
                {
                    var subdirs = Directory.GetDirectories(root);
                    foreach (var sub in subdirs)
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

            var targetDir = projectDir ?? searchRoots.First();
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

            if (candidateFiles.Count == 0) return string.Empty;

            var aggregated = new System.Text.StringBuilder();
            foreach (var file in candidateFiles)
            {
                try
                {
                    aggregated.AppendLine($"// File: {Path.GetFileName(file)}");
                    aggregated.AppendLine(File.ReadAllText(file));
                }
                catch { }
            }
            return aggregated.ToString();
        }
        catch
        {
            return string.Empty;
        }
    }

    private static string GeneratePositiveFeedback(LearningModule module, List<string> passed, List<string> missing)
    {
        var fb = new System.Text.StringBuilder();
        fb.AppendLine($"Outstanding work on **{module.Title}**! You implemented the core mechanics cleanly.");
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

        if (module.Id.Equals("module-02", StringComparison.OrdinalIgnoreCase))
        {
            fb.AppendLine("\n---");
            fb.AppendLine("### 📖 Senior Architect Story: The 'Over-Posting' Incident & The Birth of DTOs\n");
            fb.AppendLine("> **Imagine this scenario:** BudgetFlow is running in production. To save time, an engineer binds the HTTP form directly to the core database entity: `Transaction`.");
            fb.AppendLine("> That entity has sensitive internal properties: `Id`, `UserId`, `IsAdminVerified`, and `AuditHash`.");
            fb.AppendLine(">");
            fb.AppendLine("> An observant user opens browser DevTools, inspects the form, and slips in a hidden input: `<input type=\"hidden\" name=\"IsAdminVerified\" value=\"true\" />`.");
            fb.AppendLine("> Because ASP.NET Core binds every matching property by default, it eagerly sets `IsAdminVerified = true` and saves it straight into the database! This is the classic **Over-Posting (Mass Assignment)** vulnerability.");
            fb.AppendLine("> And when the server returns the model back, it accidentally leaks internal audit hashes to the client.");
            fb.AppendLine("\n**The Architectural Fix: DTOs (Data Transfer Objects)**");
            fb.AppendLine("- **Request DTO (`TransactionCreateRequestDto`)**: A strict security guard at the door. It accepts *only* the specific fields the client is permitted to provide (`Amount`, `Category`, `Description`). Malicious injected fields are completely ignored.");
            fb.AppendLine("- **Response DTO (`TransactionResponseDto`)**: A curated delivery box. It exposes *only* the safe, formatted data the consumer needs to see, shielding your database schema and secrets.");
            fb.AppendLine("- **Domain Model (`Transaction`)**: Kept pure and private inside your business logic and database.");
            fb.AppendLine("\n*Keep this architectural boundary in mind as we expand BudgetFlow into APIs and database persistence!*");
        }

        return fb.ToString();
    }

    private static string GenerateConstructiveFeedback(LearningModule module, List<string> missing)
    {
        var fb = new System.Text.StringBuilder();
        fb.AppendLine($"Your solution for **{module.Title}** is taking great shape, but a few key requirements are still missing:");
        fb.AppendLine("\n**Areas to Address:**");
        foreach (var m in missing)
        {
            fb.AppendLine($"- [ ] {m}");
        }
        fb.AppendLine("\n*Tip: Focus on one requirement at a time. Call `get_hint` if you need guidance on architectural syntax.*");
        return fb.ToString();
    }
}
