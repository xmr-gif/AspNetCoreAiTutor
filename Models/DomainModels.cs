namespace AspNetCoreAiTutor.Models;

public enum ExperienceLevel
{
    Beginner,
    Intermediate,
    Advanced
}

public enum ModuleStatus
{
    NotStarted,
    InProgress,
    Completed
}

public class ModuleHint
{
    public int Level { get; set; }
    public string Description { get; set; } = string.Empty;
}

public class LearningModule
{
    public string Id { get; set; } = string.Empty;
    public int Order { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public List<string> Concepts { get; set; } = new();
    public string ExerciseTitle { get; set; } = string.Empty;
    public string ExerciseGoal { get; set; } = string.Empty;
    public List<string> ExpectedOutcomes { get; set; } = new();
    public List<ModuleHint> Hints { get; set; } = new();
    public string ContentPath { get; set; } = string.Empty;
    public string ExampleTopic { get; set; } = string.Empty;
    public string? PostCompletionStory { get; set; }
}

public class ModuleProgressRecord
{
    public string ModuleId { get; set; } = string.Empty;
    public ModuleStatus Status { get; set; } = ModuleStatus.NotStarted;
    public int HintsUsed { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string? Notes { get; set; }
}

public class StudentProgress
{
    public ExperienceLevel ExperienceLevel { get; set; } = ExperienceLevel.Beginner;
    public string CurrentModuleId { get; set; } = "module-01";
    public DateTime StartedAt { get; set; } = DateTime.UtcNow;
    public DateTime LastActiveAt { get; set; } = DateTime.UtcNow;
    public Dictionary<string, ModuleProgressRecord> Modules { get; set; } = new();

    public int GetCompletedCount() => Modules.Values.Count(m => m.Status == ModuleStatus.Completed);
    public int GetTotalCount(int totalModules) => totalModules;
}

public class BuildCheckResult
{
    public bool Executed { get; set; }
    public bool Succeeded { get; set; }
    public List<string> Diagnostics { get; set; } = new();
    public string Summary { get; set; } = string.Empty;
}

public class VerificationResult
{
    public bool Passed { get; set; }
    public string Summary { get; set; } = string.Empty;
    public List<string> PassedChecks { get; set; } = new();
    public List<string> MissingChecks { get; set; } = new();
    public string Feedback { get; set; } = string.Empty;
    public string NextStepRecommendation { get; set; } = string.Empty;
    public BuildCheckResult? BuildResult { get; set; }
}
