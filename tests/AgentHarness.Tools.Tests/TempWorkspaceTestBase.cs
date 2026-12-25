using System.Text.Json;

namespace AgentHarness.Tools.Tests;

public abstract class TempWorkspaceTestBase : IDisposable
{
    protected readonly string TempDirectory = Directory.CreateTempSubdirectory("agent-harness-tools-tests-").FullName;

    public void Dispose() => Directory.Delete(TempDirectory, recursive: true);

    protected static JsonElement Args(string json) =>
        JsonDocument.Parse(json).RootElement.Clone();
}
