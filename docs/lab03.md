# Laboratorio 3 — Agent loop

## 1. Problema

Nel Laboratorio 2 il modello faceva **un solo turno** di tool calling: il risultato dello strumento restava fermo nella CLI. L'**agent loop** è il ciclo che consente al modello di richiedere più operazioni consecutive fino a produrre una risposta finale:

```text
modello → tool_calls → esegui strumenti → invia risultati come messaggi role:"tool" → modello → ... → risposta finale
```

## 2. Funzionamento tecnico

Due dettagli di protocollo decisivi:

1. **Ritrasmettere il messaggio `assistant` con le `tool_calls` originali**: Ollama lo richiede per correlare i risultati alle chiamate. Per questo `ChatMessage` guadagna una proprietà opzionale `ToolCalls` e il provider implementa il mapping inverso (Core → DTO Ollama).
2. **I risultati degli strumenti diventano messaggi `role: "tool"`** con `content` = output dello strumento (o stringa di errore).

Il ciclo termina quando una response non contiene `tool_calls`, oppure quando si supera `maxIterations` (default 10, configurabile con `AGENT_MAX_ITERATIONS`).

## 3. Diagramma di sequenza

```mermaid
sequenceDiagram
    participant CLI as AgentRuntime
    participant P as IModelProvider
    participant E as ToolExecutor
    participant M as Model (Ollama)
    CLI->>P: ChatAsync([user], tools)
    P->>M: POST /api/chat
    M-->>P: tool_calls: read_file
    P-->>CLI: ChatResponse.ToolCalls
    CLI->>E: ExecuteAsync(read_file)
    E-->>CLI: contenuto file
    CLI->>P: ChatAsync([user, assistant(tool_calls), tool(result)], tools)
    P->>M: POST /api/chat ( cronologia completa )
    M-->>P: content: risposta finale (nessun tool_call)
    P-->>CLI: AgentRunResult(Content, Iterations=2, Messages)
```

## 4. Implementazione

### Tools

- `AgentRuntime.RunAsync(userPrompt, ct, maxIterations)`: costruisce la cronologia, invoca il modello, esegue i tool e ritrasmette tutto; termina con risposta finale o `AgentRuntimeException` al superamento del limite.
- `AgentRunResult(Content, Iterations, Messages)`: contiene anche la cronologia completa, utile per i Lab 6 (persistenza) e 7 (logging).
- `AgentRuntimeException`: errore di runtime (limite iterazioni).

### Core / Providers

- `ChatMessage.ToolCalls` (opzionale): permette di serializzare i messaggi `assistant` con le loro chiamate.
- `OllamaModelProvider.ToOllamaMessage`: mapping inverso, serializza `tool_calls` nei messaggi di cronologia.

### Cli

- Modalità `--tools` ora usa `AgentRuntime`: stampa la trace (`[tool-call]`, `[tool-result]`), la risposta finale e `[loop] iterazioni=N`.
- `AGENT_MAX_ITERATIONS`: variabile d'ambiente per il limite di iterazioni (exit code 5 con `AgentRuntimeException`).

## 5. Come eseguire

```bash
dotnet test AgentHarness.sln
LOG_LEVEL=Debug dotnet run --project src/AgentHarness.Cli -- --tools "leggi README.md e resumilo"

# Verifica del limite di iterazioni:
AGENT_MAX_ITERATIONS=1 dotnet run --project src/AgentHarness.Cli -- --tools "leggi README.md"
```

## 6. Risultati osservabili

Loop completato in 2 iterazioni:

```text
[tool-call] read_file {"path": "README.md"}
[tool-result] # AgentHarness
...contenuto del file...

Il README descrive AgentHarness, un agent harness didattico in .NET 10.

[loop] iterazioni=2
```

Con `AGENT_MAX_ITERATIONS=1` (exit code 5):

```text
Errore del runtime: Superato il limite di 1 iterazioni senza una risposta finale.
```

## 7. Test

`dotnet test AgentHarness.sln` — **20 test**:

- **Tools.Tests** (11): + 3 test `AgentRuntime` con `FakeModelProvider` scriptato: risposta immediata senza tool, loop tool → risposta finale con verifica della cronologia (`user`, `assistant` con tool call, `tool` con risultato), eccezione al superamento di `maxIterations`.
- **Providers.Tests** (6): + serializzazione della cronologia con messaggio `assistant` con `tool_calls` e messaggio `role: "tool"`.
- **Core.Tests** (3): invariati.

## 8. Limiti deliberati di questo laboratorio

- **Context window non gestita**: tutta la cronologia viene reinviata a ogni iterazione; riduzione/summarization arriverà nel Lab 6 con `ContextManager`.
- **Nessun permission control**: i tool vengono eseguiti senza restrizioni (Lab 5).
- Limite iterazioni fisso e globale, niente timeout per singolo tool.
- Un solo tipo di strumento registrato nella CLI di demo.

## 9. Esercizio proposto

1. Esegui la CLI con `AGENT_MAX_ITERATIONS=1` e osserva l'errore: perché il loop non riesce a completarsi?
2. Aggiungi un secondo strumento (es. `get_current_time`) e formula un prompt che richieda due letture consecutive, osservando il numero di iterazioni in `[loop] iterazioni=N`.
