using System.Text.Json;
using AgentHarness.Core;

namespace AgentHarness.Tools;

public interface ITool
{
    ToolDefinition Definition { get; }

    Task<string> ExecuteAsync(JsonElement arguments, CancellationToken cancellationToken = default);
}
