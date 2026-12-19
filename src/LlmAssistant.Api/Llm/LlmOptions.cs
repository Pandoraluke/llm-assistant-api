namespace LlmAssistant.Api.Llm;

/// <summary>
/// Settings for the LLM API, read from the "Llm" section of appsettings.json
/// or from environment variables such as Llm__Model.
/// </summary>
public sealed class LlmOptions
{
    public const string SectionName = "Llm";

    /// <summary>Base URL of an OpenAI-compatible API, for example Ollama at http://localhost:11434/v1/.</summary>
    public string BaseUrl { get; set; } = "http://localhost:11434/v1/";

    /// <summary>Model name as the provider knows it.</summary>
    public string Model { get; set; } = "nemotron-3.5-bolt:e4b";

    /// <summary>API key for hosted providers. Leave empty for a local Ollama.</summary>
    public string? ApiKey { get; set; }

    public double Temperature { get; set; } = 0.2;

    /// <summary>How many times the model may ask for tools before we stop, so a confused model cannot loop forever.</summary>
    public int MaxToolRounds { get; set; } = 5;

    public int TimeoutSeconds { get; set; } = 120;
}
