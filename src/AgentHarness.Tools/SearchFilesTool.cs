using System.Text.Json;
using System.Text.RegularExpressions;
using AgentHarness.Core;

namespace AgentHarness.Tools;

public sealed class SearchFilesTool(string baseDirectory) : WorkspaceTool(baseDirectory)
{
    private const int MaxResults = 50;

    private static readonly HashSet<string> IgnoredDirectories = new(StringComparer.OrdinalIgnoreCase)
    {
        "bin", "obj", "node_modules"
    };

    public override ToolDefinition Definition { get; } = new(
        Name: "search_files",
        Description: "Cerca file per nome con pattern wildcard (es. *.cs). Ricerca ricorsiva nel workspace.",
        ArgumentsJsonSchema: """
            {
              "type": "object",
              "properties": {
                "pattern": { "type": "string", "description": "Pattern wildcard sul nome file, es. *.cs" },
                "path": { "type": "string", "description": "Directory di ricerca (default: workspace)" }
              },
              "required": ["pattern"]
            }
            """);

    public override Task<string> ExecuteAsync(JsonElement arguments, CancellationToken cancellationToken = default) =>
        Task.FromResult(Execute(arguments));

    private string Execute(JsonElement arguments)
    {
        if (!arguments.TryGetProperty("pattern", out var patternElement) || patternElement.GetString() is not { Length: > 0 } pattern)
        {
            return "Error: argomento 'pattern' mancante o non valido.";
        }

        var path = arguments.TryGetProperty("path", out var pathElement) ? pathElement.GetString() : null;
        var root = string.IsNullOrEmpty(path) ? BaseDirectory : ResolvePath(path);

        if (!Directory.Exists(root))
        {
            return $"Directory non trovata: {path}";
        }

        var regex = new Regex(
            "^" + Regex.Escape(pattern).Replace("\\*", ".*").Replace("\\?", ".") + "$",
            RegexOptions.IgnoreCase);

        var results = new List<string>();
        foreach (var file in EnumerateFiles(root))
        {
            if (!regex.IsMatch(Path.GetFileName(file)))
            {
                continue;
            }

            results.Add(Path.GetRelativePath(BaseDirectory, file));
            if (results.Count >= MaxResults)
            {
                return $"Risultati limitati a {MaxResults}:\n" + string.Join(Environment.NewLine, results);
            }
        }

        return results.Count == 0
            ? $"Nessun file trovato con pattern '{pattern}'."
            : string.Join(Environment.NewLine, results.OrderBy(r => r));
    }

    private IEnumerable<string> EnumerateFiles(string directory)
    {
        foreach (var file in Directory.GetFiles(directory))
        {
            yield return file;
        }

        foreach (var subDirectory in Directory.GetDirectories(directory))
        {
            var name = Path.GetFileName(subDirectory);
            if (name.StartsWith('.') || IgnoredDirectories.Contains(name))
            {
                continue;
            }

            foreach (var file in EnumerateFiles(subDirectory))
            {
                yield return file;
            }
        }
    }
}
