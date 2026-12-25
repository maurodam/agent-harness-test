using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using AgentHarness.Core;
using Microsoft.Extensions.Logging;

namespace AgentHarness.Providers;

public sealed class OllamaModelProvider(
    HttpClient httpClient,
    OllamaOptions options,
    ILogger<OllamaModelProvider> logger) : IModelProvider
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public async Task<ChatResponse> ChatAsync(
        IReadOnlyList<ChatMessage> messages,
        IReadOnlyList<ToolDefinition>? tools = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(messages);

        var request = new OllamaChatRequest
        {
            Model = options.Model,
            Stream = false,
            Messages = messages.Select(ToOllamaMessage).ToList(),
            Tools = tools is { Count: > 0 }
                ? tools.Select(ToOllamaTool).ToList()
                : null
        };

        var payload = JsonSerializer.Serialize(request, SerializerOptions);
        logger.LogDebug("Ollama chat request payload: {Payload}", payload);

        using var content = new StringContent(payload, Encoding.UTF8, "application/json");
        using var response = await httpClient.PostAsync("api/chat", content, cancellationToken);
        var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            logger.LogError("Ollama chat request failed: {StatusCode}. Body: {Body}", response.StatusCode, responseBody);
            throw new ModelProviderException(
                $"Ollama request failed with status {(int)response.StatusCode} ({response.ReasonPhrase}): {responseBody}");
        }

        var chatResponse = JsonSerializer.Deserialize<OllamaChatResponse>(responseBody, SerializerOptions)
            ?? throw new ModelProviderException("Ollama returned an empty or invalid response body.");

        logger.LogDebug("Ollama chat response content: {Content}", chatResponse.Message?.Content);

        return new ChatResponse(
            chatResponse.Message?.Content ?? string.Empty,
            chatResponse.PromptEvalCount,
            chatResponse.EvalCount)
        {
            ToolCalls = chatResponse.Message?.ToolCalls?
                .Where(call => call.Function is not null)
                .Select(call => new ToolCall(call.Function!.Name, call.Function.Arguments))
                .ToList() ?? []
        };
    }

    private static OllamaMessageDto ToOllamaMessage(ChatMessage message) => new()
    {
        Role = message.Role,
        Content = message.Content,
        ToolCalls = message.ToolCalls?
            .Select(call => new OllamaToolCallDto
            {
                Function = new OllamaToolCallFunctionDto
                {
                    Name = call.Name,
                    Arguments = call.Arguments
                }
            })
            .ToList()
    };

    private static OllamaToolDto ToOllamaTool(ToolDefinition tool) => new()
    {
        Function = new OllamaToolFunctionDto
        {
            Name = tool.Name,
            Description = tool.Description,
            Parameters = JsonSerializer.Deserialize<JsonElement>(tool.ArgumentsJsonSchema, SerializerOptions)
        }
    };
}
