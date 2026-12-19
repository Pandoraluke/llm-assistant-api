namespace LlmAssistant.Api.Llm;

/// <summary>Sends a conversation to an LLM and returns its next message.</summary>
public interface ILlmClient
{
    Task<ChatMessage> CompleteAsync(
        IReadOnlyList<ChatMessage> messages,
        IReadOnlyList<ToolDefinition> tools,
        CancellationToken cancellationToken);
}

/// <summary>Thrown when the LLM API answers with an error or with something we cannot read.</summary>
public sealed class LlmException : Exception
{
    public LlmException(string message, int? statusCode = null, Exception? innerException = null)
        : base(message, innerException)
    {
        StatusCode = statusCode;
    }

    public int? StatusCode { get; }
}
