using AgentHarness.Tools;

namespace AgentHarness.Tools.Tests;

public sealed class ToolRegistryTests
{
    [Fact]
    public void Register_ThenGetTools_ReturnsDefinitions()
    {
        var registry = new ToolRegistry();
        registry.Register(new ReadFileTool(Directory.GetCurrentDirectory()));

        var tools = registry.GetTools();

        var definition = Assert.Single(tools);
        Assert.Equal("read_file", definition.Name);
        Assert.False(string.IsNullOrWhiteSpace(definition.Description));
        Assert.Contains("\"path\"", definition.ArgumentsJsonSchema);
    }

    [Fact]
    public void GetTool_UnknownName_ReturnsNull()
    {
        var registry = new ToolRegistry();

        Assert.Null(registry.GetTool("does_not_exist"));
    }

    [Fact]
    public void GetTool_IsCaseInsensitive()
    {
        var registry = new ToolRegistry();
        registry.Register(new ReadFileTool(Directory.GetCurrentDirectory()));

        Assert.NotNull(registry.GetTool("READ_FILE"));
    }
}
