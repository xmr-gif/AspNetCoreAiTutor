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
}

public class ProgressService : IProgressService
{
    private const string ProgressFileName = ".aspnetcore-tutor.json";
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
            ? Path.Combine(Directory.GetCurrentDirectory(), ProgressFileName)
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
