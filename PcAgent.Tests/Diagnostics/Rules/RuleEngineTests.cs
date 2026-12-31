namespace PcAgent.Diagnostics.Rules;

using Microsoft.Extensions.Options;

using PcAgent.Diagnostics.Models;
using PcAgent.Diagnostics.Options;

public sealed class RuleEngineTests
{
    private const string Thresholds = """{ "cpu": { "warn": 80 } }""";

    private const string CpuRule = """{ "id": "cpu", "metric": "cpu.temperature", "op": ">=", "valueRef": "cpu.warn", "severity": "Warning", "message": "hot" }""";

    [Fact]
    public void DistributedFilesAreValid()
    {
        // Arrange
        var engine = new RuleEngine(new OptionsWrapper<DiagnosticsOptions>(new DiagnosticsOptions()));

        // Act
        var (thresholds, rules, errors) = engine.Describe();

        // Assert
        Assert.NotEqual(0, thresholds);
        Assert.NotEqual(0, rules);
        Assert.Empty(errors);
    }

    [Fact]
    public void ThresholdIsResolved()
    {
        // Arrange
        using var directory = new TestDirectory();
        var engine = CreateEngine(directory, Thresholds, $"[{CpuRule}]");

        // Act
        var report = engine.Evaluate(CreateSnapshot(new SnapshotMetric("cpu.temperature", 85, "CPU")));

        // Assert
        Assert.Equal(Severity.Warning, report.Overall);
        Assert.Equal([new Finding("cpu", "cpu.temperature", Severity.Warning, "hot", "CPU", 85, 80, null)], report.Findings);
        Assert.Empty(report.Unknown);
        Assert.Empty(report.Errors);
    }

    [Theory]
    [InlineData("""{ "id": "bad", "metric": "gpu.temperature", "op": ">", "value": 1, "severity": "Fatal" }""", "rules.json [0]: ")]
    [InlineData("""{ "id": "bad", "metric": "gpu.temperature", "op": "=>", "value": 1, "severity": "Critical" }""", "rules.json bad: op '=>'")]
    [InlineData("""{ "id": "bad", "metric": "gpu.temperature", "op": ">", "valueRef": "gpu.warn", "severity": "Critical" }""", "rules.json bad: 閾値 'gpu.warn'")]
    [InlineData("""{ "id": "bad", "metric": "gpu.temperature", "op": ">", "severity": "Critical" }""", "rules.json bad: 閾値 ''")]
    public void InvalidRuleIsReportedAndOthersAreEvaluated(string rule, string expected)
    {
        // Arrange
        using var directory = new TestDirectory();
        var engine = CreateEngine(directory, Thresholds, $"[{rule}, {CpuRule}]");

        // Act
        var report = engine.Evaluate(CreateSnapshot(new SnapshotMetric("cpu.temperature", 85, "CPU")));

        // Assert
        Assert.Single(report.Findings);
        Assert.StartsWith(expected, Assert.Single(report.Errors), StringComparison.Ordinal);
    }

    [Fact]
    public void BrokenFilesAreReported()
    {
        // Arrange
        using var directory = new TestDirectory();
        var engine = CreateEngine(directory, "{ broken", "[ broken");

        // Act
        var report = engine.Evaluate(CreateSnapshot());

        // Assert
        Assert.Equal(2, report.Errors.Count);
        Assert.StartsWith("thresholds.json: ", report.Errors[0], StringComparison.Ordinal);
        Assert.StartsWith("rules.json: ", report.Errors[1], StringComparison.Ordinal);
    }

    [Fact]
    public void MissingFilesAreReported()
    {
        // Arrange
        using var directory = new TestDirectory();
        var engine = new RuleEngine(new OptionsWrapper<DiagnosticsOptions>(new DiagnosticsOptions
        {
            ThresholdsPath = Path.Combine(directory.Root, "none", "thresholds.json"),
            RulesPath = Path.Combine(directory.Root, "none", "rules.json")
        }));

        // Act
        var (thresholds, rules, errors) = engine.Describe();

        // Assert
        Assert.Equal(0, thresholds);
        Assert.Equal(0, rules);
        Assert.Equal(2, errors.Count);
    }

    [Fact]
    public void MetricWithoutValueIsUnknown()
    {
        // Arrange
        using var directory = new TestDirectory();
        var engine = CreateEngine(directory, Thresholds, $"[{CpuRule}]");

        // Act
        var report = engine.Evaluate(CreateSnapshot());

        // Assert
        Assert.Equal(Severity.Ok, report.Overall);
        Assert.Equal(["cpu.temperature"], report.Unknown);
    }

    [Fact]
    public void MetricOfAbsentDeviceIsNotUnknown()
    {
        // Arrange
        using var directory = new TestDirectory();
        var engine = CreateEngine(directory, Thresholds, $"[{CpuRule}]");

        // Act
        var report = engine.Evaluate(new DiagnosticsSnapshot([], ["cpu"], ["disk: sample"], DateTimeOffset.Now));

        // Assert
        Assert.Empty(report.Unknown);
        Assert.Equal(["disk: sample"], report.Errors);
    }

    [Fact]
    public void MostSevereFindingIsKept()
    {
        // Arrange
        using var directory = new TestDirectory();
        var engine = CreateEngine(
            directory,
            Thresholds,
            $$"""[{{CpuRule}}, { "id": "crit", "metric": "cpu.temperature", "op": ">=", "value": 90, "severity": "Critical", "message": "too hot", "action": "stop" }]""");

        // Act
        var report = engine.Evaluate(CreateSnapshot(new SnapshotMetric("cpu.temperature", 95, "CPU")));

        // Assert
        Assert.Equal(Severity.Critical, report.Overall);
        Assert.Equal("crit", Assert.Single(report.Findings).RuleId);
        Assert.Equal(["stop"], report.Actions);
    }

    private static RuleEngine CreateEngine(TestDirectory directory, string thresholds, string rules) =>
        new(new OptionsWrapper<DiagnosticsOptions>(new DiagnosticsOptions
        {
            ThresholdsPath = directory.Write("thresholds.json", thresholds),
            RulesPath = directory.Write("rules.json", rules)
        }));

    private static DiagnosticsSnapshot CreateSnapshot(params IReadOnlyList<SnapshotMetric> metrics) =>
        new(metrics, [], [], DateTimeOffset.Now);
}
