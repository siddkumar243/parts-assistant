using Microsoft.Extensions.AI;
using ModelContextProtocol.Client;

namespace PartsApi.Services;

/// <summary>
/// Starts the MCP server as a child process (stdio), connects to it as an MCP *client*
/// and caches the list of tools. Registered as a singleton: one MCP connection for the app.
/// </summary>
public sealed class McpToolsProvider(IConfiguration config, IHostEnvironment env, ILogger<McpToolsProvider> log)
    : IAsyncDisposable
{
    private readonly SemaphoreSlim _lock = new(1, 1);
    private McpClient? _client;
    private IList<AITool>? _tools;

    public async Task<IList<AITool>> GetToolsAsync(CancellationToken ct = default)
    {
        if (_tools is not null) return _tools;

        await _lock.WaitAsync(ct);
        try
        {
            if (_tools is not null) return _tools;

            var serverDll = Path.GetFullPath(
                Path.Combine(env.ContentRootPath, config["Mcp:ServerDll"] ?? throw new InvalidOperationException("Mcp:ServerDll not set")));
            var dataPath = Path.GetFullPath(
                Path.Combine(env.ContentRootPath, config["Data:PartsJsonPath"] ?? throw new InvalidOperationException("Data:PartsJsonPath not set")));

            if (!File.Exists(serverDll))
                throw new FileNotFoundException(
                    $"MCP server not built. Run: dotnet build PartsMcpServer   (expected {serverDll})");

            log.LogInformation("Starting MCP server: dotnet {Dll}", serverDll);

            var transport = new StdioClientTransport(new StdioClientTransportOptions
            {
                Name = "parts-mcp-server",
                Command = "dotnet",
                Arguments = [serverDll],
                EnvironmentVariables = new Dictionary<string, string?> { ["PARTS_DATA_PATH"] = dataPath }
            });

            _client = await McpClient.CreateAsync(transport, cancellationToken: ct);

            // McpClientTool derives from AIFunction, so it can be handed straight to the LLM.
            var mcpTools = await _client.ListToolsAsync(cancellationToken: ct);
            _tools = mcpTools.Cast<AITool>().ToList();

            log.LogInformation("MCP tools available: {Tools}", string.Join(", ", mcpTools.Select(t => t.Name)));
            return _tools;
        }
        finally
        {
            _lock.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_client is not null) await _client.DisposeAsync();
        _lock.Dispose();
    }
}
