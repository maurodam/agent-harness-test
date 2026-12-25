using AgentHarness.Tools;

namespace AgentHarness.Tools.Tests;

public sealed class SearchFilesToolTests : TempWorkspaceTestBase
{
    [Fact]
    public async Task ExecuteAsync_WildcardPattern_FindsFilesRecursively()
    {
        await File.WriteAllTextAsync(Path.Combine(TempDirectory, "a.txt"), "a");
        await File.WriteAllTextAsync(Path.Combine(TempDirectory, "b.md"), "b");
        var sub = Directory.CreateDirectory(Path.Combine(TempDirectory, "sub"));
        await File.WriteAllTextAsync(Path.Combine(sub.FullName, "c.txt"), "c");
        var tool = new SearchFilesTool(TempDirectory);

        var result = await tool.ExecuteAsync(Args("""{"pattern":"*.txt"}"""));

        Assert.Contains("a.txt", result);
        Assert.Contains(Path.Combine("sub", "c.txt"), result);
        Assert.DoesNotContain("b.md", result);
    }

    [Fact]
    public async Task ExecuteAsync_SkipsHiddenAndBuildDirectories()
    {
        var hidden = Directory.CreateDirectory(Path.Combine(TempDirectory, ".git"));
        await File.WriteAllTextAsync(Path.Combine(hidden.FullName, "hidden.txt"), "x");
        var bin = Directory.CreateDirectory(Path.Combine(TempDirectory, "bin"));
        await File.WriteAllTextAsync(Path.Combine(bin.FullName, "bin.txt"), "x");
        await File.WriteAllTextAsync(Path.Combine(TempDirectory, "visible.txt"), "v");
        var tool = new SearchFilesTool(TempDirectory);

        var result = await tool.ExecuteAsync(Args("""{"pattern":"*.txt"}"""));

        Assert.Contains("visible.txt", result);
        Assert.DoesNotContain("hidden.txt", result);
        Assert.DoesNotContain("bin.txt", result);
    }

    [Fact]
    public async Task ExecuteAsync_NoMatch_ReturnsNotFoundMessage()
    {
        var tool = new SearchFilesTool(TempDirectory);

        var result = await tool.ExecuteAsync(Args("""{"pattern":"*.xyz"}"""));

        Assert.Contains("Nessun file trovato", result);
    }
}
