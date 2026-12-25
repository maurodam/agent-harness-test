using System.Text.Json;

namespace AgentHarness.Core;

public sealed record ToolCall(string Name, JsonElement Arguments);
