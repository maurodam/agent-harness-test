namespace AgentHarness.Core;

public sealed record ChatResponse(string Content, int? PromptTokens, int? CompletionTokens);
