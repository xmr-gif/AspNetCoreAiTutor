using AspNetCoreAiTutor.Services;
using Xunit;

namespace AspNetCoreAiTutor.Tests;

public class CurriculumServiceTests
{
    private readonly CurriculumService _curriculum = new();

    [Fact]
    public void LoadsAll13ModulesInOrder()
    {
        var modules = _curriculum.GetAllModules();
        Assert.Equal(13, modules.Count);
        for (int i = 0; i < modules.Count; i++)
        {
            Assert.Equal(i + 1, modules[i].Order);
        }
    }

    [Theory]
    [InlineData("module-01", "module-01")]
    [InlineData("1", "module-01")]
    [InlineData("layouts", "module-01")]
    [InlineData("module-13", "module-13")]
    [InlineData("13", "module-13")]
    public void GetModuleByIdMatchesIdOrderAndSlug(string input, string expectedId)
    {
        var module = _curriculum.GetModuleById(input);
        Assert.NotNull(module);
        Assert.Equal(expectedId, module!.Id);
    }

    [Fact]
    public void Module02HasDataDrivenPostCompletionStory()
    {
        var mod2 = _curriculum.GetModuleById("module-02");
        Assert.NotNull(mod2);
        Assert.False(string.IsNullOrWhiteSpace(mod2!.PostCompletionStory));
        Assert.Contains("Over-Posting", mod2.PostCompletionStory);
    }

    [Theory]
    [InlineData("layouts")]
    [InlineData("efcore")]
    [InlineData("jwt")]
    [InlineData("webapi")]
    public void GetExampleReturnsCodeForCoreTopics(string topic)
    {
        var example = _curriculum.GetExample(topic);
        Assert.DoesNotContain("No code example found", example);
        Assert.True(example.Length > 50);
    }
}
