# Parts Assistant — React + ASP.NET Core + OpenAI + MCP

A small AI assistant for a bill of materials (BOM). Click a part, then ask in plain English:
*"What is the price for this part?"*, *"Which parts are connected to it?"*, *"What's the total cost of the Drive assembly?"*

The LLM never touches the data directly. It can only call **read-only tools** exposed by an **MCP server**.

```
 Browser (React + TypeScript)
    │  REST  (X-Api-Key header)
    ▼
 PartsApi  (ASP.NET Core Web API)  ──►  LLM (OpenAI, or Ollama locally)
    │   acts as MCP *client*              ▲   "please call get_price(M004)"
    │   MCP over stdio (JSON-RPC)         │
    ▼                                     │ tool result
 PartsMcpServer  (C# MCP server)  ────────┘
    │  tools: search_parts, get_part, get_price, list_assembly, get_connected_parts
    ▼
 data/parts.json   (shared Parts.Core library reads it)
```

| Folder | What it is |
|---|---|
| `Parts.Core/` | Shared `Part` model + `PartsRepository` (reads JSON) |
| `PartsMcpServer/` | MCP server with 5 read-only tools |
| `PartsApi/` | Web API: DI, middleware, REST endpoints, MCP client, the "agent" |
| `web/` | React + TypeScript UI (chat, parts table, selected-part panel) |
| `data/parts.json` | 18 sample parts |

---

## Run it

### Prerequisites
.NET 8 SDK, Node.js 18+, and either an OpenAI API key **or** [Ollama](https://ollama.com) (free, local).

### 1. Build the MCP server
```bash
dotnet build PartsMcpServer
```
(The API starts this exe itself, so it must be built first.)

### 2. Test the MCP server alone — do this before anything else
```bash
# Linux/macOS: PARTS_DATA_PATH=$PWD/data/parts.json npx @modelcontextprotocol/inspector dotnet PartsMcpServer/bin/Debug/net8.0/PartsMcpServer.dll
# Windows PowerShell:
$env:PARTS_DATA_PATH="$PWD\data\parts.json"
npx @modelcontextprotocol/inspector dotnet PartsMcpServer/bin/Debug/net8.0/PartsMcpServer.dll
```
In the browser UI: **Connect → Tools → List Tools**, then run `search_parts` with `rotating` and `get_price` with `M004`.
Look at the raw JSON-RPC messages — that *is* MCP.

### 3. Configure the LLM and start the API
**OpenAI:**
```bash
cd PartsApi
dotnet user-secrets set "Llm:ApiKey" "sk-your-key"
dotnet run
```
`Llm:Model` in `appsettings.json` defaults to `gpt-4o-mini` — change it to a model currently available on your account.

**Ollama (free):** `ollama pull llama3.1`, then in `appsettings.json` set `"Provider": "Ollama"` and `"Model": "llama3.1"`.
Use a model that supports tool calling; small models are less reliable at it.

API runs on http://localhost:5080. Check http://localhost:5080/health.

### 4. Start the frontend
```bash
cd web
cp .env.example .env      # Windows: copy .env.example .env
npm install
npm run dev
```
Open http://localhost:5173.

### Quick API test (Postman / curl)
```bash
curl -X POST http://localhost:5080/api/chat -H "Content-Type: application/json" -H "X-Api-Key: dev-key-change-me" \
  -d '{"messages":[{"role":"user","content":"What is the price of the Rotating head - Part 1?"}],"selectedPartId":null}'
```
Expect `toolsUsed` to contain `search_parts` and `get_price`.

---

## Where each JD skill shows up (know these files)

| Skill | File |
|---|---|
| MCP server, tool descriptions | `PartsMcpServer/Tools/PartsTools.cs` |
| MCP client over stdio | `PartsApi/Services/McpToolsProvider.cs` |
| Tool/function calling, agent loop | `PartsApi/Program.cs` (`UseFunctionInvocation`), `ChatService.cs` |
| Dependency Injection | `PartsApi/Program.cs` (singleton registrations) |
| Middleware (order matters) | `PartsApi/Middleware/*`, pipeline in `Program.cs` |
| REST API design | `/api/parts`, `/api/parts/{id}`, `/api/chat` |
| Authentication (basic) | `ApiKeyMiddleware.cs` |
| React + TypeScript + API integration | `web/src/api.ts`, `components/Chat.tsx`, `types.ts` |

## Be ready to explain (interview)

1. **Host / client / server in MCP.** Host = the app with the LLM (our API). It contains an MCP *client*. The MCP *server* is `PartsMcpServer`.
2. **Why stdio?** Local child process, no network, no auth. Remote/multi-user would use Streamable HTTP.
3. **Why do tool descriptions matter?** The model only sees names + descriptions + parameter descriptions. They are the prompt.
4. **Walk through one question end to end.** Browser → `/api/chat` → LLM asks for `search_parts` → MCP server runs it → result back to LLM → `get_price` → final answer.
5. **Why is arithmetic done in `get_price`, not by the model?** LLMs are unreliable at math; deterministic code is.
6. **Why read-only tools?** Least privilege. A write tool would need user confirmation and an audit log.
7. **Why can't the browser send a `system` message?** Role spoofing / prompt injection. `ChatService` only accepts user/assistant and validates `selectedPartId` against the repository.
8. **Why is the API key in the frontend not real security?** Anyone can read it in the browser. Real apps use user login (JWT / Microsoft Entra ID).
9. **Why is secret handling done with user-secrets / env vars?** Keys must never be committed to Git.
10. **What if the LLM is wrong?** It's told to answer only from tool data; tools return "not found" messages instead of throwing, so it can recover or say so.

## Extend it (in this order, as time allows)

1. **Day 5 – Docker:** Dockerfile for `PartsApi` (copy the built MCP server in) + one for `web`, and a `docker-compose.yml`.
2. **EF Core + SQLite:** replace `PartsRepository` internals with a `DbContext` (keep the same public methods, so tools and API don't change).
3. **A write tool** such as `create_ticket(partId, text)` — mark `ReadOnly = false`, require UI confirmation.
4. **Unit tests** (xUnit) for `PartsRepository` and `get_price`.
5. **GitHub Actions:** build both .NET projects and the web app on every push.
6. **Swap the data source to Autodesk APS** (Model Derivative properties) — your existing APS experience plugs in here.

## Troubleshooting

- *"MCP server not built"* → run `dotnet build PartsMcpServer`.
- *API returns 500 about the API key* → set `Llm:ApiKey` via user-secrets (run from the `PartsApi` folder) or env var `OPENAI_API_KEY`.
- *401 from the API* → `VITE_API_KEY` in `web/.env` must equal `Api:Key` in `appsettings.json`; restart `npm run dev` after editing `.env`.
- *Model doesn't call tools* → use a model that supports tool calling (with Ollama, `llama3.1` or newer).
- *Package/API name errors on first build* → the SDKs move fast; check the current docs at https://csharp.sdk.modelcontextprotocol.io and the Microsoft.Extensions.AI docs, or paste the error to Claude.
- *Never `Console.WriteLine` in the MCP server* — stdout is the protocol channel.
