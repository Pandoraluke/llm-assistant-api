using System.Text.Json;

namespace LlmAssistant.Api.Tools;

public sealed class SubnetCalculatorTool : ITool
{
    public string Name => "calculate_subnet";

    public string Description =>
        "Calculates the network address, broadcast address, subnet mask, usable host range " +
        "and number of usable hosts for an IPv4 subnet in CIDR notation.";

    public JsonElement ParametersSchema { get; } = ToolJson.Schema("""
        {
          "type": "object",
          "properties": {
            "cidr": {
              "type": "string",
              "description": "IPv4 subnet in CIDR notation, for example 192.168.1.0/24"
            }
          },
          "required": ["cidr"]
        }
        """);

    public Task<string> ExecuteAsync(JsonElement arguments, CancellationToken cancellationToken)
    {
        var cidr = ToolJson.GetString(arguments, "cidr");
        if (cidr is null)
        {
            return Task.FromResult(ToolJson.Error("Missing required argument 'cidr'."));
        }

        try
        {
            return Task.FromResult(ToolJson.Ok(SubnetCalculator.Calculate(cidr)));
        }
        catch (FormatException ex)
        {
            return Task.FromResult(ToolJson.Error(ex.Message));
        }
    }
}
