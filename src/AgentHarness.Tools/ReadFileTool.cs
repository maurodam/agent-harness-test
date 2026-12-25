using System.Text.Json;
using AgentHarness.Core;

namespace AgentHarness.Tools;

public sealed class ReadFileTool(string baseDirectory) : ITool
{
    public ToolDefinition Definition { get; } = new(
        Name: "read_file",
        Description: "Legge il contenuto di un file di testo.",
        ArgumentsJsonSchema: """
            {
              "type": "object",
              "properties": {
                "path": { "type": "string", "description": "Percorso del file da leggere, relativo al workspace o assoluto" }
              },
              "required": ["path"]
            }
            """);

    public async Task<string> ExecuteAsync(JsonElement arguments, CancellationToken cancellationToken = default)
    {
        if (!arguments.TryGetProperty("path", out var pathElement) || pathElement.GetString() is not { Length: > 0 } path)
        {
            return "Error: argomento 'path' mancante o non valido.";
        }

        var fullPath = Path.IsPathRooted(path) ? path : Path.Combine(baseDirectory, path);

        if (!File.Exists(fullPath))
        {
            return $"File non trovato: {path}";
        }

        return await File.ReadAllTextAsync(fullPath, cancellationToken);
    }
}
