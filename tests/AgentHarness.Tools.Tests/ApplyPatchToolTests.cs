using AgentHarness.Tools;

namespace AgentHarness.Tools.Tests;

public sealed class ApplyPatchToolTests : TempWorkspaceTestBase
{
    [Fact]
    public async Task ExecuteAsync_UniqueMatch_ReplacesContent()
    {
        var file = Path.Combine(TempDirectory, "code.cs");
        await File.WriteAllTextAsync(file, "var x = 1;\nvar y = 2;");
        var tool = new ApplyPatchTool(TempDirectory);

        var result = await tool.ExecuteAsync(Args("""{"path":"code.cs","find":"var x = 1;","replace":"var x = 42;"}"""));

        Assert.Contains("Patch applicata", result);
        Assert.Equal("var x = 42;\nvar y = 2;", await File.ReadAllTextAsync(file));
    }

    [Fact]
    public async Task ExecuteAsync_PatternNotFound_ReturnsErrorAndKeepsFileUnchanged()
    {
        var file = Path.Combine(TempDirectory, "code.cs");
        await File.WriteAllTextAsync(file, "var x = 1;");
        var tool = new ApplyPatchTool(TempDirectory);

        var result = await tool.ExecuteAsync(Args("""{"path":"code.cs","find":"inesistente","replace":"x"}"""));

        Assert.Contains("Pattern non trovato", result);
        Assert.Equal("var x = 1;", await File.ReadAllTextAsync(file));
    }

    [Fact]
    public async Task ExecuteAsync_AmbiguousPattern_ReturnsErrorAndKeepsFileUnchanged()
    {
        var file = Path.Combine(TempDirectory, "code.cs");
        await File.WriteAllTextAsync(file, "var x = 1;\nvar x = 2;");
        var tool = new ApplyPatchTool(TempDirectory);

        var result = await tool.ExecuteAsync(Args("""{"path":"code.cs","find":"var x","replace":"var y"}"""));

        Assert.Contains("ambiguo", result);
        Assert.Equal("var x = 1;\nvar x = 2;", await File.ReadAllTextAsync(file));
    }

    [Fact]
    public async Task ExecuteAsync_MissingFile_ReturnsErrorMessage()
    {
        var tool = new ApplyPatchTool(TempDirectory);

        var result = await tool.ExecuteAsync(Args("""{"path":"missing.cs","find":"a","replace":"b"}"""));

        Assert.Contains("File non trovato", result);
    }
}
