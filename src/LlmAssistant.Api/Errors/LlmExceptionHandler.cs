using LlmAssistant.Api.Llm;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace LlmAssistant.Api.Errors;

/// <summary>
/// Turns problems with the LLM API into clear HTTP answers (502 / 504) instead of a generic 500.
/// </summary>
public sealed class LlmExceptionHandler : IExceptionHandler
{
    private readonly ILogger<LlmExceptionHandler> _logger;

    public LlmExceptionHandler(ILogger<LlmExceptionHandler> logger)
    {
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var (status, title) = exception switch
        {
            LlmException => (StatusCodes.Status502BadGateway, "The LLM API returned an error."),
            HttpRequestException => (StatusCodes.Status502BadGateway, "Could not reach the LLM API. Is it running?"),
            TaskCanceledException when !httpContext.RequestAborted.IsCancellationRequested
                => (StatusCodes.Status504GatewayTimeout, "The LLM API did not answer in time."),
            _ => (0, string.Empty)
        };

        if (status == 0)
        {
            return false;
        }

        _logger.LogWarning(exception, "LLM call failed: {Title}", title);

        httpContext.Response.StatusCode = status;
        await httpContext.Response.WriteAsJsonAsync(
            new ProblemDetails { Status = status, Title = title, Detail = exception.Message },
            cancellationToken);
        return true;
    }
}
