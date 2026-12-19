using System.Text.Json;
using System.Text.Json.Serialization;

namespace LlmAssistant.Api.Llm;

/// <summary>
/// The OpenAI format sends tool arguments as a JSON string, but some providers send a JSON object.
/// This converter accepts both and always keeps the arguments as a string.
/// </summary>
public sealed class StringOrJsonConverter : JsonConverter<string>
{
    public override string Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.String)
        {
            return reader.GetString() ?? string.Empty;
        }

        using var document = JsonDocument.ParseValue(ref reader);
        return document.RootElement.GetRawText();
    }

    public override void Write(Utf8JsonWriter writer, string value, JsonSerializerOptions options)
        => writer.WriteStringValue(value);
}
