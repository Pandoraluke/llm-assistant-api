using LlmAssistant.Api.Tools;

namespace LlmAssistant.Tests;

public class SubnetCalculatorTests
{
    [Theory]
    [InlineData("192.168.1.10/24", "192.168.1.0", "192.168.1.255", "255.255.255.0", "192.168.1.1", "192.168.1.254", 254L)]
    [InlineData("10.0.0.0/30", "10.0.0.0", "10.0.0.3", "255.255.255.252", "10.0.0.1", "10.0.0.2", 2L)]
    [InlineData("172.16.5.77/20", "172.16.0.0", "172.16.15.255", "255.255.240.0", "172.16.0.1", "172.16.15.254", 4094L)]
    [InlineData("10.0.0.0/31", "10.0.0.0", "10.0.0.1", "255.255.255.254", "10.0.0.0", "10.0.0.1", 2L)]
    [InlineData("10.0.0.5/32", "10.0.0.5", "10.0.0.5", "255.255.255.255", "10.0.0.5", "10.0.0.5", 1L)]
    public void Calculate_ReturnsExpectedValues(
        string cidr, string network, string broadcast, string mask, string first, string last, long hosts)
    {
        var result = SubnetCalculator.Calculate(cidr);

        Assert.Equal(network, result.NetworkAddress);
        Assert.Equal(broadcast, result.BroadcastAddress);
        Assert.Equal(mask, result.SubnetMask);
        Assert.Equal(first, result.FirstUsableHost);
        Assert.Equal(last, result.LastUsableHost);
        Assert.Equal(hosts, result.UsableHosts);
    }

    [Theory]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("10.0.0.0")]
    [InlineData("10.0.0.0/33")]
    [InlineData("300.1.1.1/24")]
    [InlineData("::1/64")]
    public void Calculate_InvalidInput_Throws(string cidr)
    {
        Assert.Throws<FormatException>(() => SubnetCalculator.Calculate(cidr));
    }
}
