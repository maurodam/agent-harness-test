# Laboratorio 4 — Strumenti di sviluppo

## 1. Problema

L'agente sa leggere un file, ma per lavorare su un workspace serve un set di strumenti per **esplorare** (elencare, cercare) e **modificare** (scrivere, patchare) i file.

## 2. Funzionamento tecnico

Ogni strumento espone nome, descrizione e schema JSON degli argomenti; il modello li sceglie tramite tool calling nativo e il loop del Lab 3 si occupa del resto.

`ApplyPatch` parte da una forma **semplificata**: sostituzione di un blocco di testo esatto (`find` → `replace`) che deve comparire **esattamente una volta** nel file. Niente unified diff completo: evoluzione futura.

## 3. Strumenti disponibili

| Tool | Argomenti | Comportamento |
| ---- | --------- | ------------- |
| `read_file` | `path` | Restituisce il contenuto del file |
| `list_directory` | `path` (opzionale) | Elenca file e sottodirectory (`[FILE]` / `[DIR]`) |
| `search_files` | `pattern`, `path` (opzionale) | Ricerca ricorsiva per nome con wildcard (`*`, `?`), max 50 risultati; ignora directory nascoste, `bin`, `obj`, `node_modules` |
| `write_file` | `path`, `content` | Scrive il file (crea directory padre se necessario) |
| `apply_patch` | `path`, `find`, `replace` | Sostituzione esatta con occorrenza unica; errori chiari se pattern assente o ambiguo |

## 4. Implementazione

- `WorkspaceTool` (astratto): base comune per i tool sul filesystem, con `ResolvePath` (path relativo → workspace, assoluto → come è).
- `ReadFileTool` refactorato sulla nuova base; nuovi `ListDirectoryTool`, `SearchFilesTool`, `WriteFileTool`, `ApplyPatchTool`.
- CLI `--tools`: registra tutti e cinque gli strumenti.

```mermaid
sequenceDiagram
    participant R as AgentRuntime
    participant M as Model
    participant L as ListDirectoryTool
    participant W as WriteFileTool
    R->>M: ChatAsync([user], 5 tools)
    M-->>R: tool_call list_directory({})
    R->>L: ExecuteAsync
    L-->>R: elenco entries
    R->>M: ChatAsync([user, assistant, tool(list)])
    M-->>R: tool_call write_file({path, content})
    R->>W: ExecuteAsync
    W-->>R: "File scritto: ..."
    R->>M: ChatAsync([user, assistant, tool(list), assistant, tool(write)])
    M-->>R: risposta finale
```

## 5. Come eseguire

```bash
dotnet test AgentHarness.sln
LOG_LEVEL=Debug dotnet run --project src/AgentHarness.Cli -- --tools "elenca i file .cs e scrivi un file demo"
```

## 6. Risultati osservabili

Loop di 3 iterazioni (verificato con mock):

```text
[tool-call] list_directory {}
[tool-call] write_file {"path": "smoke_demo.txt", "content": "creato dal laboratorio 4"}
[tool-result] File scritto: smoke_demo.txt (24 byte)
Operazione completata: directory listing e file scritto.
[loop] iterazioni=3
```

## 7. Test

`dotnet test AgentHarness.sln` — **33 test**:

- **Tools.Tests** (24): +13 nuovi test — ListDirectory (elencazione, path relativo, directory mancante), SearchFiles (wildcard ricorsiva, exclusion directory nascoste/build, nessun match), WriteFile (nuovo file, creazione directory padre, content mancante), ApplyPatch (sostituzione unica, pattern assente, pattern ambiguo, file mancante — con verifica che il file resti invariato negli errori).
- **Providers.Tests** (6) e **Core.Tests** (3): invariati.

## 8. Limiti deliberati di questo laboratorio

- `ApplyPatch` **non** supporta unified diff: solo sostituzione esatta con occorrenza unica.
- `SearchFiles` cerca **nel nome** dei file, non nel contenuto (grep-like: esercizio).
- **Nessuna restrizione di sicurezza**: path assoluti consentiti, nessun blocco per path traversal o file di credenziali. Verranno introdotti nel Lab 5 con `PermissionManager`.
- `RunCommand`, `GitDiff`, `RunTests` non ancora implementati.

## 9. Esercizio proposto

Estendi `SearchFilesTool` con un argomento opzionale `content`: se presente, cerca il file solo se il suo **contenuto** lo contiene (ricerca grep-like), con test dedicati. Alternativa: implementa `GitDiffTool` che restituisce l'output di `git diff` per un path.
