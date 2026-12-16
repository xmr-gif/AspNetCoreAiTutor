using System.Text.Json;
using AspNetCoreAiTutor.Models;

namespace AspNetCoreAiTutor.Services;

public interface IProgressService
{
    StudentProgress GetProgress();
    void SetExperienceLevel(ExperienceLevel level);
    void UpdateModuleStatus(string moduleId, ModuleStatus status, string? notes = null);
    void RecordHintUsed(string moduleId);
    void SetCurrentModule(string moduleId);
    string GetProgressSummary(int totalModules);
    void ResetProgress();
}

public class ProgressService : IProgressService
{
    public const string ProgressFileName = ".aspnetcore-tutor.json";
    private static readonly object FileLock = new();

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    private StudentProgress _currentProgress;
    private readonly string _progressFilePath;

    public ProgressService(string? customPath = null)
    {
        _progressFilePath = string.IsNullOrWhiteSpace(customPath)
            ? ResolveProgressFilePath()
            : customPath;

        _currentProgress = LoadFromFile();
    }

    public StudentProgress GetProgress()
    {
        lock (FileLock)
        {
            return _currentProgress;
        }
    }

    public void SetExperienceLevel(ExperienceLevel level)
    {
        lock (FileLock)
        {
            _currentProgress.ExperienceLevel = level;
            _currentProgress.LastActiveAt = DateTime.UtcNow;
            SaveToFile();
        }
    }

    public void SetCurrentModule(string moduleId)
    {
        lock (FileLock)
        {
            _currentProgress.CurrentModuleId = moduleId;
            _currentProgress.LastActiveAt = DateTime.UtcNow;

            EnsureModuleRecord(moduleId);
            if (_currentProgress.Modules[moduleId].Status == ModuleStatus.NotStarted)
            {
                _currentProgress.Modules[moduleId].Status = ModuleStatus.InProgress;
                _currentProgress.Modules[moduleId].StartedAt = DateTime.UtcNow;
            }

            SaveToFile();
        }
    }

    public void UpdateModuleStatus(string moduleId, ModuleStatus status, string? notes = null)
    {
        lock (FileLock)
        {
            EnsureModuleRecord(moduleId);
            var record = _currentProgress.Modules[moduleId];
            record.Status = status;
            record.Notes = notes ?? record.Notes;

            if (status == ModuleStatus.InProgress && record.StartedAt == null)
            {
                record.StartedAt = DateTime.UtcNow;
            }
            else if (status == ModuleStatus.Completed)
            {
                record.CompletedAt = DateTime.UtcNow;
            }

            _currentProgress.LastActiveAt = DateTime.UtcNow;
            SaveToFile();
        }
    }

    public void RecordHintUsed(string moduleId)
    {
        lock (FileLock)
        {
            EnsureModuleRecord(moduleId);
            _currentProgress.Modules[moduleId].HintsUsed++;
            _currentProgress.LastActiveAt = DateTime.UtcNow;
            SaveToFile();
        }
    }

    public string GetProgressSummary(int totalModules)
    {
        lock (FileLock)
        {
            var completed = _currentProgress.GetCompletedCount();
            var percentage = totalModules > 0 ? (completed * 100) / totalModules : 0;
            return $"Level: {_currentProgress.ExperienceLevel} | Current: {_currentProgress.CurrentModuleId} | Progress: {completed}/{totalModules} ({percentage}%) completed";
        }
    }

    public void ResetProgress()
    {
        lock (FileLock)
        {
            _currentProgress = new StudentProgress();
            SaveToFile(_currentProgress);
        }
    }

    private void EnsureModuleRecord(string moduleId)
    {
        if (!_currentProgress.Modules.ContainsKey(moduleId))
        {
            _currentProgress.Modules[moduleId] = new ModuleProgressRecord
            {
                ModuleId = moduleId,
                Status = ModuleStatus.NotStarted
            };
        }
    }

    private static string ResolveProgressFilePath()
    {
        try
        {
            // Search upward from the current directory for an existing .aspnetcore-tutor.json
            var dir = new DirectoryInfo(Directory.GetCurrentDirectory());
            while (dir != null)
            {
                var candidate = Path.Combine(dir.FullName, ProgressFileName);
                if (File.Exists(candidate))
                {
                    return candidate;
                }
                dir = dir.Parent;
            }
        }
        catch { }

        // Default to current working directory
        return Path.Combine(Directory.GetCurrentDirectory(), ProgressFileName);
    }

    private StudentProgress LoadFromFile()
    {
        lock (FileLock)
        {
            try
            {
                if (File.Exists(_progressFilePath))
                {
                    var json = File.ReadAllText(_progressFilePath);
                    var loaded = JsonSerializer.Deserialize<StudentProgress>(json, JsonOptions);
                    if (loaded != null)
                    {
                        return loaded;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Warning: Could not read {_progressFilePath}: {ex.Message}. Initializing fresh progress.");
            }

            var fresh = new StudentProgress();
            SaveToFile(fresh);
            return fresh;
        }
    }

    private void SaveToFile(StudentProgress? progress = null)
    {
        try
        {
            var dir = Path.GetDirectoryName(_progressFilePath);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }
            var toSave = progress ?? _currentProgress;
            var json = JsonSerializer.Serialize(toSave, JsonOptions);
            File.WriteAllText(_progressFilePath, json);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Warning: Could not write progress to {_progressFilePath}: {ex.Message}");
        }
    }
}

public class HttpSessionProgressService : IProgressService
{
    private readonly ProgressService _inner;

    public HttpSessionProgressService(Microsoft.AspNetCore.Http.IHttpContextAccessor httpContextAccessor)
    {
        var context = httpContextAccessor.HttpContext;
        var rawId = context?.Request.Headers["X-Student-Id"].FirstOrDefault()
                    ?? context?.Request.Headers["Mcp-Session-Id"].FirstOrDefault()
                    ?? "default-http-session";

        var sanitized = new string(rawId.Where(c => char.IsLetterOrDigit(c) || c == '-' || c == '_').Take(64).ToArray());
        if (string.IsNullOrWhiteSpace(sanitized))
        {
            sanitized = "default-http-session";
        }

        var sessionPath = Path.Combine(AppContext.BaseDirectory, "data", "sessions", $"{sanitized}.json");
        _inner = new ProgressService(sessionPath);
    }

    public StudentProgress GetProgress() => _inner.GetProgress();
    public void SetExperienceLevel(ExperienceLevel level) => _inner.SetExperienceLevel(level);
    public void UpdateModuleStatus(string moduleId, ModuleStatus status, string? notes = null) => _inner.UpdateModuleStatus(moduleId, status, notes);
    public void RecordHintUsed(string moduleId) => _inner.RecordHintUsed(moduleId);
    public void SetCurrentModule(string moduleId) => _inner.SetCurrentModule(moduleId);
    public string GetProgressSummary(int totalModules) => _inner.GetProgressSummary(totalModules);
    public void ResetProgress() => _inner.ResetProgress();
}
