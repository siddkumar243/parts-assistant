using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Parts.Core;

// ---------------------------------------------------------------------------
// Parts MCP server (stdio transport).
// The Web API starts this program as a child process and talks to it over
// stdin/stdout using JSON-RPC (that is what MCP is).
//
// RULE #1: never write to stdout yourself (no Console.WriteLine) - it would
// corrupt the protocol. All logs go to stderr.
// ---------------------------------------------------------------------------

var builder = Host.CreateApplicationBuilder(args);

builder.Logging.AddConsole(o => o.LogToStandardErrorThreshold = LogLevel.Trace);

// Where is parts.json? The API passes PARTS_DATA_PATH. Default works when you run
// the Inspector from the repo root.
var dataPath = Environment.GetEnvironmentVariable("PARTS_DATA_PATH")
               ?? Path.Combine(Directory.GetCurrentDirectory(), "data", "parts.json");

builder.Services.AddSingleton(new PartsRepository(dataPath));

builder.Services
    .AddMcpServer()
    .WithStdioServerTransport()
    .WithToolsFromAssembly();

await builder.Build().RunAsync();
