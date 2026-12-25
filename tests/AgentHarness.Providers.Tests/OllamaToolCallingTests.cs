using System.Text.Json;
using AgentHarness.Core;
using Microsoft.Extensions.Logging.Abstractions;

namespace AgentHarness.Providers.Tests;

public sealed class OllamaToolCallingTests
{
    private static readonly ToolDefinition ReadFileDefinition = new(
        "read_file",
        "Legge il contenuto di un file di testo.",
        """{"type":"object","properties":{"path":{"type":"string"}},"required":["path"]}""");

    [Fact]
    public async Task ChatAsync_WithTools_SendsToolsArrayInPayload()
    {
        var handler = new FakeHttpMessageHandler(_ => FakeHttpMessageHandler.Json(
            """{"message":{"role":"assistant","content":"ok"},"done":true}"""));
        var provider = CreateProvider(handler);

        await provider.ChatAsync(
            [new ChatMessage(ChatRoles.User, "leggi README.md")],
            [ReadFileDefinition]);

        Assert.NotNull(handler.LastRequestBody);
        using var document = JsonDocument.Parse(handler.LastRequestBody);
        var tools = document.RootElement.GetProperty("tools");
        Assert.Equal(1, tools.GetArrayLength());

        var tool = tools[0];
        Assert.Equal("function", tool.GetProperty("type").GetString());
        var function = tool.GetProperty("function");
        Assert.Equal("read_file", function.GetProperty("name").GetString());
        Assert.Equal("Legge il contenuto di un file di testo.", function.GetProperty("description").GetString());
        Assert.Equal("object", function.GetProperty("parameters").GetProperty("type").GetString());
        Assert.Equal("path", function.GetProperty("parameters").GetProperty("required")[0].GetString());
    }

    [Fact]
    public async Task ChatAsync_ResponseWithToolCalls_ParsesToolCalls()
    {
        var handler = new FakeHttpMessageHandler(_ => FakeHttpMessageHandler.Json(
            """{"message":{"role":"assistant","content":"","tool_calls":[{"function":{"name":"read_file","arguments":{"path":"README.md"}}}]},"done":true,"prompt_eval_count":50,"eval_count":12}"""));
        var provider = CreateProvider(handler);

        var response = await provider.ChatAsync(
            [new ChatMessage(ChatRoles.User, "leggi README.md")],
            [ReadFileDefinition]);

        var call = Assert.Single(response.ToolCalls);
        Assert.Equal("read_file", call.Name);
        Assert.Equal("README.md", call.Arguments.GetProperty("path").GetString());
        Assert.Equal(50, response.PromptTokens);
        Assert.Equal(12, response.CompletionTokens);
    }

    private static OllamaModelProvider CreateProvider(FakeHttpMessageHandler handler)
    {
        var httpClient = new HttpClient(handler) { BaseAddress = new Uri("http://localhost:11434/") };
        return new OllamaModelProvider(httpClient, new OllamaOptions { Model = "llama3.2" }, NullLogger<OllamaModelProvider>.Instance);
    }
}
