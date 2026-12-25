# Laboratorio 1 — Comunicazione con il modello

## 1. Problema

Creare il componente minimo che collega il codice C# a un LLM: riceve una lista di messaggi, la serializza in JSON, la invia via HTTP e deserializza la risposta. **Nessuna logica da agent**: niente tool, niente loop, niente permessi.

Obiettivi didattici:

- formato a ruoli dei messaggi (`system` / `user` / `assistant` / `tool`);
- serializzazione con `System.Text.Json` e DTO dedicate per provider;
- `HttpClient` tipizzato con Dependency Injection nativa;
- gestione di errori HTTP, rete, timeout e cancellazione;
- lettura dell'usage token (`prompt_eval_count`, `eval_count`).

## 2. Funzionamento tecnico

```text
CLI → IModelProvider.ChatAsync(messages) → HTTP POST /api/chat → LLM → ChatResponse (content + token)
```

Provider reale iniziale: **Ollama**, perché locale e senza API key. Riferimento: [documentazione ufficiale API Ollama](https://github.com/ollama/ollama/blob/main/docs/api.md#chat-request-no-streaming).

## 3. Diagramma di sequenza

```mermaid
sequenceDiagram
    participant U as Utente
    participant CLI as AgentHarness.Cli
    participant P as OllamaModelProvider
    participant O as Ollama (LLM locale)
    U->>CLI: dotnet run -- "prompt"
    CLI->>P: ChatAsync([user message])
    P->>O: POST /api/chat {model, messages, stream:false}
    O-->>P: {message.content, prompt_eval_count, eval_count}
    P-->>CLI: ChatResponse
    CLI-->>U: risposta + usage token
```

## 4. Implementazione

### Core (provider-agnostic)

- `IModelProvider.ChatAsync(IReadOnlyList<ChatMessage>, CancellationToken) → Task<ChatResponse>`: interfaccia da cui nasceranno OpenAI, Anthropic, Ollama.
- `ChatMessage(Role, Content)` e `ChatResponse(Content, PromptTokens, CompletionTokens)`: record immutabili.
- `ChatRoles`: costanti per i ruoli, niente stringhe magiche.
- `ModelProviderException`: errore di provider incapsulato, catturabile dalla CLI senza conoscere i dettagli HTTP.

### Providers

- `OllamaModelProvider`: serializza la request, chiama `POST {host}/api/chat`, deserializza la response. Logga il payload in uscita a livello `Debug`.
- DTO JSON `internal` (`OllamaChatRequest`, `OllamaMessageDto`, `OllamaChatResponse`) con attributi `JsonPropertyName`: il contratto wire resta confinato al provider.
- `OllamaOptions`: nome del modello, iniettato via DI.

### Cli

- Legge il prompt dagli argomenti o da stdin/interattivo.
- Configura DI: logging console, `OllamaOptions`, `AddHttpClient<IModelProvider, OllamaModelProvider>` con `BaseAddress` e timeout (120 s).
- Stampa risposta e usage token; codici di uscita dedicati: errore provider (2), rete (3), cancellazione/timeout (4).

## 5. Payload e response (verificati sulla documentation ufficiale Ollama)

Request inviata (visibile con `LOG_LEVEL=Debug`):

```json
{
  "model": "llama3.2",
  "messages": [{ "role": "user", "content": "why is the sky blue?" }],
  "stream": false
}
```

Response deserializzata:

```json
{
  "message": { "role": "assistant", "content": "..." },
  "done": true,
  "prompt_eval_count": 26,
  "eval_count": 42
}
```

## 6. Come eseguire

```bash
ollama serve
ollama pull llama3.2

dotnet test AgentHarness.sln
dotnet run --project src/AgentHarness.Cli -- "why is the sky blue?"
LOG_LEVEL=Debug dotnet run --project src/AgentHarness.Cli -- "why is the sky blue?"
```

## 7. Risultati osservabili

Output tipico (con `LOG_LEVEL=Debug`):

```text
info: Provider Ollama | Host: http://localhost:11434/ | Model: llama3.2
dbg: Ollama chat request payload: {"model":"llama3.2","messages":[{"role":"user","content":"why is the sky blue?"}],"stream":false}
info: Start processing HTTP request POST http://localhost:11434/api/chat
Il cielo è blu perché la luce solare ...

[usage] prompt_tokens=26 completion_tokens=42
```

Con Ollama spento, la CLI termina con codice `3` e messaggio:

```text
Errore di rete verso http://localhost:11434/: Connection refused ... Verifica che Ollama sia in esecuzione.
```

## 8. Test

`dotnet test AgentHarness.sln` — 6 test, nessun LLM reale necessario:

- **Core.Tests** (3): semantica value-based dei record, conservazione usage token, valori delle costanti `ChatRoles`.
- **Providers.Tests** (3): payload JSON corretto (model, messages, `stream:false`, URI `/api/chat`), conservazione di ordine e ruoli con più messaggi, `ModelProviderException` con status 404 su risposta non di successo. Le richieste HTTP sono intercettate da un `FakeHttpMessageHandler`.

## 9. Limiti deliberati di questo laboratorio

- Solo response non-streaming (`stream:false`).
- Un solo messaggio `user` dalla CLI (nessun system prompt ancora).
- Nessun tool calling: la response `tool_calls` viene ignorata, sarà il tema del Laboratorio 2.
- Nessun retry, nessuna gestione della context window.

## 10. Esercizio proposto

Aggiungere un system prompt opzionale via riga di comando (`--system "Rispondi in italiano breve"`) che preponda un messaggio `system` alla lista inviata a `ChatAsync`, con un test che ne verifichi la serializzazione nel payload. Hint: il parsing degli argomenti va estratto in un metodo testabile e la lista messaggi costruita prima della chiamata al provider.
