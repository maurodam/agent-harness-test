using AgentHarness.Core;

namespace AgentHarness.Tools;

public sealed class ToolExecutor(ToolRegistry registry)
{
    public async Task<string> ExecuteAsync(ToolCall call, CancellationToken cancellationToken = default)
    {
        var tool = registry.GetTool(call.Name);
        if (tool is null)
        {
            return $"Error: tool '{call.Name}' non registrato.";
        }

        try
        {
            return await tool.ExecuteAsync(call.Arguments, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return $"Error executing tool '{call.Name}': {ex.Message}";
        }
    }
}
