using System.Reflection;
using System.Text.Json;
using AspNetCoreAiTutor.Models;

namespace AspNetCoreAiTutor.Services;

public interface ICurriculumService
{
    IReadOnlyList<LearningModule> GetAllModules();
    LearningModule? GetModuleById(string identifier);
    string GetPersonaPrompt();
    string GetModuleContent(string moduleId);
    string GetExample(string topic);
}

public class CurriculumService : ICurriculumService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip
    };

    private readonly List<LearningModule> _modules = new();
    private readonly Dictionary<string, string> _examples = new(StringComparer.OrdinalIgnoreCase);
    private string _persona = string.Empty;

    public CurriculumService()
    {
        LoadCurriculum();
    }

    public IReadOnlyList<LearningModule> GetAllModules() => _modules;

    public LearningModule? GetModuleById(string identifier)
    {
        if (string.IsNullOrWhiteSpace(identifier)) return null;

        var clean = identifier.Trim();
        // Match by exact Id (module-01), slug (layouts), or number (1 or 01)
        return _modules.FirstOrDefault(m =>
            m.Id.Equals(clean, StringComparison.OrdinalIgnoreCase) ||
            m.Slug.Equals(clean, StringComparison.OrdinalIgnoreCase) ||
            m.Order.ToString().Equals(clean, StringComparison.OrdinalIgnoreCase) ||
            m.Id.Replace("module-", "").TrimStart('0').Equals(clean.TrimStart('0'), StringComparison.OrdinalIgnoreCase));
    }

    public string GetPersonaPrompt() => _persona;

    public string GetModuleContent(string moduleId)
    {
        var module = GetModuleById(moduleId);
        if (module == null)
        {
            return $"Module '{moduleId}' was not found. Use `list_modules` to view available modules.";
        }

        var content = ReadResource(module.ContentPath);
        if (string.IsNullOrWhiteSpace(content))
        {
            return $"# {module.Title}\n\n**Goal**: {module.ExerciseGoal}\n\n**Concepts**: {string.Join(", ", module.Concepts)}";
        }

        return content;
    }

    public string GetExample(string topic)
    {
        if (string.IsNullOrWhiteSpace(topic)) return "Please specify a topic (e.g., 'layouts', 'forms', 'efcore', 'jwt', 'webapi').";

        var cleanTopic = topic.Trim().ToLowerInvariant();
        if (_examples.TryGetValue(cleanTopic, out var example))
        {
            return example;
        }

        var matched = _examples.Keys.FirstOrDefault(k => k.Contains(cleanTopic) || cleanTopic.Contains(k));
        if (matched != null)
        {
            return _examples[matched];
        }

        var available = string.Join(", ", _examples.Keys);
        return $"No code example found for topic '{topic}'. Available topics: {available}.";
    }

    private void LoadCurriculum()
    {
        _persona = ReadResource("Curriculum/Persona/persona.md") ??
                   "# ASP.NET Core AI Tutor\nWelcome to BudgetFlow interactive tutoring!";

        var modulesJson = ReadResource("Curriculum/modules.json");
        if (!string.IsNullOrWhiteSpace(modulesJson))
        {
            try
            {
                var loaded = JsonSerializer.Deserialize<List<LearningModule>>(modulesJson, JsonOptions);
                if (loaded != null)
                {
                    _modules.AddRange(loaded.OrderBy(m => m.Order));
                }
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Warning: Error parsing modules.json: {ex.Message}");
            }
        }

        LoadExamples();
    }

    private void LoadExamples()
    {
        // Try reading known example topics
        string[] knownTopics = {
            "layouts", "forms", "state", "filters", "adonet", "efcore", "linq",
            "pagination", "solid", "webapi", "jwt", "caching", "microservices",
            "deployment", "docker"
        };

        foreach (var topic in knownTopics)
        {
            var code = ReadResource($"Curriculum/Examples/{topic}.cs.txt") ??
                       ReadResource($"Curriculum/Examples/{topic}.txt");
            if (!string.IsNullOrWhiteSpace(code))
            {
                _examples[topic] = code;
            }
        }
    }

    private static string ReadResource(string relativePath)
    {
        // Normalize path separators
        var normalizedPath = relativePath.Replace('\\', '/');

        // 1. Try file system relative to AppContext.BaseDirectory or current directory
        var localPaths = new[]
        {
            Path.Combine(AppContext.BaseDirectory, normalizedPath),
            Path.Combine(Directory.GetCurrentDirectory(), normalizedPath),
            Path.Combine(AppContext.BaseDirectory, "..", "..", "..", normalizedPath)
        };

        foreach (var p in localPaths)
        {
            if (File.Exists(p))
            {
                try
                {
                    return File.ReadAllText(p);
                }
                catch { }
            }
        }

        // 2. Try embedded resource
        var assembly = Assembly.GetExecutingAssembly();
        var manifestName = assembly.GetManifestResourceNames()
            .FirstOrDefault(n => n.EndsWith(normalizedPath.Replace('/', '.'), StringComparison.OrdinalIgnoreCase) ||
                                 n.EndsWith(Path.GetFileName(normalizedPath), StringComparison.OrdinalIgnoreCase));

        if (manifestName != null)
        {
            using var stream = assembly.GetManifestResourceStream(manifestName);
            if (stream != null)
            {
                using var reader = new StreamReader(stream);
                return reader.ReadToEnd();
            }
        }

        return string.Empty;
    }
}
