namespace PcAgent.Diagnostics;

using PcAgent.Diagnostics.Models;

public sealed class SnapshotBuilderTests
{
    [Fact]
    public async Task FailedCollectorIsReportedAndOthersContinue()
    {
        // Arrange
        var builder = new SnapshotBuilder(
        [
            new FakeCollector("disk", static _ => throw new InvalidOperationException("sample")),
            FakeCollector.Create("cpu", new MetricGroup("CPU", [Temperature("CPU Package", 60)]))
        ]);

        // Act
        var snapshot = await builder.BuildAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal([new SnapshotMetric("cpu.temperature", 60, "CPU")], snapshot.Metrics);
        Assert.Equal(["disk: sample"], snapshot.Errors);
    }

    [Fact]
    public async Task CancellationIsThrown()
    {
        // Arrange
        using var source = new CancellationTokenSource();
        await source.CancelAsync();
        var builder = new SnapshotBuilder([new FakeCollector("cpu", static x => throw new OperationCanceledException(x))]);

        // Act
        var exception = await Record.ExceptionAsync(() => builder.BuildAsync(source.Token));

        // Assert
        Assert.IsType<OperationCanceledException>(exception);
    }

    [Fact]
    public async Task CpuTemperatureExcludesMarginAndOffsetValues()
    {
        // Arrange
        var builder = new SnapshotBuilder(
        [
            FakeCollector.Create(
                "cpu",
                new MetricGroup("CPU", [Temperature("CPU Core #1 Distance to TjMax", 90), Temperature("Core (Tctl)", 80), Temperature("Core (Tdie)", 70)]))
        ]);

        // Act
        var snapshot = await builder.BuildAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal([new SnapshotMetric("cpu.temperature", 70, "CPU")], snapshot.Metrics);
    }

    [Fact]
    public async Task ZeroTemperatureIsIgnored()
    {
        // Arrange
        var builder = new SnapshotBuilder([FakeCollector.Create("cpu", new MetricGroup("CPU", [Temperature("CPU Package", 0)]))]);

        // Act
        var snapshot = await builder.BuildAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Empty(snapshot.Metrics);
        Assert.Empty(snapshot.Absent);
    }

    [Fact]
    public async Task GpuTemperatureIsCore()
    {
        // Arrange
        var builder = new SnapshotBuilder(
        [
            FakeCollector.Create("gpu", new MetricGroup("GPU", [Temperature("GPU Core", 60), Temperature("GPU Hot Spot", 95)]))
        ]);

        // Act
        var snapshot = await builder.BuildAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal([new SnapshotMetric("gpu.temperature", 60, "GPU")], snapshot.Metrics);
    }

    [Fact]
    public async Task MemoryLoadExcludesVirtualMemory()
    {
        // Arrange
        var builder = new SnapshotBuilder(
        [
            FakeCollector.Create(
                "memory",
                new MetricGroup("Virtual Memory", [new MetricValue("Memory", 95, "%", null)]),
                new MetricGroup("Total Memory", [new MetricValue("Memory Used", 99, "GB", null), new MetricValue("Memory", 40, "%", null)]))
        ]);

        // Act
        var snapshot = await builder.BuildAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal([new SnapshotMetric("memory.loadPercent", 40, "Total Memory")], snapshot.Metrics);
    }

    [Fact]
    public async Task OnlyFixedDrivesAreEvaluated()
    {
        // Arrange
        var builder = new SnapshotBuilder(
        [
            FakeCollector.Create("system", Drive("C", "Fixed", 50), Drive("D", "CDRom", 100), Drive("E", "Removable", 99))
        ]);

        // Act
        var snapshot = await builder.BuildAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal([new SnapshotMetric("system.diskUsedPercent", 50, "Drive C")], snapshot.Metrics);
    }

    [Fact]
    public async Task DeviceWithoutGroupsIsAbsent()
    {
        // Arrange
        var builder = new SnapshotBuilder(
        [
            FakeCollector.Create("battery"),
            new FakeCollector("smart", static _ => new CollectorResult("smart", "smart", [], "note"))
        ]);

        // Act
        var snapshot = await builder.BuildAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(["battery"], snapshot.Absent);
    }

    private static MetricValue Temperature(string name, double value) => new(name, value, "°C", null);

    private static MetricGroup Drive(string name, string type, double used) =>
        new($"Drive {name}", [new MetricValue("Type", null, null, type), new MetricValue("Used", used, "%", null)]);
}
