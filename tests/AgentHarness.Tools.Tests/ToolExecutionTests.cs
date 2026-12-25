using System.Text.Json;
using AgentHarness.Core;
using AgentHarness.Tools;

namespace AgentHarness.Tools.Tests;

public sealed class ToolExecutionTests : IDisposable
{
    private readonly string _tempDirectory = Directory.CreateTempSubdirectory("agent-harness-tools-tests-").FullName;

    [Fact]
    public async Task ReadFileTool_ExistingFile_ReturnsContent()
    {
        await File.WriteAllTextAsync(Path.Combine(_tempDirectory, "note.txt"), "contenuto di prova");
        var tool = new ReadFileTool(_tempDirectory);

        var result = await tool.ExecuteAsync(Args("""{"path":"note.txt"}"""));

        Assert.Equal("contenuto di prova", result);
    }

    [Fact]
    public async Task ReadFileTool_MissingFile_ReturnsErrorMessage()
    {
        var tool = new ReadFileTool(_tempDirectory);

        var result = await tool.ExecuteAsync(Args("""{"path":"inesistente.txt"}"""));

        Assert.Contains("File non trovato", result);
    }

    [Fact]
    public async Task ReadFileTool_MissingPathArgument_ReturnsErrorMessage()
    {
        var tool = new ReadFileTool(_tempDirectory);

        var result = await tool.ExecuteAsync(Args("""{}"""));

        Assert.Contains("path", result);
    }

    [Fact]
    public async Task ToolExecutor_RegisteredTool_ExecutesAndReturnsResult()
    {
        await File.WriteAllTextAsync(Path.Combine(_tempDirectory, "note.txt"), "ciao dal tool");
        var registry = new ToolRegistry();
        registry.Register(new ReadFileTool(_tempDirectory));
        var executor = new ToolExecutor(registry);

        var result = await executor.ExecuteAsync(new ToolCall("read_file", Args("""{"path":"note.txt"}""")));

        Assert.Equal("ciao dal tool", result);
    }

    [Fact]
    public async Task ToolExecutor_UnknownTool_ReturnsErrorMessage()
    {
        var executor = new ToolExecutor(new ToolRegistry());

        var result = await executor.ExecuteAsync(new ToolCall("unknown_tool", Args("{}")));

        Assert.Contains("unknown_tool", result);
        Assert.Contains("non registrato", result);
    }

    public void Dispose()
    {
        Directory.Delete(_tempDirectory, recursive: true);
    }

    private static JsonElement Args(string json) =>
        JsonDocument.Parse(json).RootElement.Clone();
}
