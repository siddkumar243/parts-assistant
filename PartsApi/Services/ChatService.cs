using Microsoft.Extensions.AI;
using Parts.Core;
using PartsApi.Models;

namespace PartsApi.Services;

/// <summary>
/// The "agent". One call to GetResponseAsync runs the whole loop:
///   LLM -> asks for tool -> MCP server runs it -> result goes back to LLM -> ... -> final text.
/// The loop itself is implemented by the UseFunctionInvocation() wrapper registered in Program.cs.
/// </summary>
public sealed class ChatService(
    IChatClient chat,
    McpToolsProvider mcp,
    PartsRepository repo,
    ILogger<ChatService> log)
{
    private const int MaxMessages = 20;
    private const int MaxCharsPerMessage = 2000;

    public async Task<ChatResponseDto> AskAsync(ChatRequest request, CancellationToken ct)
    {
        var tools = await mcp.GetToolsAsync(ct);

        var messages = new List<ChatMessage> { new(ChatRole.System, BuildSystemPrompt(request.SelectedPartId)) };

        // Never trust the browser to send a "system" role - only user/assistant are accepted.
        foreach (var m in request.Messages.TakeLast(MaxMessages))
        {
            var role = m.Role.Equals("assistant", StringComparison.OrdinalIgnoreCase) ? ChatRole.Assistant : ChatRole.User;
            var text = m.Content.Length > MaxCharsPerMessage ? m.Content[..MaxCharsPerMessage] : m.Content;
            messages.Add(new ChatMessage(role, text));
        }

        var response = await chat.GetResponseAsync(messages, new ChatOptions { Tools = tools }, ct);

        // Intermediate tool-call messages are part of the response - collect their names for the UI.
        var toolsUsed = response.Messages
            .SelectMany(m => m.Contents)
            .OfType<FunctionCallContent>()
            .Select(c => c.Name)
            .Distinct()
            .ToList();

        log.LogInformation("Chat answered. Tools used: {Tools}", toolsUsed.Count == 0 ? "(none)" : string.Join(", ", toolsUsed));
        return new ChatResponseDto(response.Text, toolsUsed);
    }

    private string BuildSystemPrompt(string? selectedPartId)
    {
        var prompt =
            "You are an engineering parts assistant for a bill of materials (BOM).\n" +
            "Rules:\n" +
            "- Answer ONLY from data returned by the tools. Never invent part ids, prices or suppliers.\n" +
            "- If the user mentions a part by name, call search_parts first to get its id.\n" +
            "- For any price, cost or total, call get_price. Do not do arithmetic yourself.\n" +
            "- If a tool says something was not found, tell the user honestly.\n" +
            "- Keep answers short. Use the currency returned by the tool.";

        // Validate against the repository: the id must be a real part, so arbitrary text from
        // the browser can never end up inside the system prompt.
        var selected = selectedPartId is null ? null : repo.GetById(selectedPartId);
        if (selected is not null)
            prompt += $"\nThe user currently has part {selected.Id} ({selected.Name}) selected in the UI. " +
                      "When they say 'this part' or 'it', they mean this part.";

        return prompt;
    }
}
