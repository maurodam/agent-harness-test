namespace AgentHarness.Core;

public sealed record ChatMessage(string Role, string Content)
{
    public IReadOnlyList<ToolCall>? ToolCalls { get; init; }
}
