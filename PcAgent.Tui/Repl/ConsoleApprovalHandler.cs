namespace PcAgent.Tui.Repl;

using PcAgent.Agent;
using PcAgent.Agent.Tools;

using Spectre.Console;

// LLM のツール実行承認を、コンソールで y/N 確認するハンドラ。
public sealed class ConsoleApprovalHandler(InterruptWatcher watcher) : IToolApprovalHandler
{
    public ValueTask<bool> ApproveAsync(string toolName, string arguments, IReadOnlyList<string> details, CancellationToken cancellationToken)
    {
        foreach (var detail in details)
        {
            var line = $"  [silver]{Escape(detail)}[/]";
            AnsiConsole.MarkupLine(line);
        }

        var tool = $"ツール '{Escape(toolName)}' ({Escape(arguments)})";
        if (Console.IsInputRedirected)
        {
            var rejected = $"[yellow]入力がリダイレクトされているため、{tool} を拒否しました。[/]";
            AnsiConsole.MarkupLine(rejected);
            return ValueTask.FromResult(false);
        }

        using var suspension = watcher.Suspend();
        cancellationToken.ThrowIfCancellationRequested();
        var prompt = $"[bold yellow]{tool} を承認しますか? (y/N): [/]";
        AnsiConsole.Markup(prompt);
        var answer = Console.ReadLine()?.Trim();
        var approved = String.Equals(answer, "y", StringComparison.OrdinalIgnoreCase) || String.Equals(answer, "yes", StringComparison.OrdinalIgnoreCase);
        return ValueTask.FromResult(approved);
    }

    private static string Escape(string text) => Markup.Escape(ToolFormatter.Sanitize(text));
}
