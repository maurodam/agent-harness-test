using AgentHarness.Core;

namespace AgentHarness.Tools;

public sealed class ToolRegistry
{
    private readonly Dictionary<string, ITool> _tools = new(StringComparer.OrdinalIgnoreCase);

    public void Register(ITool tool) => _tools[tool.Definition.Name] = tool;

    public IReadOnlyList<ToolDefinition> GetTools() =>
        _tools.Values.Select(tool => tool.Definition).ToList();

    public ITool? GetTool(string name) =>
        _tools.TryGetValue(name, out var tool) ? tool : null;
}
