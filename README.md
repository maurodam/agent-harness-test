# AgentHarness

Agent Harness proprietario **didattico** in C# / .NET 10 per comprendere i meccanismi interni di strumenti come Claude Code e Codex: agent loop, tool calling, permessi, context management, osservabilità e orchestrazione multi-agent.

L'obiettivo è implementare il runtime dell'agente direttamente, senza delegare l'esecuzione a framework agentici (Semantic Kernel, LangChain, LangGraph, Microsoft Agent Framework ed equivalents).

## Stack

- .NET 10 LTS, Console Application
- Dependency Injection nativa di .NET (`Microsoft.Extensions.*`)
- `HttpClient` per la comunicazione con le API dei modelli
- `System.Text.Json` per la serializzazione
- `Microsoft.Extensions.Logging`
- xUnit per i test

## Struttura della solution

```text
AgentHarness/
├── src/
│   ├── AgentHarness.Cli/        # Entry point: parsing args, DI, logging console
│   ├── AgentHarness.Core/       # Astrazioni provider-agnostic (messaggi, IModelProvider, errori)
│   ├── AgentHarness.Providers/  # Provider HTTP concreti (inizialmente Ollama)
│   └── AgentHarness.Tools/      # (Laboratorio 2+) Tool registry ed executor
├── tests/
│   ├── AgentHarness.Core.Tests/
│   └── AgentHarness.Providers.Tests/
│   └── AgentHarness.Tools.Tests/    # (Laboratorio 2+)
├── playground/                  # Request di esempio per isolate API
├── docs/                        # Diagrammi Mermaid ed esempi di esecuzione per laboratorio
└── AgentHarness.sln
```

## Roadmap dei laboratori

1. **Comunicazione con il modello** ✅ (vedi `docs/lab01.md`)
2. **Tool calling** ✅ (`ToolRegistry` + `ReadFileTool`, vedi `docs/lab02.md`)
3. **Agent loop** ✅ (iterazioni multiple fino al completamento, vedi `docs/lab03.md`)
4. **Strumenti di sviluppo** ✅ (read/list/search/write/patch file, vedi `docs/lab04.md`)
5. Permessi e sicurezza (workspace restrict, approvazioni umane, protezioni)
6. Contesto e persistenza (`ContextManager`, `StateManager`)
7. Osservabilità (logging strutturato JSONL, metriche, costi)
8. Orchestrazione multi-agent (Architect, Coding, Testing, Review)
9. Evaluation (task ripetibili, qualità, token, iterazioni)
10. Confronto con Claude Code e Codex

Ogni laboratorio segue lo stesso percorso: problema → funzionamento tecnico → implementazione → test → esecuzione → risultati osservabili → esercizio proposta.

## Laboratorio 1 — Comunicazione con il modello

Una CLI che invia un messaggio a un LLM tramite `IModelProvider` e stampa risposta e usage token. Provider reale iniziale: **Ollama** (locale, senza API key).

### Prerequisiti

- .NET 10 SDK
- [Ollama](https://ollama.com) in esecuzione e un modello scaricato:

  ```bash
  ollama serve
  ollama pull llama3.2
  ```

### Configurazione (variabili d'ambiente, nessun segreto nel codice)

| Variabile      | Default                 | Descrizione                          |
| -------------- | ----------------------- | ------------------------------------ |
| `OLLAMA_HOST`  | `http://localhost:11434/` | Endpoint di Ollama                 |
| `OLLAMA_MODEL` | `llama3.2`              | Modello da usare                     |
| `LOG_LEVEL`    | `Information`           | `Debug` per vedere i payload JSON    |

### Esecuzione

```bash
dotnet restore
dotnet test AgentHarness.sln
dotnet run --project src/AgentHarness.Cli -- "why is the sky blue?"

# Per vedere il payload JSON inviato al modello:
LOG_LEVEL=Debug dotnet run --project src/AgentHarness.Cli -- "why is the sky blue?"
```

Dettagli di implementazione, diagrammi ed esempi di output: [docs/lab01.md](docs/lab01.md).

## Laboratorio 2 — Tool calling

`ToolRegistry`, `ToolExecutor` e strumento `ReadFileTool`: il modello può richiedere l'esecuzione di strumenti tramite `tool_calls` nativi.

```bash
dotnet test AgentHarness.sln
LOG_LEVEL=Debug dotnet run --project src/AgentHarness.Cli -- --tools "leggi README.md e resumilo"
```

Dettagli: [docs/lab02.md](docs/lab02.md).

## Laboratorio 3 — Agent loop

`AgentRuntime`: il modello può richiedere più operazioni consecutive; i risultati dei tool vengono ritrasmessi come messaggi `role: "tool"` fino alla risposta finale.

```bash
LOG_LEVEL=Debug dotnet run --project src/AgentHarness.Cli -- --tools "leggi README.md e resumilo"
AGENT_MAX_ITERATIONS=1 dotnet run --project src/AgentHarness.Cli -- --tools "leggi README.md"  # verifica del limite
```

Dettagli: [docs/lab03.md](docs/lab03.md).

## Laboratorio 4 — Strumenti di sviluppo

Cinque tool sul workspace: `read_file`, `list_directory`, `search_files` (wildcard), `write_file`, `apply_patch` (sostituzione esatta con occorrenza unica).

```bash
dotnet run --project src/AgentHarness.Cli -- --tools "elenca i file .cs e scrivi un file demo"
```

Dettagli: [docs/lab04.md](docs/lab04.md).
