namespace PartsApi.Models;

/// <summary>One chat message sent by the browser. Role is "user" or "assistant".</summary>
public sealed record ChatMessageDto(string Role, string Content);

/// <param name="Messages">Full conversation so far (the API is stateless).</param>
/// <param name="SelectedPartId">Part currently selected in the UI, if any.</param>
public sealed record ChatRequest(List<ChatMessageDto> Messages, string? SelectedPartId);

/// <param name="Reply">Final answer text from the model.</param>
/// <param name="ToolsUsed">Names of MCP tools the model called to produce the answer.</param>
public sealed record ChatResponseDto(string Reply, List<string> ToolsUsed);
