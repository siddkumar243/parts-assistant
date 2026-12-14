# Parts Assistant — React + ASP.NET Core + OpenAI + MCP

![Parts Assistant screenshot](docs/screenshot.png)

A small AI assistant for a bill of materials (BOM). Select a part, then ask in plain English:
*"What is the price for this part?"*, *"Which parts are connected to it?"*, *"What's the total cost of the Drive assembly?"*

The LLM never touches the data directly. It can only call **read-only tools** exposed by an **MCP server**, so every answer comes from real data rather than from the model's guess.

**Tech stack:** React 18 + TypeScript (Vite) · ASP.NET Core Web API (.NET 8) · C# MCP server (official `ModelContextProtocol` SDK) · OpenAI API through `Microsoft.Extensions.AI` (Ollama supported)

## Architecture

```
 Browser (React + TypeScript)
    │  REST  (X-Api-Key header)
    ▼
 PartsApi  (ASP.NET Core Web API)  ──►  LLM (OpenAI, or Ollama locally)
    │   acts as MCP client                ▲   "please call get_price(M004)"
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
| `PartsApi/` | Web API: dependency injection, middleware, REST endpoints, MCP client, chat orchestration |
| `web/` | React + TypeScript UI (chat, parts table, selected-part panel) |
| `data/parts.json` | 18 sample parts |

## How a question is answered

1. The UI sends the chat history and the selected part id to `POST /api/chat`.
2. The API adds a system prompt (including the selected part, validated against the data) and sends the messages and the MCP tool list to the LLM.
3. The LLM asks for a tool, for example `get_price("M004")`. The API, acting as MCP client, runs it on the MCP server and returns the result to the LLM.
4. This repeats until the LLM produces the final answer. The UI shows the reply and which tools were used.

## Design decisions

- **Read-only tools.** Least privilege: the model can look things up but cannot change data. A write tool would need user confirmation and an audit log.
- **Arithmetic in code, not in the model.** `get_price` computes unit price × quantity + shipping deterministically, because LLMs are unreliable at math.
- **Tool descriptions are part of the prompt.** The model only sees tool names and descriptions, so they are written carefully. Tools return helpful "not found" messages instead of throwing, so the model can recover.
- **stdio transport.** The MCP server runs as a local child process: no network exposure and no extra auth. A remote or multi-user setup would use Streamable HTTP.
- **Input hygiene.** The API accepts only `user` and `assistant` roles from the browser, caps history length and message size, and validates `selectedPartId` against the data before it reaches the prompt.
- **Secrets stay out of source control.** The OpenAI key is read from `dotnet user-secrets` or an environment variable.
- **Known limitation.** The `X-Api-Key` header is a learning-level check: a key shipped in a browser app is not secret. A production app would use user login (JWT / Microsoft Entra ID).

## Run it

### Prerequisites

.NET 8 SDK, Node.js 18+, and either an OpenAI API key **or** [Ollama](https://ollama.com) (free, local).

### 1. Build the MCP server

```bash
dotnet build PartsMcpServer
```

The API starts the built MCP server itself, so it must be built first.

### 2. (Optional) Test the MCP server on its own

```bash
# Linux/macOS:
PARTS_DATA_PATH=$PWD/data/parts.json npx @modelcontextprotocol/inspector dotnet PartsMcpServer/bin/Debug/net8.0/PartsMcpServer.dll

# Windows PowerShell:
$env:PARTS_DATA_PATH="$PWD\data\parts.json"
npx @modelcontextprotocol/inspector dotnet PartsMcpServer/bin/Debug/net8.0/PartsMcpServer.dll
```

In the Inspector UI: **Connect → Tools → List Tools**, then run `search_parts` with `rotating` and `get_price` with `M004`.

### 3. Configure the LLM and start the API

**OpenAI:**

```bash
cd PartsApi
dotnet user-secrets set "Llm:ApiKey" "sk-your-key"
dotnet run
```

`Llm:Model` in `appsettings.json` defaults to `gpt-4o-mini`. Change it to a model available on your account.

**Ollama (free):** run `ollama pull llama3.1`, then in `appsettings.json` set `"Provider": "Ollama"` and `"Model": "llama3.1"`. Use a model that supports tool calling; small models are less reliable at it.

The API runs on http://localhost:5080. Health check: http://localhost:5080/health.

### 4. Start the frontend

```bash
cd web
cp .env.example .env      # Windows: copy .env.example .env
npm install
npm run dev
```

Open http://localhost:5173.

### Quick API test

```bash
curl -X POST http://localhost:5080/api/chat -H "Content-Type: application/json" -H "X-Api-Key: dev-key-change-me" \
  -d '{"messages":[{"role":"user","content":"What is the price of the Rotating head - Part 1?"}],"selectedPartId":null}'
```

The response should list `search_parts` and `get_price` in `toolsUsed`.

## Troubleshooting

- **"MCP server not built"** → run `dotnet build PartsMcpServer`.
- **API returns 500 about the API key** → set `Llm:ApiKey` with user-secrets (run it from the `PartsApi` folder) or set the `OPENAI_API_KEY` environment variable.
- **401 from the API** → `VITE_API_KEY` in `web/.env` must equal `Api:Key` in `appsettings.json`. Restart `npm run dev` after editing `.env`.
- **Model doesn't call tools** → use a model that supports tool calling (with Ollama, `llama3.1` or newer).
- **Never use `Console.WriteLine` in the MCP server** — stdout is the protocol channel. Log to stderr.

## Possible next steps

Docker and docker-compose · EF Core + SQLite instead of JSON · a write tool with user confirmation · xUnit tests for `PartsRepository` and `get_price` · GitHub Actions CI · swapping the data source to Autodesk Platform Services.
