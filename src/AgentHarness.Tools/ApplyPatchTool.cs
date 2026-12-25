using System.Text.Json;
using AgentHarness.Core;

namespace AgentHarness.Tools;

public sealed class ApplyPatchTool(string baseDirectory) : WorkspaceTool(baseDirectory)
{
    public override ToolDefinition Definition { get; } = new(
        Name: "apply_patch",
        Description: "Modifica un file sostituendo un blocco di testo esatto con uno nuovo. Il blocco 'find' deve comparire esattamente una volta nel file.",
        ArgumentsJsonSchema: """
            {
              "type": "object",
              "properties": {
                "path": { "type": "string", "description": "Percorso del file da modificare" },
                "find": { "type": "string", "description": "Blocco di testo esatto da sostituire (deve occorrere una sola volta)" },
                "replace": { "type": "string", "description": "Nuovo blocco di testo" }
              },
              "required": ["path", "find", "replace"]
            }
            """);

    public override async Task<string> ExecuteAsync(JsonElement arguments, CancellationToken cancellationToken = default)
    {
        if (!arguments.TryGetProperty("path", out var pathElement) || pathElement.GetString() is not { Length: > 0 } path)
        {
            return "Error: argomento 'path' mancante o non valido.";
        }

        if (!arguments.TryGetProperty("find", out var findElement) || findElement.GetString() is not { Length: > 0 } find)
        {
            return "Error: argomento 'find' mancante o vuoto.";
        }

        var replace = arguments.TryGetProperty("replace", out var replaceElement)
            ? replaceElement.GetString() ?? string.Empty
            : null;
        if (replace is null)
        {
            return "Error: argomento 'replace' mancante.";
        }

        var fullPath = ResolvePath(path);
        if (!File.Exists(fullPath))
        {
            return $"File non trovato: {path}";
        }

        var content = await File.ReadAllTextAsync(fullPath, cancellationToken);
        var occurrences = CountOccurrences(content, find);

        if (occurrences == 0)
        {
            return $"Pattern non trovato nel file: {path}";
        }

        if (occurrences > 1)
        {
            return $"Pattern ambiguo: {occurrences} occorrenze in {path}. Rendi 'find' più specifico.";
        }

        await File.WriteAllTextAsync(fullPath, content.Replace(find, replace, StringComparison.Ordinal), cancellationToken);
        return $"Patch applicata a {path}";
    }

    private static int CountOccurrences(string text, string value)
    {
        var count = 0;
        var index = 0;
        while ((index = text.IndexOf(value, index, StringComparison.Ordinal)) >= 0)
        {
            count++;
            index += value.Length;
        }

        return count;
    }
}
