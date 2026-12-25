using System.Net;
using System.Text.Json;
using AgentHarness.Core;
using Microsoft.Extensions.Logging.Abstractions;

namespace AgentHarness.Providers.Tests;

public sealed class OllamaModelProviderTests
{
    [Fact]
    public async Task ChatAsync_SendsExpectedPayload_AndParsesResponse()
    {
        var handler = new FakeHttpMessageHandler(_ => FakeHttpMessageHandler.Json(
            """{"message":{"role":"assistant","content":"Il cielo è blu per il scattering Rayleigh."},"done":true,"prompt_eval_count":26,"eval_count":42}"""));
        var provider = CreateProvider(handler, model: "llama3.2");

        var response = await provider.ChatAsync([new ChatMessage(ChatRoles.User, "why is the sky blue?")]);

        Assert.Equal("Il cielo è blu per il scattering Rayleigh.", response.Content);
        Assert.Equal(26, response.PromptTokens);
        Assert.Equal(42, response.CompletionTokens);

        Assert.NotNull(handler.LastRequestBody);
        using var document = JsonDocument.Parse(handler.LastRequestBody);
        var root = document.RootElement;
        Assert.Equal("llama3.2", root.GetProperty("model").GetString());
        Assert.False(root.GetProperty("stream").GetBoolean());
        Assert.False(root.TryGetProperty("tools", out _));

        var messages = root.GetProperty("messages");
        Assert.Equal(1, messages.GetArrayLength());
        Assert.Equal("user", messages[0].GetProperty("role").GetString());
        Assert.Equal("why is the sky blue?", messages[0].GetProperty("content").GetString());

        Assert.Equal("http://localhost:11434/api/chat", handler.LastRequestUri?.ToString());
    }

    [Fact]
    public async Task ChatAsync_MultipleMessages_PreservesOrderAndRoles()
    {
        var handler = new FakeHttpMessageHandler(_ => FakeHttpMessageHandler.Json(
            """{"message":{"role":"assistant","content":"ok"},"done":true}"""));
        var provider = CreateProvider(handler);

        await provider.ChatAsync(
        [
            new ChatMessage(ChatRoles.System, "Rispondi in modo breve."),
            new ChatMessage(ChatRoles.User, "Salutami")
        ]);

        Assert.NotNull(handler.LastRequestBody);
        using var document = JsonDocument.Parse(handler.LastRequestBody);
        var messages = document.RootElement.GetProperty("messages");
        Assert.Equal(2, messages.GetArrayLength());
        Assert.Equal("system", messages[0].GetProperty("role").GetString());
        Assert.Equal("Rispondi in modo breve.", messages[0].GetProperty("content").GetString());
        Assert.Equal("user", messages[1].GetProperty("role").GetString());
    }

    [Fact]
    public async Task ChatAsync_NonSuccessStatus_ThrowsModelProviderException()
    {
        var handler = new FakeHttpMessageHandler(_ => FakeHttpMessageHandler.Json(
            """{"error":"model 'llama3.2' not found"}""", HttpStatusCode.NotFound));
        var provider = CreateProvider(handler);

        var exception = await Assert.ThrowsAsync<ModelProviderException>(
            () => provider.ChatAsync([new ChatMessage(ChatRoles.User, "ciao")]));

        Assert.Contains("404", exception.Message);
        Assert.Contains("not found", exception.Message);
    }

    private static OllamaModelProvider CreateProvider(FakeHttpMessageHandler handler, string model = "llama3.2")
    {
        var httpClient = new HttpClient(handler) { BaseAddress = new Uri("http://localhost:11434/") };
        return new OllamaModelProvider(httpClient, new OllamaOptions { Model = model }, NullLogger<OllamaModelProvider>.Instance);
    }
}
