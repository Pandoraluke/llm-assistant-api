using System.Text.Encodings.Web;
using System.Text.Json;

namespace LlmAssistant.Api.Tools;

/// <summary>Small helpers shared by the tools.</summary>
public static class ToolJson
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public static JsonElement Schema(string json)
    {
        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }

    public static string Ok<T>(T value) => JsonSerializer.Serialize(value, Options);

    public static string Error(string message) => JsonSerializer.Serialize(new { error = message }, Options);

    public static string? GetString(JsonElement arguments, string propertyName)
        => arguments.ValueKind == JsonValueKind.Object
           && arguments.TryGetProperty(propertyName, out var value)
           && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;
}
