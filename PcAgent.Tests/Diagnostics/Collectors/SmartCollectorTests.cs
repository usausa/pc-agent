namespace PcAgent.Diagnostics.Collectors;

using PcAgent.Diagnostics.Models;

public sealed class SmartCollectorTests
{
    [Fact]
    public void DataUnitIs512000Bytes()
    {
        Assert.Equal(1000, SmartCollector.ToGigabytes(2_097_152), 6);
    }

    [Fact]
    public void TemperatureUsesLowestByte()
    {
        Assert.Equal(new MetricValue("Temperature", 35, "°C", null), SmartCollector.CreateAttribute(0xC2, 0x0028_0015_0023));
    }

    [Fact]
    public void OtherAttributeUsesRawValue()
    {
        Assert.Equal(new MetricValue("Power-On Hours", 0x1234, null, null), SmartCollector.CreateAttribute(0x09, 0x1234));
        Assert.Equal(new MetricValue("SMART AA", null, null, null), SmartCollector.CreateAttribute(0xAA, null));
    }
}
