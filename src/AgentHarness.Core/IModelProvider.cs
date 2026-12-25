namespace AgentHarness.Core;

public interface IModelProvider
{
    Task<ChatResponse> ChatAsync(IReadOnlyList<ChatMessage> messages, CancellationToken cancellationToken = default);
}
