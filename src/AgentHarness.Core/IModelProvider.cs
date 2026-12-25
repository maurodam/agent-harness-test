namespace AgentHarness.Core;

public interface IModelProvider
{
    Task<ChatResponse> ChatAsync(
        IReadOnlyList<ChatMessage> messages,
        IReadOnlyList<ToolDefinition>? tools = null,
        CancellationToken cancellationToken = default);
}
