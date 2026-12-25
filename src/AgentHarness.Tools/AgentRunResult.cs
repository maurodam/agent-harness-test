using AgentHarness.Core;

namespace AgentHarness.Tools;

public sealed record AgentRunResult(
    string Content,
    int Iterations,
    IReadOnlyList<ChatMessage> Messages);
