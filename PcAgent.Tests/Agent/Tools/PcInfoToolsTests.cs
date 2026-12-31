namespace PcAgent.Agent.Tools;

using Microsoft.Extensions.AI;

using PcAgent.Diagnostics.Models;

public sealed class PcInfoToolsTests
{
    [Fact]
    public async Task TokenIsPassedToCollector()
    {
        // Arrange
        using var source = new CancellationTokenSource();
        var received = CancellationToken.None;
        var tools = new PcInfoTools(
        [
            new FakeCollector("cpu", x =>
            {
                received = x;
                return new CollectorResult("cpu", "CPU", [], null);
            })
        ]);
        var function = AIFunctionFactory.Create(tools.GetPcInfo);

        // Act
        await function.InvokeAsync(new AIFunctionArguments { ["category"] = "cpu" }, source.Token);

        // Assert
        Assert.Equal(source.Token, received);
        Assert.Equal(["category"], function.JsonSchema.GetProperty("properties").EnumerateObject().Select(static x => x.Name));
    }

    [Fact]
    public async Task UnknownCategoryIsReported()
    {
        // Arrange
        var tools = new PcInfoTools([FakeCollector.Create("cpu"), FakeCollector.Create("gpu")]);

        // Act
        var text = await tools.GetPcInfo("none", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal("Unknown category: none. Available: cpu, gpu", text);
    }
}
