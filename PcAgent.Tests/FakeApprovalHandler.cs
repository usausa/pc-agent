namespace PcAgent;

using PcAgent.Agent;

internal sealed class FakeApprovalHandler(bool approved) : IToolApprovalHandler
{
    public List<(string Name, string Arguments, IReadOnlyList<string> Details)> Requests { get; } = [];

    public ValueTask<bool> ApproveAsync(string toolName, string arguments, IReadOnlyList<string> details, CancellationToken cancellationToken)
    {
        Requests.Add((toolName, arguments, details));
        return ValueTask.FromResult(approved);
    }
}
