using System.Text;
using System.Text.Json;
using AgentHarness.Core;

namespace AgentHarness.Tools;

public sealed class WriteFileTool(string baseDirectory) : WorkspaceTool(baseDirectory)
{
    public override ToolDefinition Definition { get; } = new(
        Name: "write_file",
        Description: "Scrive il contenuto di un file di testo, creandolo o sovrascrivendolo.",
        ArgumentsJsonSchema: """
            {
              "type": "object",
              "properties": {
                "path": { "type": "string", "description": "Percorso del file da scrivere, relativo al workspace o assoluto" },
                "content": { "type": "string", "description": "Contenuto completo da scrivere" }
              },
              "required": ["path", "content"]
            }
            """);

    public override async Task<string> ExecuteAsync(JsonElement arguments, CancellationToken cancellationToken = default)
    {
        if (!arguments.TryGetProperty("path", out var pathElement) || pathElement.GetString() is not { Length: > 0 } path)
        {
            return "Error: argomento 'path' mancante o non valido.";
        }

        if (!arguments.TryGetProperty("content", out var contentElement))
        {
            return "Error: argomento 'content' mancante.";
        }

        var content = contentElement.GetString() ?? string.Empty;
        var fullPath = ResolvePath(path);

        var parentDirectory = Path.GetDirectoryName(fullPath);
        if (!string.IsNullOrEmpty(parentDirectory))
        {
            Directory.CreateDirectory(parentDirectory);
        }

        await File.WriteAllTextAsync(fullPath, content, cancellationToken);

        return $"File scritto: {path} ({Encoding.UTF8.GetByteCount(content)} byte)";
    }
}
