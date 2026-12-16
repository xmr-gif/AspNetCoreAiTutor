using AspNetCoreAiTutor.Models;
using AspNetCoreAiTutor.Services;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace AspNetCoreAiTutor.Tests;

public class ProgressServiceTests : IDisposable
{
    private readonly string _tempDir;

    public ProgressServiceTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"tutor-prog-tests-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
    }

    public void Dispose()
    {
        try { Directory.Delete(_tempDir, recursive: true); } catch { }
    }

    [Fact]
    public void PersistsExperienceLevelHintsAndModuleStatus()
    {
        var file = Path.Combine(_tempDir, ".aspnetcore-tutor.json");
        var service = new ProgressService(file);

        service.SetExperienceLevel(ExperienceLevel.Advanced);
        service.SetCurrentModule("module-03");
        service.RecordHintUsed("module-03");
        service.UpdateModuleStatus("module-03", ModuleStatus.Completed, "Done");

        var reloaded = new ProgressService(file);
        var state = reloaded.GetProgress();

        Assert.Equal(ExperienceLevel.Advanced, state.ExperienceLevel);
        Assert.Equal("module-03", state.CurrentModuleId);
        Assert.Equal(ModuleStatus.Completed, state.Modules["module-03"].Status);
        Assert.Equal(1, state.Modules["module-03"].HintsUsed);
        Assert.Equal("Done", state.Modules["module-03"].Notes);
    }

    [Fact]
    public void HttpSessionProgressServiceIsolatesStudentsByHeader()
    {
        var ctxA = new DefaultHttpContext();
        ctxA.Request.Headers["X-Student-Id"] = $"alice_{Guid.NewGuid():N}";
        var accessorA = new HttpContextAccessor { HttpContext = ctxA };

        var ctxB = new DefaultHttpContext();
        ctxB.Request.Headers["X-Student-Id"] = $"bob_{Guid.NewGuid():N}";
        var accessorB = new HttpContextAccessor { HttpContext = ctxB };

        var serviceA = new HttpSessionProgressService(accessorA);
        var serviceB = new HttpSessionProgressService(accessorB);

        serviceA.SetExperienceLevel(ExperienceLevel.Advanced);
        serviceA.UpdateModuleStatus("module-01", ModuleStatus.Completed);

        Assert.Equal(ExperienceLevel.Advanced, serviceA.GetProgress().ExperienceLevel);
        Assert.Equal(1, serviceA.GetProgress().GetCompletedCount());

        Assert.Equal(ExperienceLevel.Beginner, serviceB.GetProgress().ExperienceLevel);
        Assert.Equal(0, serviceB.GetProgress().GetCompletedCount());
    }
}
