using AgentHarness.Tools;

namespace AgentHarness.Tools.Tests;

public sealed class WriteFileToolTests : TempWorkspaceTestBase
{
    [Fact]
    public async Task ExecuteAsync_WritesNewFileWithContent()
    {
        var tool = new WriteFileTool(TempDirectory);

        var result = await tool.ExecuteAsync(Args("""{"path":"note.txt","content":"ciao"}"""));

        Assert.Contains("File scritto", result);
        Assert.Equal("ciao", await File.ReadAllTextAsync(Path.Combine(TempDirectory, "note.txt")));
    }

    [Fact]
    public async Task ExecuteAsync_CreatesParentDirectories()
    {
        var tool = new WriteFileTool(TempDirectory);

        await tool.ExecuteAsync(Args("""{"path":"sub/dir/note.txt","content":"x"}"""));

        Assert.True(File.Exists(Path.Combine(TempDirectory, "sub", "dir", "note.txt")));
    }

    [Fact]
    public async Task ExecuteAsync_MissingContent_ReturnsErrorMessage()
    {
        var tool = new WriteFileTool(TempDirectory);

        var result = await tool.ExecuteAsync(Args("""{"path":"note.txt"}"""));

        Assert.Contains("content", result);
        Assert.False(File.Exists(Path.Combine(TempDirectory, "note.txt")));
    }
}
