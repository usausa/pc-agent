namespace PcAgent.Diagnostics.Collectors;

using PcAgent.Diagnostics.Models;

public sealed class SmartCollectorTests
{
    [Fact]
    public void TemperatureUsesLowestByte()
    {
        Assert.Equal(new MetricValue("Temperature", 35, "°C", null), SmartCollector.CreateAttribute(0xC2, 0x0028_0015_0023));
    }
}
