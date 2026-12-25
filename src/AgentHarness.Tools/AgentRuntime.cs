using AgentHarness.Core;

namespace AgentHarness.Tools;

public sealed class AgentRuntime(IModelProvider modelProvider, ToolRegistry toolRegistry)
{
    public async Task<AgentRunResult> RunAsync(
        string userPrompt,
        CancellationToken cancellationToken = default,
        int maxIterations = 10)
    {
        var messages = new List<ChatMessage> { new(ChatRoles.User, userPrompt) };
        var tools = toolRegistry.GetTools();
        var executor = new ToolExecutor(toolRegistry);

        for (var iteration = 1; iteration <= maxIterations; iteration++)
        {
            var response = await modelProvider.ChatAsync(messages, tools, cancellationToken);

            if (response.ToolCalls.Count == 0)
            {
                return new AgentRunResult(response.Content, iteration, messages);
            }

            messages.Add(new ChatMessage(ChatRoles.Assistant, response.Content)
            {
                ToolCalls = response.ToolCalls
            });

            foreach (var call in response.ToolCalls)
            {
                var result = await executor.ExecuteAsync(call, cancellationToken);
                messages.Add(new ChatMessage(ChatRoles.Tool, result));
            }
        }

        throw new AgentRuntimeException($"Superato il limite di {maxIterations} iterazioni senza una risposta finale.");
    }
}
