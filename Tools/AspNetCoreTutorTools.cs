using System.ComponentModel;
using System.Text;
using AspNetCoreAiTutor.Models;
using AspNetCoreAiTutor.Services;
using ModelContextProtocol.Server;

namespace AspNetCoreAiTutor.Tools;

[McpServerToolType]
public class AspNetCoreTutorTools(
    ICurriculumService curriculum,
    IProgressService progress,
    IVerifierService verifier)
{
    [McpServerTool, Description("Initializes the ASP.NET Core AI tutor session, loads persona, curriculum overview, and student progress.")]
    public string start_tutor()
    {
        var sb = new StringBuilder();
        sb.AppendLine(curriculum.GetPersonaPrompt());
        sb.AppendLine();
        sb.AppendLine("---");
        sb.AppendLine("### Current Student Status");

        var allModules = curriculum.GetAllModules();
        var currentProgress = progress.GetProgress();
        sb.AppendLine(progress.GetProgressSummary(allModules.Count));
        sb.AppendLine();

        var activeModule = curriculum.GetModuleById(currentProgress.CurrentModuleId) ?? allModules.FirstOrDefault();
        if (activeModule != null)
        {
            sb.AppendLine($"**Active Module**: Module {activeModule.Order} – {activeModule.Title}");
            sb.AppendLine($"**Goal**: {activeModule.ExerciseGoal}");
            sb.AppendLine();
            sb.AppendLine("To view the full lesson and exercise for the active module, use `get_module` with `" + activeModule.Id + "`.");
        }

        sb.AppendLine();
        sb.AppendLine("### Quick Actions");
        sb.AppendLine($"- `list_modules`: View all {allModules.Count} modules in the BudgetFlow curriculum.");
        sb.AppendLine("- `get_module`: Read the lesson, code snippet, and hands-on exercise.");
        sb.AppendLine("- `get_example`: Retrieve focused, idiomatic code examples by topic.");
        sb.AppendLine("- `check_exercise`: Validate your implementation against learning goals.");
        sb.AppendLine("- `get_hint`: Request progressive hints (levels 1 to 3) if you get stuck.");
        sb.AppendLine("- `set_experience_level`: Adjust pacing between Beginner, Intermediate, and Advanced.");

        return sb.ToString();
    }

    [McpServerTool, Description("Fetches the complete lesson, architecture walkthrough, example, and exercise for a module. Call this ONCE when beginning a module. Once loaded, keep the lesson in context and do NOT call get_module repeatedly for the same module.")]
    public string get_module([Description("Module ID (e.g., 'module-01', '1', or 'layouts')")] string moduleId)
    {
        var module = curriculum.GetModuleById(moduleId);
        if (module == null)
        {
            return $"Error: Module '{moduleId}' not found. Call `list_modules` to view all available modules.";
        }

        // Set this module as the active module in progress tracking
        progress.SetCurrentModule(module.Id);

        var content = curriculum.GetModuleContent(module.Id);
        var sb = new StringBuilder();
        sb.AppendLine(content);
        sb.AppendLine();
        sb.AppendLine("---");
        sb.AppendLine("> 🛑 **INSTRUCTIONS FOR AI CODING ASSISTANTS**:");
        sb.AppendLine("> 1. **DO NOT write or edit the solution code for the student.**");
        sb.AppendLine("> 2. **DO NOT call `get_module` again for this module.** You now have the complete lesson in context. Retain it and answer follow-up questions directly.");
        sb.AppendLine("> 3. Present the concept and example above to the student.");
        sb.AppendLine("> 4. Assign the exercise requirements below.");
        sb.AppendLine("> 5. Tell the student: *\"It's your turn! Implement this in your project, and ask me to check your work when you're ready with `check_exercise`.\"*");
        sb.AppendLine("> 6. **STOP and WAIT** for the student to write the code. Do not create or edit project files!");
        sb.AppendLine();
        sb.AppendLine("### Hands-on Exercise: " + module.ExerciseTitle);
        sb.AppendLine("**Objective**: " + module.ExerciseGoal);
        sb.AppendLine();
        sb.AppendLine("**Expected Outcomes to Verify**:");
        foreach (var outcome in module.ExpectedOutcomes)
        {
            sb.AppendLine($"- [ ] {outcome}");
        }
        sb.AppendLine();
        sb.AppendLine("*When ready, implement this in your project and call `check_exercise(moduleId: \"" + module.Id + "\")`.*");
        sb.AppendLine("*If you need guidance, call `get_hint(moduleId: \"" + module.Id + "\", level: 1)`.*");

        return sb.ToString();
    }

    [McpServerTool, Description("Returns a clean, idiomatic ASP.NET Core / C# code example for a requested topic.")]
    public string get_example([Description("Topic name (e.g., 'layouts', 'forms', 'state', 'filters', 'efcore', 'linq', 'pagination', 'solid', 'webapi', 'jwt', 'caching', 'microservices')")] string topic)
    {
        return curriculum.GetExample(topic);
    }

    [McpServerTool, Description("Checks the student's code against expected outcomes for a module and updates progress.")]
    public string check_exercise(
        [Description("Module ID (e.g., 'module-01', '1')")] string moduleId,
        [Description("Optional: The student's code snippet or class implementation. If omitted, tutor scans current workspace.")] string? code = null,
        [Description("Optional: Notes or questions about your implementation.")] string? notes = null,
        [Description("Optional: Local project root path to scan on disk (e.g. './' or project directory).")] string? project_path = null)
    {
        var module = curriculum.GetModuleById(moduleId);
        if (module == null)
        {
            return $"Error: Module '{moduleId}' was not found. Use `list_modules` to check valid module IDs.";
        }

        var result = verifier.VerifyExercise(module, code, notes, project_path);

        if (result.Passed)
        {
            progress.UpdateModuleStatus(module.Id, ModuleStatus.Completed, notes);

            // Advance current module to next if one exists
            var all = curriculum.GetAllModules();
            var next = all.FirstOrDefault(m => m.Order == module.Order + 1);
            if (next != null)
            {
                progress.SetCurrentModule(next.Id);
            }
        }
        else
        {
            progress.UpdateModuleStatus(module.Id, ModuleStatus.InProgress, notes);
        }

        var sb = new StringBuilder();
        sb.AppendLine(result.Summary);
        sb.AppendLine();
        sb.AppendLine(result.Feedback);
        sb.AppendLine();
        sb.AppendLine($"**Next Step**: {result.NextStepRecommendation}");
        sb.AppendLine();
        sb.AppendLine("Current Progress: " + progress.GetProgressSummary(curriculum.GetAllModules().Count));

        return sb.ToString();
    }

    [McpServerTool, Description("Provides progressive hints for a module (level 1: conceptual nudge, level 2: structure, level 3: code guide).")]
    public string get_hint(
        [Description("Module ID (e.g., 'module-01', '1')")] string moduleId,
        [Description("Hint level (1 = Conceptual Nudge, 2 = Architecture/Structure, 3 = Code Implementation)")] int level)
    {
        var module = curriculum.GetModuleById(moduleId);
        if (module == null)
        {
            return $"Error: Module '{moduleId}' was not found.";
        }

        if (level < 1 || level > 3)
        {
            return "Please select a hint level between 1 and 3 (1 = Gentle Nudge, 2 = Structural Guidance, 3 = Code Example).";
        }

        progress.RecordHintUsed(module.Id);

        var hint = module.Hints.FirstOrDefault(h => h.Level == level);
        if (hint != null && !string.IsNullOrWhiteSpace(hint.Description))
        {
            return $"### Hint Level {level} for {module.Title}\n\n{hint.Description}";
        }

        return level switch
        {
            1 => $"### Hint Level 1 (Conceptual) for {module.Title}\nThink about the fundamental ASP.NET Core mechanism here. What component is responsible for {module.Concepts.FirstOrDefault() ?? "this behavior"}? Review the module goals and think about how the pipeline processes the request.",
            2 => $"### Hint Level 2 (Structure) for {module.Title}\nExamine the classes and interfaces involved. For {module.Title}, ensure you configure services in `Program.cs` and implement the proper contracts. Try calling `get_example(topic: \"{module.ExampleTopic}\")` for a structural pattern.",
            _ => $"### Hint Level 3 (Implementation) for {module.Title}\nHere is a direct implementation guide: refer to `get_example(topic: \"{module.ExampleTopic}\")` and adapt the structure to your BudgetFlow models."
        };
    }

    [McpServerTool, Description("Returns the full learning path with completion status and the student's current position.")]
    public string list_modules()
    {
        var modules = curriculum.GetAllModules();
        var prog = progress.GetProgress();

        var sb = new StringBuilder();
        sb.AppendLine("# BudgetFlow ASP.NET Core Learning Path");
        sb.AppendLine(progress.GetProgressSummary(modules.Count));
        sb.AppendLine();

        foreach (var m in modules)
        {
            var isCurrent = string.Equals(prog.CurrentModuleId, m.Id, StringComparison.OrdinalIgnoreCase);
            var statusBadge = prog.Modules.TryGetValue(m.Id, out var rec) && rec.Status == ModuleStatus.Completed
                ? "[x] COMPLETED"
                : (isCurrent ? "[*] ACTIVE" : "[ ] NOT STARTED");

            var currentIndicator = isCurrent ? "  <-- Current Module" : "";
            sb.AppendLine($"### Module {m.Order:D2}: {m.Title} {statusBadge}{currentIndicator}");
            sb.AppendLine($"* **ID**: `{m.Id}` (Slug: `{m.Slug}`)");
            sb.AppendLine($"* **Concepts**: {string.Join(", ", m.Concepts)}");
            sb.AppendLine($"* **Exercise**: {m.ExerciseTitle}");
            if (rec != null && rec.HintsUsed > 0)
            {
                sb.AppendLine($"* *Hints used*: {rec.HintsUsed}");
            }
            sb.AppendLine();
        }

        return sb.ToString();
    }

    [McpServerTool, Description("Sets the student's experience level (Beginner, Intermediate, or Advanced) to adapt tutor guidance.")]
    public string set_experience_level([Description("Experience level: 'Beginner', 'Intermediate', or 'Advanced'")] string level)
    {
        if (Enum.TryParse<ExperienceLevel>(level, true, out var parsed))
        {
            progress.SetExperienceLevel(parsed);
            return $"Experience level updated to **{parsed}**.\n\n" +
                   (parsed switch
                   {
                       ExperienceLevel.Beginner => "Tutor will provide thorough explanations, fundamental C# and ASP.NET Core context, and gentle step-by-step guidance.",
                       ExperienceLevel.Intermediate => "Tutor will focus on idiomatic patterns, best practices, and enterprise standards with standard hints.",
                       ExperienceLevel.Advanced => "Tutor will focus on internal mechanics, high performance, edge cases, scalability, and architectural trade-offs.",
                       _ => "Updated."
                   });
        }

        return "Invalid experience level. Please choose from: `Beginner`, `Intermediate`, or `Advanced`.";
    }
}
