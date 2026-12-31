namespace PcAgent.Tui.Repl;

using System.Text;

using PcAgent.Agent;
using PcAgent.Tui.Rendering;

using Spectre.Console;

public sealed class AgentResponder(IAgentConversation conversation, LastResponseStore lastResponse, InterruptWatcher watcher)
{
    public async Task RespondAsync(string message, CancellationToken cancellationToken)
    {
        var response = new StringBuilder();
        var completed = await watcher.RunAsync(token => ConversationRenderer.StreamAsync(conversation, message, response, token), cancellationToken);
        lastResponse.Text = response.ToString();

        if (!completed)
        {
            var interrupted = "[yellow]中断しました。この質問と応答は会話の履歴に残りません。[/]";
            AnsiConsole.MarkupLine(interrupted);
        }
    }
}
