using System.Globalization;
using System.Text.Json;

namespace LlmAssistant.Api.Tools;

/// <summary>
/// LLMs do not know the current time, so they need a tool for it.
/// TimeProvider is injected so tests can use a fixed time.
/// </summary>
public sealed class CurrentTimeTool : ITool
{
    private const string DefaultTimeZone = "Europe/Zagreb";
    private readonly TimeProvider _timeProvider;

    public CurrentTimeTool(TimeProvider timeProvider)
    {
        _timeProvider = timeProvider;
    }

    public string Name => "get_current_time";

    public string Description =>
        "Returns the current date and time in an IANA time zone such as Europe/Zagreb or America/New_York. " +
        "Defaults to Europe/Zagreb.";

    public JsonElement ParametersSchema { get; } = ToolJson.Schema("""
        {
          "type": "object",
          "properties": {
            "timeZone": {
              "type": "string",
              "description": "IANA time zone ID, for example Europe/Zagreb"
            }
          }
        }
        """);

    public Task<string> ExecuteAsync(JsonElement arguments, CancellationToken cancellationToken)
    {
        var timeZoneId = ToolJson.GetString(arguments, "timeZone") ?? DefaultTimeZone;

        try
        {
            var timeZone = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
            var localTime = TimeZoneInfo.ConvertTime(_timeProvider.GetUtcNow(), timeZone);
            return Task.FromResult(ToolJson.Ok(new
            {
                timeZone = timeZoneId,
                localTime = localTime.ToString("yyyy-MM-dd HH:mm:ss zzz", CultureInfo.InvariantCulture)
            }));
        }
        catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException)
        {
            return Task.FromResult(ToolJson.Error($"Unknown time zone '{timeZoneId}'."));
        }
    }
}
