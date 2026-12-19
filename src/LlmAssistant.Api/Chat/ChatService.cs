using System.Text.Json;
using LlmAssistant.Api.Llm;
using LlmAssistant.Api.Tools;
using Microsoft.Extensions.Options;

namespace LlmAssistant.Api.Chat;

public sealed record ChatRequest(string? Message);

public sealed record ToolCallTrace(string Tool, string Arguments, string Result);

public sealed record ChatResult(string Reply, IReadOnlyList<ToolCallTrace> ToolCalls, bool StoppedEarly);

/// <summary>
/// Runs the tool-calling loop:
/// 1. send the conversation and the tool list to the model,
/// 2. if the model asks for tools, run them and send the results back,
/// 3. repeat until the model gives a normal answer (or the round limit is reached).
/// </summary>
public sealed class ChatService
{
    public const string SystemInstructions = """
        You are a helpful assistant for a mobile network operations team.
        Use the available tools whenever a question needs live data or an exact calculation.
        Never invent site data or calculation results. If a tool returns an error, tell the user what went wrong.
        Keep answers short and clear.
        """;

    private readonly ILlmClient _llm;
    private readonly ToolRegistry _tools;
    private readonly LlmOptions _options;
    private readonly ILogger<ChatService> _logger;

    public ChatService(ILlmClient llm, ToolRegistry tools, IOptions<LlmOptions> options, ILogger<ChatService> logger)
    {
        _llm = llm;
        _tools = tools;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<ChatResult> ChatAsync(string userMessage, CancellationToken cancellationToken)
    {
        var messages = new List<ChatMessage>
        {
            ChatMessage.SystemPrompt(SystemInstructions),
            ChatMessage.FromUser(userMessage)
        };
        var trace = new List<ToolCallTrace>();
        var maxRounds = Math.Max(1, _options.MaxToolRounds);

        for (var round = 0; round < maxRounds; round++)
        {
            var reply = await _llm.CompleteAsync(messages, _tools.Definitions, cancellationToken);
            messages.Add(reply);

            if (reply.ToolCalls is not { Count: > 0 } toolCalls)
            {
                return new ChatResult(reply.Content ?? string.Empty, trace, StoppedEarly: false);
            }

            foreach (var call in toolCalls)
            {
                var result = await RunToolAsync(call, cancellationToken);
                trace.Add(new ToolCallTrace(call.Function.Name, call.Function.Arguments, result));
                messages.Add(ChatMessage.ToolResult(call.Id ?? call.Function.Name, result));
            }
        }

        _logger.LogWarning("Stopped after {Rounds} tool rounds without a final answer.", maxRounds);
        return new ChatResult(
            "I could not finish this request within the allowed number of tool calls.",
            trace,
            StoppedEarly: true);
    }

    private async Task<string> RunToolAsync(ToolCall call, CancellationToken cancellationToken)
    {
        if (!_tools.TryGet(call.Function.Name, out var tool))
        {
            _logger.LogWarning("Model asked for unknown tool {Tool}", call.Function.Name);
            return ToolJson.Error($"Unknown tool '{call.Function.Name}'.");
        }

        JsonElement arguments;
        try
        {
            var json = string.IsNullOrWhiteSpace(call.Function.Arguments) ? "{}" : call.Function.Arguments;
            using var document = JsonDocument.Parse(json);
            arguments = document.RootElement.Clone();
        }
        catch (JsonException)
        {
            _logger.LogWarning("Model sent invalid JSON arguments for {Tool}: {Arguments}", tool.Name, call.Function.Arguments);
            return ToolJson.Error("Tool arguments were not valid JSON.");
        }

        try
        {
            _logger.LogInformation("Running tool {Tool} with {Arguments}", tool.Name, call.Function.Arguments);
            return await tool.ExecuteAsync(arguments, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Tool {Tool} failed", tool.Name);
            return ToolJson.Error($"Tool '{tool.Name}' failed.");
        }
    }
}
