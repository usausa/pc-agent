namespace PcAgent.Tui;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using PcAgent.Diagnostics;
using PcAgent.Diagnostics.Collectors;
using PcAgent.Diagnostics.Models;
using PcAgent.Diagnostics.Options;
using PcAgent.Diagnostics.Rules;
using PcAgent.Tui.Commands;

using Smart.CommandLine.Hosting;

[Collection<ConsoleGroup>]
public sealed class CommandTests
{
    [Theory]
    [InlineData(1, "info", "-c", "none")]
    [InlineData(1, "info", "-c", "none", "--json")]
    [InlineData(0, "info", "-c", "cpu")]
    [InlineData(0, "info", "-c", "all", "--json")]
    [InlineData(0, "info")]
    public async Task UnknownCategoryIsError(int expected, params string[] args)
    {
        // Arrange
        using var console = new ConsoleCapture();

        // Act
        var exitCode = await RunAsync(args, FakeCollector.Create("cpu"));

        // Assert
        Assert.Equal(expected, exitCode);
    }

    [Theory]
    [InlineData(50, 0)]
    [InlineData(100, 1)]
    public async Task CriticalFindingIsError(double temperature, int expected)
    {
        // Arrange
        using var console = new ConsoleCapture();
        var collector = FakeCollector.Create("cpu", new MetricGroup("CPU", [new MetricValue("CPU Package", temperature, "°C", null)]));

        // Act
        var exitCode = await RunAsync(["diagnose"], collector);

        // Assert
        Assert.Equal(expected, exitCode);
    }

    [Fact]
    public async Task FailedCollectorIsError()
    {
        // Arrange
        using var console = new ConsoleCapture();

        // Act
        var exitCode = await RunAsync(["diagnose"], new FakeCollector("cpu", static _ => throw new InvalidOperationException("sample")));

        // Assert
        Assert.Equal(2, exitCode);
        Assert.Contains("cpu: sample", console.Output, StringComparison.Ordinal);
    }

    private static async Task<int> RunAsync(string[] args, ICollector collector)
    {
        var builder = CommandHost.CreateBuilder(args);
        builder.Services.AddSingleton<IOptions<DiagnosticsOptions>>(new OptionsWrapper<DiagnosticsOptions>(new DiagnosticsOptions()));
        builder.Services.AddSingleton(collector);
        builder.Services.AddSingleton<SnapshotBuilder>();
        builder.Services.AddSingleton<RuleEngine>();
        builder.ConfigureCommands(static commands =>
        {
            commands.AddCommand<InfoCommand>();
            commands.AddCommand<DiagnoseCommand>();
        });

        await using var host = builder.Build();
        return await host.RunAsync();
    }
}
