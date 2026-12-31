namespace PcAgent.Tui.Repl;

using System.Globalization;

using Microsoft.Extensions.Options;

using PcAgent.Agent;
using PcAgent.Diagnostics.Actions;
using PcAgent.Diagnostics.Options;

using Spectre.Console;

// ! コマンドのシェル実行。ユーザー起動のため直接実行し、出力を取り込む。Actions:AllowShell で制御。
public sealed class ShellRunner(IOptions<ActionsOptions> options, IToolApprovalHandler approvalHandler)
{
    public async Task RunAsync(string command, CancellationToken cancellationToken)
    {
        if (String.IsNullOrWhiteSpace(command))
        {
            return;
        }

        if (!options.Value.AllowShell)
        {
            var disabled = "[yellow]シェル実行は無効です(Actions:AllowShell=false)。[/]";
            AnsiConsole.MarkupLine(disabled);
            return;
        }

        var result = await ExecuteAsync(command, cancellationToken);
        if (result.ExitCode is null)
        {
            var timedOut = $"[yellow]{Markup.Escape(TimeoutMessage())}[/]";
            AnsiConsole.MarkupLine(timedOut);
            return;
        }

        if (result.Output.Length > 0)
        {
            AnsiConsole.Write(new Text(result.Output));
        }

        if (result.Error.Length > 0)
        {
            AnsiConsole.Write(new Text(result.Error, new Style(foreground: Color.Red)));
        }
    }

    // 承認を得てから実行し、出力を文字列として取り込む(カスタムコマンドの !`cmd` 展開用)。
    public async Task<string> CaptureAsync(string command, string source, CancellationToken cancellationToken)
    {
        if (String.IsNullOrWhiteSpace(command))
        {
            return string.Empty;
        }

        if (!options.Value.AllowShell)
        {
            return "(シェル実行は無効: Actions:AllowShell=false)";
        }

        if (!await approvalHandler.ApproveAsync("シェル", command, [source], cancellationToken))
        {
            return "(承認されなかったため、実行していません)";
        }

        var result = await ExecuteAsync(command, cancellationToken);
        return result.ExitCode is null ? TimeoutMessage() : result.Output + result.Error;
    }

    private Task<ShellResult> ExecuteAsync(string command, CancellationToken cancellationToken) =>
        ShellExecutor.ExecuteAsync(command, options.Value.Shell.TimeoutSeconds, searchCurrentDirectory: true, cancellationToken);

    private string TimeoutMessage() =>
        String.Create(CultureInfo.InvariantCulture, $"コマンドが {options.Value.Shell.TimeoutSeconds} 秒以内に終了しなかったため中断しました(Actions:Shell:TimeoutSeconds)。");
}
