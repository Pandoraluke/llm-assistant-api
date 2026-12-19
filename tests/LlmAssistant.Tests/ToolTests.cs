using System.Text.Json;
using LlmAssistant.Api.Tools;

namespace LlmAssistant.Tests;

public class ToolTests
{
    private static JsonElement Args(string json) => JsonDocument.Parse(json).RootElement;

    [Fact]
    public async Task SiteStatus_KnownSite_ReturnsItsStatus()
    {
        var result = await new SiteStatusTool().ExecuteAsync(Args("""{"siteId":"zg-014"}"""), CancellationToken.None);

        Assert.Contains("\"status\":\"degraded\"", result);
    }

    [Fact]
    public async Task SiteStatus_UnknownSite_ReturnsError()
    {
        var result = await new SiteStatusTool().ExecuteAsync(Args("""{"siteId":"XX-999"}"""), CancellationToken.None);

        Assert.Contains("\"error\"", result);
        Assert.Contains("ZG-001", result);
    }

    [Fact]
    public async Task SiteStatus_NoSiteId_ReturnsAllSites()
    {
        var result = await new SiteStatusTool().ExecuteAsync(Args("{}"), CancellationToken.None);

        Assert.Contains("ZG-001", result);
        Assert.Contains("OS-003", result);
    }

    [Fact]
    public async Task SubnetTool_MissingArgument_ReturnsError()
    {
        var result = await new SubnetCalculatorTool().ExecuteAsync(Args("{}"), CancellationToken.None);

        Assert.Contains("Missing required argument", result);
    }

    [Fact]
    public async Task CurrentTime_UsesInjectedClockAndTimeZone()
    {
        var clock = new FixedTimeProvider(new DateTimeOffset(2026, 12, 19, 12, 0, 0, TimeSpan.Zero));
        var tool = new CurrentTimeTool(clock);

        var result = await tool.ExecuteAsync(Args("""{"timeZone":"Europe/Zagreb"}"""), CancellationToken.None);

        Assert.Contains("2026-12-19 13:00:00 +01:00", result);
    }

    [Fact]
    public async Task CurrentTime_UnknownTimeZone_ReturnsError()
    {
        var tool = new CurrentTimeTool(TimeProvider.System);

        var result = await tool.ExecuteAsync(Args("""{"timeZone":"Mars/Olympus"}"""), CancellationToken.None);

        Assert.Contains("Unknown time zone", result);
    }

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }
}
