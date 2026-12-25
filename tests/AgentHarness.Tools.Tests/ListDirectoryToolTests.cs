using AgentHarness.Tools;

namespace AgentHarness.Tools.Tests;

public sealed class ListDirectoryToolTests : TempWorkspaceTestBase
{
    [Fact]
    public async Task ExecuteAsync_ListsFilesAndDirectories()
    {
        await File.WriteAllTextAsync(Path.Combine(TempDirectory, "a.txt"), "a");
        Directory.CreateDirectory(Path.Combine(TempDirectory, "sub"));
        var tool = new ListDirectoryTool(TempDirectory);

        var result = await tool.ExecuteAsync(Args("{}"));

        Assert.Contains("[FILE] a.txt", result);
        Assert.Contains("[DIR]  sub/", result);
    }

    [Fact]
    public async Task ExecuteAsync_PathArgument_ListsSpecifiedDirectory()
    {
        var sub = Directory.CreateDirectory(Path.Combine(TempDirectory, "sub"));
        await File.WriteAllTextAsync(Path.Combine(sub.FullName, "inside.txt"), "x");
        var tool = new ListDirectoryTool(TempDirectory);

        var result = await tool.ExecuteAsync(Args("""{"path":"sub"}"""));

        Assert.Contains("[FILE] inside.txt", result);
        Assert.DoesNotContain("a.txt", result);
    }

    [Fact]
    public async Task ExecuteAsync_MissingDirectory_ReturnsErrorMessage()
    {
        var tool = new ListDirectoryTool(TempDirectory);

        var result = await tool.ExecuteAsync(Args("""{"path":"inesistente"}"""));

        Assert.Contains("Directory non trovata", result);
    }
}
