using System.ClientModel;
using Microsoft.Extensions.AI;
using OpenAI;
using Parts.Core;
using PartsApi.Middleware;
using PartsApi.Models;
using PartsApi.Services;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.UseUrls("http://localhost:5080");

// ----------------------------- Dependency Injection -----------------------------
// Singleton = one instance for the whole app. Everything below is injected via constructors.

builder.Services.AddSingleton(sp =>
{
    var cfg = sp.GetRequiredService<IConfiguration>();
    var env = sp.GetRequiredService<IHostEnvironment>();
    var path = Path.GetFullPath(Path.Combine(env.ContentRootPath, cfg["Data:PartsJsonPath"]!));
    return new PartsRepository(path);
});

builder.Services.AddSingleton<McpToolsProvider>();

// The LLM client. IChatClient is an abstraction: swapping OpenAI <-> Ollama only changes this block.
builder.Services.AddSingleton<IChatClient>(sp =>
{
    var cfg = sp.GetRequiredService<IConfiguration>();
    var provider = cfg["Llm:Provider"] ?? "OpenAI";
    var model = cfg["Llm:Model"] ?? throw new InvalidOperationException("Llm:Model is not set.");

    OpenAIClient openAi;
    if (provider.Equals("Ollama", StringComparison.OrdinalIgnoreCase))
    {
        // Ollama exposes an OpenAI-compatible endpoint, so the same client works. Key is ignored.
        openAi = new OpenAIClient(
            new ApiKeyCredential("ollama"),
            new OpenAIClientOptions { Endpoint = new Uri(cfg["Llm:OllamaEndpoint"]!) });
    }
    else
    {
        var key = cfg["Llm:ApiKey"];
        if (string.IsNullOrWhiteSpace(key)) key = Environment.GetEnvironmentVariable("OPENAI_API_KEY");
        if (string.IsNullOrWhiteSpace(key))
            throw new InvalidOperationException(
                "No OpenAI API key. Set it with: dotnet user-secrets set \"Llm:ApiKey\" \"sk-...\"  (or env var OPENAI_API_KEY).");
        openAi = new OpenAIClient(new ApiKeyCredential(key));
    }

    return new ChatClientBuilder(openAi.GetChatClient(model).AsIChatClient())
        .UseFunctionInvocation()   // <-- this wrapper IS the agent loop (call tool -> feed result -> repeat)
        .Build();
});

builder.Services.AddSingleton<ChatService>();

builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
    p.WithOrigins(builder.Configuration["Api:AllowedOrigin"]!)
     .WithHeaders("Content-Type", "X-Api-Key")
     .WithMethods("GET", "POST")));

var app = builder.Build();

// ----------------------------- Middleware pipeline -----------------------------
// ORDER MATTERS: each request passes through these top-to-bottom.
app.UseMiddleware<ErrorHandlingMiddleware>(); // outermost: catches errors from everything below
app.UseCors();
app.UseMiddleware<ApiKeyMiddleware>();

// ----------------------------- Endpoints (REST) -----------------------------
app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

var api = app.MapGroup("/api");

api.MapGet("/parts", (PartsRepository repo) => Results.Ok(repo.GetAll()));

api.MapGet("/parts/{id}", (string id, PartsRepository repo) =>
    repo.GetById(id) is { } part ? Results.Ok(part) : Results.NotFound(new { title = $"Part '{id}' not found." }));

api.MapPost("/chat", async (ChatRequest request, ChatService chat, CancellationToken ct) =>
{
    if (request.Messages is not { Count: > 0 })
        return Results.BadRequest(new { title = "messages must not be empty." });
    if (!request.Messages[^1].Role.Equals("user", StringComparison.OrdinalIgnoreCase))
        return Results.BadRequest(new { title = "The last message must be from the user." });

    return Results.Ok(await chat.AskAsync(request, ct));
});

app.Run();
