using System.Text.Json;
using AgentHarness.Core;

namespace AgentHarness.Tools;

public sealed class ListDirectoryTool(string baseDirectory) : WorkspaceTool(baseDirectory)
{
    public override ToolDefinition Definition { get; } = new(
        Name: "list_directory",
        Description: "Elenca il contenuto di una directory (file e sottodirectory). Se 'path' omesso, elenca il workspace.",
        ArgumentsJsonSchema: """
            {
              "type": "object",
              "properties": {
                "path": { "type": "string", "description": "Directory da elencare, relativa al workspace o assoluta" }
              }
            }
            """);

    public override Task<string> ExecuteAsync(JsonElement arguments, CancellationToken cancellationToken = default) =>
        Task.FromResult(Execute(arguments));

    private string Execute(JsonElement arguments)
    {
        var path = arguments.TryGetProperty("path", out var pathElement) ? pathElement.GetString() : null;
        var fullPath = string.IsNullOrEmpty(path) ? BaseDirectory : ResolvePath(path);

        if (!Directory.Exists(fullPath))
        {
            return $"Directory non trovata: {path}";
        }

        var entries = Directory.GetFileSystemEntries(fullPath)
            .Select(entry => Directory.Exists(entry)
                ? $"[DIR]  {Path.GetFileName(entry)}/"
                : $"[FILE] {Path.GetFileName(entry)}")
            .OrderBy(entry => entry)
            .ToList();

        return entries.Count == 0
            ? "Directory vuota."
            : string.Join(Environment.NewLine, entries);
    }
}
