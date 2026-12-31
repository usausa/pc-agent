namespace PcAgent;

using PcAgent.Diagnostics.Collectors;
using PcAgent.Diagnostics.Models;

internal sealed class FakeCollector(string name, Func<CancellationToken, CollectorResult> collect) : ICollector
{
    public string Name => name;

    public string DisplayName => name;

    public ValueTask<CollectorResult> CollectAsync(CancellationToken cancellationToken) => new(collect(cancellationToken));

    public static FakeCollector Create(string name, params IReadOnlyList<MetricGroup> groups) =>
        new(name, _ => new CollectorResult(name, name, groups, null));
}
