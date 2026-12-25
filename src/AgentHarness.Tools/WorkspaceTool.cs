using System.Text.Json;
using AgentHarness.Core;

namespace AgentHarness.Tools;

public abstract class WorkspaceTool(string baseDirectory) : ITool
{
    public abstract ToolDefinition Definition { get; }

    public abstract Task<string> ExecuteAsync(JsonElement arguments, CancellationToken cancellationToken = default);

    protected string BaseDirectory { get; } = baseDirectory;

    protected string ResolvePath(string path) =>
        Path.IsPathRooted(path) ? path : Path.Combine(BaseDirectory, path);
}
