namespace PcAgent.Tui.Repl;

using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

using PcAgent.Agent;
using PcAgent.Agent.Tools;
using PcAgent.Diagnostics.Collectors;

using Spectre.Console;

// Markdown(frontmatter + 本文)から生成されるカスタム /コマンド。
// 本文中の $ARGUMENTS/$1.. ・@collector ・!`cmd` を 1 回だけ走査して展開し、エージェントへ送る。引数と収集した値は走査しない。
public sealed partial class CustomCommand : ISlashCommand
{
    private readonly string body;
    private readonly IReadOnlyList<ICollector> collectors;
    private readonly ShellRunner shell;
    private readonly IAgentConversation conversation;
    private readonly AgentResponder responder;

    public CustomCommand(
        string name,
        string location,
        string description,
        string? argumentHint,
        string body,
        IReadOnlyList<ICollector> collectors,
        ShellRunner shell,
        IAgentConversation conversation,
        AgentResponder responder)
    {
        Name = name;
        Location = location;
        Description = description;
        ArgumentHint = argumentHint;
        this.body = body;
        this.collectors = collectors;
        this.shell = shell;
        this.conversation = conversation;
        this.responder = responder;
    }

    public string Name { get; }

    public string Location { get; }

    public string Description { get; }

    public string? ArgumentHint { get; }

    public async ValueTask ExecuteAsync(SlashCommandContext context, string arguments, CancellationToken cancellationToken)
    {
        var prompt = await ExpandAsync(arguments, cancellationToken);

        if (!conversation.IsConfigured)
        {
            var note = "[yellow]LLM 接続が未設定です。展開結果のみ表示します:[/]";
            AnsiConsole.MarkupLine(note);
            AnsiConsole.Write(new Text(prompt));
            AnsiConsole.WriteLine();
            return;
        }

        await responder.RespondAsync(prompt, cancellationToken);
    }

    private async Task<string> ExpandAsync(string arguments, CancellationToken cancellationToken)
    {
        var positional = arguments.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var expanded = new Dictionary<string, string>(StringComparer.Ordinal);
        var builder = new StringBuilder();
        var position = 0;
        foreach (Match match in Token().Matches(body))
        {
            if (!expanded.TryGetValue(match.Value, out var text))
            {
                text = await ExpandTokenAsync(match, arguments, positional, cancellationToken);
                expanded.Add(match.Value, text);
            }

            builder.Append(body, position, match.Index - position).Append(text);
            position = match.Index + match.Length;
        }

        return builder.Append(body, position, body.Length - position).ToString();
    }

    private async Task<string> ExpandTokenAsync(Match match, string arguments, string[] positional, CancellationToken cancellationToken)
    {
        if (match.Groups["command"] is { Success: true, Value: var command })
        {
            var output = await shell.CaptureAsync(command, $"/{Name}  {Location}", cancellationToken);
            return "\n[$ " + command + "]\n" + ToolFormatter.Enclose(output);
        }

        if (match.Groups["collector"] is { Success: true, Value: var name })
        {
            var collector = collectors.FirstOrDefault(c => String.Equals(c.Name, name, StringComparison.OrdinalIgnoreCase));
            return collector is null
                ? match.Value
                : "\n[参考情報: " + collector.DisplayName + "]\n" + CollectorText.ToText(await collector.CollectAsync(cancellationToken));
        }

        if (match.Groups["number"] is { Success: true } group)
        {
            return Int32.TryParse(group.ValueSpan, NumberStyles.None, CultureInfo.InvariantCulture, out var number) && (number <= positional.Length)
                ? positional[number - 1]
                : match.Value;
        }

        return arguments;
    }

    [GeneratedRegex(@"\$(?:ARGUMENTS|(?<number>[1-9][0-9]*))|@(?<collector>[A-Za-z][A-Za-z0-9_.\-]*)|!`(?<command>[^`]+)`")]
    private static partial Regex Token();
}
