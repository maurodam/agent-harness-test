using System.Text.Json;
using AgentHarness.Core;
using AgentHarness.Tools;

namespace AgentHarness.Tools.Tests;

public sealed class AgentRuntimeTests : IDisposable
{
    private readonly string _tempDirectory = Directory.CreateTempSubdirectory("agent-harness-runtime-tests-").FullName;

    [Fact]
    public async Task RunAsync_NoToolCalls_ReturnsImmediately()
    {
        var provider = new FakeModelProvider(new ChatResponse("Risposta finale", 10, 5));
        var runtime = new AgentRuntime(provider, new ToolRegistry());

        var result = await runtime.RunAsync("ciao");

        Assert.Equal("Risposta finale", result.Content);
        Assert.Equal(1, result.Iterations);
        Assert.Single(provider.ReceivedMessages);
    }

    [Fact]
    public async Task RunAsync_ToolCallThenFinalAnswer_LoopsAndFeedsToolResultBack()
    {
        await File.WriteAllTextAsync(Path.Combine(_tempDirectory, "note.txt"), "contenuto file");
        var registry = new ToolRegistry();
        registry.Register(new ReadFileTool(_tempDirectory));

        var provider = new FakeModelProvider(
            new ChatResponse("", 20, 5) { ToolCalls = [new ToolCall("read_file", Args("""{"path":"note.txt"}"""))] },
            new ChatResponse("Il file contiene: contenuto file", 30, 10));
        var runtime = new AgentRuntime(provider, registry);

        var result = await runtime.RunAsync("leggi note.txt");

        Assert.Equal("Il file contiene: contenuto file", result.Content);
        Assert.Equal(2, result.Iterations);
        Assert.Equal(2, provider.ReceivedMessages.Count);

        var secondCallMessages = provider.ReceivedMessages[1];
        Assert.Equal(3, secondCallMessages.Count);
        Assert.Equal(ChatRoles.User, secondCallMessages[0].Role);
        Assert.Equal(ChatRoles.Assistant, secondCallMessages[1].Role);
        Assert.Equal("read_file", Assert.Single(secondCallMessages[1].ToolCalls!).Name);
        Assert.Equal(ChatRoles.Tool, secondCallMessages[2].Role);
        Assert.Equal("contenuto file", secondCallMessages[2].Content);
    }

    [Fact]
    public async Task RunAsync_ExceedsMaxIterations_ThrowsAgentRuntimeException()
    {
        var provider = new FakeModelProvider(
            ToolCallResponse(), ToolCallResponse(), ToolCallResponse());
        var registry = new ToolRegistry();
        registry.Register(new ReadFileTool(_tempDirectory));
        var runtime = new AgentRuntime(provider, registry);

        await Assert.ThrowsAsync<AgentRuntimeException>(() => runtime.RunAsync("loop", maxIterations: 2));
        Assert.Equal(2, provider.ReceivedMessages.Count);
    }

    public void Dispose() => Directory.Delete(_tempDirectory, recursive: true);

    private static ChatResponse ToolCallResponse() =>
        new("", 20, 5) { ToolCalls = [new ToolCall("read_file", Args("""{"path":"note.txt"}"""))] };

    private static JsonElement Args(string json) =>
        JsonDocument.Parse(json).RootElement.Clone();

    private sealed class FakeModelProvider(params ChatResponse[] responses) : IModelProvider
    {
        private readonly Queue<ChatResponse> _responses = new(responses);

        public List<IReadOnlyList<ChatMessage>> ReceivedMessages { get; } = [];

        public Task<ChatResponse> ChatAsync(
            IReadOnlyList<ChatMessage> messages,
            IReadOnlyList<ToolDefinition>? tools = null,
            CancellationToken cancellationToken = default)
        {
            ReceivedMessages.Add(messages.ToList());
            return Task.FromResult(_responses.Dequeue());
        }
    }
}
