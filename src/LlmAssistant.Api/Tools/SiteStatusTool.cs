using System.Text.Json;

namespace LlmAssistant.Api.Tools;

public sealed record CellSite(string Id, string Name, string City, string Technology, string Status, string? Note);

/// <summary>
/// Returns the status of mobile network cell sites. The data is mock data kept in memory;
/// in a real system this tool would call a monitoring API or a database.
/// </summary>
public sealed class SiteStatusTool : ITool
{
    private static readonly IReadOnlyList<CellSite> Sites =
    [
        new("ZG-001", "Zagreb Centar", "Zagreb", "5G", "online", null),
        new("ZG-014", "Zagreb Jankomir", "Zagreb", "4G", "degraded", "High packet loss on the backhaul link since 08:40."),
        new("OS-003", "Osijek Tvrđa", "Osijek", "5G", "offline", "Power outage. A field technician has been dispatched."),
        new("ST-007", "Split Marjan", "Split", "4G/5G", "online", null)
    ];

    public string Name => "get_site_status";

    public string Description =>
        "Returns the current status of a mobile network cell site (mock data) by its site ID, for example ZG-001. " +
        "If siteId is left out, returns all sites.";

    public JsonElement ParametersSchema { get; } = ToolJson.Schema("""
        {
          "type": "object",
          "properties": {
            "siteId": {
              "type": "string",
              "description": "Site ID such as ZG-001. Leave out to list every site."
            }
          }
        }
        """);

    public Task<string> ExecuteAsync(JsonElement arguments, CancellationToken cancellationToken)
    {
        var siteId = ToolJson.GetString(arguments, "siteId");
        if (string.IsNullOrWhiteSpace(siteId))
        {
            return Task.FromResult(ToolJson.Ok(Sites));
        }

        var site = Sites.FirstOrDefault(s => string.Equals(s.Id, siteId.Trim(), StringComparison.OrdinalIgnoreCase));
        return Task.FromResult(site is null
            ? ToolJson.Error($"Unknown site '{siteId}'. Known sites: {string.Join(", ", Sites.Select(s => s.Id))}.")
            : ToolJson.Ok(site));
    }
}
