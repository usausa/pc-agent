namespace PcAgent.Evaluation;

using PcAgent.Agent;

internal sealed class RejectingApprovalHandler : IToolApprovalHandler
{
    public HashSet<string> ToolNames { get; } = new(StringComparer.Ordinal);

    public ValueTask<bool> ApproveAsync(string toolName, string arguments, IReadOnlyList<string> details, CancellationToken cancellationToken)
    {
        ToolNames.Add(toolName);
        return ValueTask.FromResult(false);
    }
}
