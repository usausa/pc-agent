namespace PcAgent;

using System.Runtime.CompilerServices;

using PcAgent.Agent;

internal sealed class FakeConversation : IAgentConversation
{
    public string AgentName => "Fake";

    public string ModelName => "fake";

    public bool IsConfigured { get; init; } = true;

    public Func<string, string> Respond { get; init; } = static _ => "response";

    public List<string> Messages { get; } = [];

    public async IAsyncEnumerable<AgentEvent> SendAsync(string userMessage, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await Task.CompletedTask;

        Messages.Add(userMessage);
        yield return new TextDelta(Respond(userMessage));
        yield return new ResponseCompleted();
    }

    public void ResetConversation() => Messages.Clear();

    public ContextInfo GetContextInfo() => new(ModelName, 0, false, 0, 0, 0, 0, false, 0, 0, [], false, 0, 0);
}
