using System.Text.Json;
using System.Text.Json.Serialization;

namespace LlmAssistant.Api.Llm;

// Request and response shapes of the OpenAI-compatible /chat/completions endpoint.
// Ollama, OpenAI, Groq, OpenRouter and many others accept this format.

public sealed record ChatMessage(
    [property: JsonPropertyName("role")] string Role,
    [property: JsonPropertyName("content")] string? Content,
    [property: JsonPropertyName("tool_calls")] IReadOnlyList<ToolCall>? ToolCalls = null,
    [property: JsonPropertyName("tool_call_id")] string? ToolCallId = null)
{
    public static ChatMessage SystemPrompt(string content) => new("system", content);

    public static ChatMessage FromUser(string content) => new("user", content);

    public static ChatMessage ToolResult(string toolCallId, string content) => new("tool", content, null, toolCallId);
}

public sealed record ToolCall(
    [property: JsonPropertyName("id")] string? Id,
    [property: JsonPropertyName("type")] string? Type,
    [property: JsonPropertyName("function")] FunctionCall Function);

public sealed record FunctionCall(
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("arguments"), JsonConverter(typeof(StringOrJsonConverter))] string Arguments);

public sealed record ToolDefinition(
    [property: JsonPropertyName("type")] string Type,
    [property: JsonPropertyName("function")] FunctionDefinition Function);

public sealed record FunctionDefinition(
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("description")] string Description,
    [property: JsonPropertyName("parameters")] JsonElement Parameters);

public sealed record ChatCompletionRequest(
    [property: JsonPropertyName("model")] string Model,
    [property: JsonPropertyName("messages")] IReadOnlyList<ChatMessage> Messages,
    [property: JsonPropertyName("tools")] IReadOnlyList<ToolDefinition>? Tools,
    [property: JsonPropertyName("temperature")] double Temperature);

public sealed record ChatCompletionResponse(
    [property: JsonPropertyName("choices")] IReadOnlyList<ChatChoice>? Choices);

public sealed record ChatChoice(
    [property: JsonPropertyName("message")] ChatMessage Message,
    [property: JsonPropertyName("finish_reason")] string? FinishReason);
