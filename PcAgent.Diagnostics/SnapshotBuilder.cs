namespace PcAgent.Diagnostics;

using System.Diagnostics;

using PcAgent.Diagnostics.Collectors;
using PcAgent.Diagnostics.Models;

// 収集結果から診断用メトリクス(path → 値)のスナップショットを構築する。
public sealed class SnapshotBuilder(IEnumerable<ICollector> collectors)
{
    public async Task<DiagnosticsSnapshot> BuildAsync(CancellationToken cancellationToken)
    {
        using var activity = DiagnosticsTelemetry.Source.StartActivity("diagnostics.snapshot");
        var stopwatch = Stopwatch.StartNew();

        var metrics = new List<SnapshotMetric>();
        var absent = new List<string>();
        var errors = new List<string>();
        foreach (var collector in collectors)
        {
            try
            {
                var result = await collector.CollectAsync(cancellationToken).ConfigureAwait(false);
                DiagnosticsMetrics.Collections.Add(1);
                Extract(collector.Name, result, metrics);
                if ((result.Groups.Count == 0) && String.IsNullOrEmpty(result.Note))
                {
                    absent.Add(collector.Name);
                }
            }
#pragma warning disable CA1031
            catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
#pragma warning restore CA1031
            {
                errors.Add($"{collector.Name}: {ex.Message}");
            }
        }

        activity?.SetTag("metric.count", metrics.Count);
        DiagnosticsMetrics.SnapshotDuration.Record(stopwatch.Elapsed.TotalMilliseconds);
        return new DiagnosticsSnapshot(metrics, absent, errors, DateTimeOffset.Now);
    }

    private static void Extract(string collector, CollectorResult result, List<SnapshotMetric> metrics)
    {
        switch (collector)
        {
            case "cpu":
                AddMax(metrics, result, "cpu.temperature", static (_, value) => IsCpuTemperature(value));
                break;
            case "gpu":
                AddMax(metrics, result, "gpu.temperature", static (_, value) => IsTemperature(value) && (value.Name == "GPU Core"));
                break;
            case "memory":
                AddMax(metrics, result, "memory.loadPercent", static (group, value) => (group.Name == "Total Memory") && (value.Name == "Memory") && (value.Unit == "%"));
                break;
            case "disk":
                AddPerGroup(metrics, result, "disk.temperature", "Temperature");
                break;
            case "smart":
                AddPerGroup(metrics, result, "smart.criticalWarning", "Critical Warning");
                AddPerGroup(metrics, result, "smart.mediaErrors", "Media Errors");
                AddPerGroup(metrics, result, "smart.percentageUsed", "Percentage Used");
                AddPerGroup(metrics, result, "smart.availableSpare", "Available Spare");
                break;
            case "battery":
                AddPerGroup(metrics, result, "battery.degradation", "Degradation Level");
                break;
            case "system":
                foreach (var group in result.Groups)
                {
                    if (group.Name.StartsWith("Drive ", StringComparison.Ordinal) && IsFixedDrive(group))
                    {
                        AddNamedFromGroup(metrics, group, "system.diskUsedPercent", "Used");
                    }
                }

                break;
            default:
                break;
        }
    }

    private static bool IsCpuTemperature(MetricValue value) =>
        IsTemperature(value) &&
        (value.Name != "Core (Tctl)") &&
        !value.Name.EndsWith("Distance to TjMax", StringComparison.Ordinal);

    private static bool IsTemperature(MetricValue value) => (value.Unit == "°C") && (value.Value > 0.0);

    private static bool IsFixedDrive(MetricGroup group) =>
        group.Values.Any(static x => (x.Name == "Type") && (x.Text == nameof(DriveType.Fixed)));

    private static void AddPerGroup(List<SnapshotMetric> metrics, CollectorResult result, string path, string valueName)
    {
        foreach (var group in result.Groups)
        {
            AddNamedFromGroup(metrics, group, path, valueName);
        }
    }

    private static void AddNamedFromGroup(List<SnapshotMetric> metrics, MetricGroup group, string path, string valueName)
    {
        var value = group.Values.FirstOrDefault(v => String.Equals(v.Name, valueName, StringComparison.Ordinal));
        if (value?.Value is { } number)
        {
            metrics.Add(new SnapshotMetric(path, number, group.Name));
        }
    }

    private static void AddMax(List<SnapshotMetric> metrics, CollectorResult result, string path, Func<MetricGroup, MetricValue, bool> predicate)
    {
        double? max = null;
        var source = result.DisplayName;
        foreach (var group in result.Groups)
        {
            foreach (var value in group.Values)
            {
                if (predicate(group, value) && (value.Value is { } number) && ((max is null) || (number > max)))
                {
                    max = number;
                    source = group.Name;
                }
            }
        }

        if (max is { } maxValue)
        {
            metrics.Add(new SnapshotMetric(path, maxValue, source));
        }
    }
}
