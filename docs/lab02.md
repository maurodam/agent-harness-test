# Laboratorio 2 — Tool calling

## 1. Problema

Nel Laboratorio 1 il modello poteva solo rispondere con testo. Con il **tool calling** il modello può invece rispondere con una richiesta strutturata di eseguire uno strumento:

```json
{ "function": { "name": "read_file", "arguments": { "path": "README.md" } } }
```

Il nostro codice deve:

1. comunicare al modello quali strumenti sono disponibili (nome, descrizione, schema JSON degli argomenti);
2. interpretare le `tool_calls` nella response;
3. eseguire lo strumento richiesto e ottenere il risultato.

Il **loop completo** (inviare il risultato al modello e ottenere la risposta finale) sarà il Laboratorio 3.

## 2. Funzionamento tecnico

Contratto wire di Ollama (documentazione ufficiale, sezione *Chat with tools*):

```text
CLI → ChatAsync(messages, tools) → POST /api/chat {model, messages, stream:false, tools:[...]}
                                    ← {message:{tool_calls:[{function:{name, arguments}}]}}
CLI → ToolExecutor → ReadFileTool → result (string)
```

Due serializzazioni da padroneggiare:

- **request**: array `tools` con `type: "function"` e `function.parameters` = schema JSON;
- **response**: `message.tool_calls` con `function.name` e `function.arguments` (oggetto JSON).

## 3. Diagramma di sequenza

```mermaid
sequenceDiagram
    participant U as Utente
    participant CLI as AgentHarness.Cli
    participant R as ToolRegistry
    participant P as OllamaModelProvider
    participant O as Ollama (LLM)
    participant T as ReadFileTool
    U->>CLI: dotnet run -- --tools "leggi README.md"
    CLI->>R: Register(ReadFileTool)
    CLI->>P: ChatAsync(messages, registry.GetTools())
    P->>O: POST /api/chat {..., tools:[read_file...]}
    O-->>P: message.tool_calls: read_file({"path":"README.md"})
    P-->>CLI: ChatResponse.ToolCalls
    CLI->>R: GetTool("read_file")
    CLI->>T: ExecuteAsync(arguments)
    T-->>CLI: contenuto di README.md
    CLI-->>U: [tool-call] + [tool-result]
```

## 4. Implementazione

### Core (provider-agnostic)

- `ToolDefinition(Name, Description, ArgumentsJsonSchema)`: metadati dello strumento, il schema è una stringa JSON.
- `ToolCall(Name, Arguments)`: chiamata richiesta dal modello, `Arguments` è un `JsonElement`.
- `ChatResponse.ToolCalls`: nuova proprietà `init` (retrocompatibile col Lab 1).
- `IModelProvider.ChatAsync(messages, tools = null, ct)`: parametro opzionale, il Lab 1 non cambia.

### Tools (nuovo progetto `AgentHarness.Tools`)

- `ITool`: `Definition` + `ExecuteAsync(JsonElement arguments)`.
- `ToolRegistry`: registra tools per nome (case-insensitive) ed espone le `ToolDefinition` da inviare al modello.
- `ToolExecutor`: esegue una `ToolCall`; tool sconosciuto ed eccezioni restituiscono **stringhe di errore** invece di lanciare, così il risultato potrà essere ritrasmesso al modello nel Lab 3.
- `ReadFileTool`: legge un file; `path` relativo viene risolto rispetto al workspace corrente.

### Providers

- `OllamaModelProvider`: mappa `ToolDefinition` → DTO `tools` Ollama (schema deserializzato in `JsonElement`) e `message.tool_calls` → `ToolCall`.
- `DefaultIgnoreCondition.WhenWritingNull`: senza tools il payload resta identico al Lab 1 (nessuna proprietà `tools: null`).

### Cli

- Nuova modalità `--tools`: registra `ReadFileTool`, invia i tools al modello, stampa ogni `[tool-call]` con.arguments e il relativo `[tool-result]`.

## 5. Esempi di payload

Request con tools (visibile con `LOG_LEVEL=Debug`):

```json
{
  "model": "llama3.2",
  "messages": [{ "role": "user", "content": "leggi README.md" }],
  "stream": false,
  "tools": [
    {
      "type": "function",
      "function": {
        "name": "read_file",
        "description": "Legge il contenuto di un file di testo.",
        "parameters": {
          "type": "object",
          "properties": { "path": { "type": "string" } },
          "required": ["path"]
        }
      }
    }
  ]
}
```

Response con tool call:

```json
{
  "message": {
    "role": "assistant",
    "content": "",
    "tool_calls": [
      { "function": { "name": "read_file", "arguments": { "path": "README.md" } } }
    ]
  },
  "done": true
}
```

## 6. Come eseguire

```bash
dotnet test AgentHarness.sln
LOG_LEVEL=Debug dotnet run --project src/AgentHarness.Cli -- --tools "leggi README.md e resumilo"
```

## 7. Risultati osservabili

```text
info: Tool registrati: read_file
dbug: Ollama chat request payload: {"model":"llama3.2",...,"tools":[{"type":"function","function":{"name":"read_file",...}}]}
[tool-call] read_file {"path": "README.md"}
[tool-result] # AgentHarness
...contenuto completo di README.md...
```

## 8. Test

`dotnet test AgentHarness.sln` — **16 test**:

- **Core.Tests** (3): invariati dal Lab 1.
- **Providers.Tests** (5): + invio array `tools` nel payload con schema completo; + parsing di `tool_calls` nella response; + regression check che senza tools la proprietà non viene serializzata.
- **Tools.Tests** (8): registry (registrazione, nome sconosciuto, case-insensitive); ReadFileTool (file esistente, file mancante, argomento `path` mancante); ToolExecutor (esecuzioneregistrata, tool sconosciuto).

## 9. Limiti deliberati di questo laboratorio

- **Nessun agent loop**: il risultato del tool non viene ancora ritrasmesso al modello (Lab 3). Il messaggio di risposta del tool userà `{"role": "tool", "content": "..."}`.
- **Nessun controllo di sicurezza**: `ReadFileTool` non ha restrizioni sul workspace né protezioni da path traversal: saranno introdotte deterministicamente nel Lab 5 con `PermissionManager`.
- Un solo turno di tool calling per esecuzione.

## 10. Esercizio proposto

Aggiungi uno strumento `get_current_time` **senza argomenti** (schema `{"type":"object","properties":{}}`) che restituisce l'ora corrente, registra contemporaneamente `read_file` e `get_current_time`, e verifica con un test che il payload inviato al modello contenga entrambi i tools. Bonus: falla chiamare dal modello con un prompt del tipo *"che ore sono? e leggi README.md"*.
