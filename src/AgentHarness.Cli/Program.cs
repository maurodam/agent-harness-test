using AgentHarness.Core;
using AgentHarness.Providers;
using AgentHarness.Tools;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

var toolsMode = args.Contains("--tools");
var promptArgs = args.Where(arg => arg != "--tools").ToArray();

var host = Environment.GetEnvironmentVariable("OLLAMA_HOST") ?? "http://localhost:11434/";
var model = Environment.GetEnvironmentVariable("OLLAMA_MODEL") ?? "llama3.2";
var maxIterations = int.TryParse(Environment.GetEnvironmentVariable("AGENT_MAX_ITERATIONS"), out var parsedMaxIterations)
    ? parsedMaxIterations
    : 10;

var prompt = promptArgs.Length > 0 ? string.Join(' ', promptArgs) : ReadPromptFromConsole();
if (string.IsNullOrWhiteSpace(prompt))
{
    Console.Error.WriteLine("Usage: dotnet run --project src/AgentHarness.Cli -- [--tools] \"il tuo prompt\"");
    return 1;
}

var logLevel = Enum.TryParse<LogLevel>(Environment.GetEnvironmentVariable("LOG_LEVEL"), ignoreCase: true, out var parsedLogLevel)
    ? parsedLogLevel
    : LogLevel.Information;

var services = new ServiceCollection();
services.AddLogging(builder =>
{
    builder.SetMinimumLevel(logLevel);
    builder.AddSimpleConsole(options => options.SingleLine = true);
});
services.AddSingleton(new OllamaOptions { Model = model });
services.AddHttpClient<IModelProvider, OllamaModelProvider>(client =>
{
    client.BaseAddress = new Uri(host);
    client.Timeout = TimeSpan.FromSeconds(120);
});

using var serviceProvider = services.BuildServiceProvider();
var modelProvider = serviceProvider.GetRequiredService<IModelProvider>();
var logger = serviceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("AgentHarness.Cli");

logger.LogInformation(
    "Provider Ollama | Host: {Host} | Model: {Model} | Tools: {Tools}",
    host, model, toolsMode ? "abilitati" : "disabilitati");

try
{
    if (toolsMode)
    {
        return await RunWithToolsAsync(modelProvider, prompt);
    }

    var response = await modelProvider.ChatAsync([new ChatMessage(ChatRoles.User, prompt)]);

    Console.WriteLine(response.Content);
    Console.WriteLine();
    Console.WriteLine($"[usage] prompt_tokens={FormatTokenCount(response.PromptTokens)} completion_tokens={FormatTokenCount(response.CompletionTokens)}");
    return 0;
}
catch (ModelProviderException ex)
{
    Console.Error.WriteLine($"Errore del provider: {ex.Message}");
    return 2;
}
catch (AgentRuntimeException ex)
{
    Console.Error.WriteLine($"Errore del runtime: {ex.Message}");
    return 5;
}
catch (HttpRequestException ex)
{
    Console.Error.WriteLine($"Errore di rete verso {host}: {ex.Message}. Verifica che Ollama sia in esecuzione.");
    return 3;
}
catch (OperationCanceledException)
{
    Console.Error.WriteLine("Operazione annullata o in timeout.");
    return 4;
}

async Task<int> RunWithToolsAsync(IModelProvider provider, string userPrompt)
{
    var baseDirectory = Directory.GetCurrentDirectory();
    var registry = new ToolRegistry();
    foreach (var tool in new ITool[]
             {
                 new ReadFileTool(baseDirectory),
                 new ListDirectoryTool(baseDirectory),
                 new SearchFilesTool(baseDirectory),
                 new WriteFileTool(baseDirectory),
                 new ApplyPatchTool(baseDirectory)
             })
    {
        registry.Register(tool);
    }

    var runtime = new AgentRuntime(provider, registry);

    logger.LogInformation("Tool registrati: {Tools}", string.Join(", ", registry.GetTools().Select(tool => tool.Name)));

    var result = await runtime.RunAsync(userPrompt, maxIterations: maxIterations);

    foreach (var message in result.Messages)
    {
        if (message.Role == ChatRoles.Assistant && message.ToolCalls is { Count: > 0 })
        {
            foreach (var call in message.ToolCalls)
            {
                Console.WriteLine($"[tool-call] {call.Name} {call.Arguments.GetRawText()}");
            }
        }
        else if (message.Role == ChatRoles.Tool)
        {
            Console.WriteLine($"[tool-result] {message.Content}");
        }
    }

    Console.WriteLine();
    Console.WriteLine(result.Content);
    Console.WriteLine();
    Console.WriteLine($"[loop] iterazioni={result.Iterations}");
    return 0;
}

static string FormatTokenCount(int? value) => value?.ToString() ?? "n/d";

static string ReadPromptFromConsole()
{
    if (Console.IsInputRedirected)
    {
        return Console.In.ReadToEnd();
    }

    Console.Write("Prompt: ");
    return Console.ReadLine() ?? string.Empty;
}
