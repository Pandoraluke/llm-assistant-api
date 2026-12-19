using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;

namespace LlmAssistant.Api.Llm;

/// <summary>
/// Calls POST {BaseUrl}/chat/completions on any OpenAI-compatible API (Ollama, OpenAI, Groq, ...).
/// </summary>
public sealed class OpenAiCompatibleClient : ILlmClient
{
    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private readonly HttpClient _http;
    private readonly LlmOptions _options;
    private readonly ILogger<OpenAiCompatibleClient> _logger;

    public OpenAiCompatibleClient(HttpClient http, IOptions<LlmOptions> options, ILogger<OpenAiCompatibleClient> logger)
    {
        _http = http;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<ChatMessage> CompleteAsync(
        IReadOnlyList<ChatMessage> messages,
        IReadOnlyList<ToolDefinition> tools,
        CancellationToken cancellationToken)
    {
        var request = new ChatCompletionRequest(
            _options.Model,
            messages,
            tools.Count > 0 ? tools : null,
            _options.Temperature);

        using var response = await _http.PostAsJsonAsync("chat/completions", request, JsonOptions, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            _logger.LogWarning("LLM API returned {StatusCode}: {Body}", (int)response.StatusCode, Truncate(body, 500));
            throw new LlmException(
                $"The LLM API returned {(int)response.StatusCode} {response.ReasonPhrase}.",
                (int)response.StatusCode);
        }

        ChatCompletionResponse? completion;
        try
        {
            completion = await response.Content.ReadFromJsonAsync<ChatCompletionResponse>(JsonOptions, cancellationToken);
        }
        catch (JsonException ex)
        {
            throw new LlmException("The LLM API returned JSON in an unexpected format.", (int)response.StatusCode, ex);
        }

        var message = completion?.Choices?.FirstOrDefault()?.Message;
        return message ?? throw new LlmException("The LLM API returned no answer.", (int)response.StatusCode);
    }

    private static string Truncate(string text, int maxLength)
        => text.Length <= maxLength ? text : text[..maxLength] + "...";
}
