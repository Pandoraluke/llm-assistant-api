using System.Text.Json;

namespace LlmAssistant.Api.Tools;

/// <summary>
/// A C# function the LLM is allowed to call. The name, description and JSON schema
/// are sent to the model so it knows when and how to use the tool.
/// </summary>
public interface ITool
{
    string Name { get; }

    string Description { get; }

    /// <summary>JSON schema of the arguments the tool expects.</summary>
    JsonElement ParametersSchema { get; }

    /// <summary>Runs the tool and returns its result as a JSON string for the model to read.</summary>
    Task<string> ExecuteAsync(JsonElement arguments, CancellationToken cancellationToken);
}
