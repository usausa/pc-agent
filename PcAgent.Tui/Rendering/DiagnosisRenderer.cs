namespace PcAgent.Tui.Rendering;

using System.Globalization;

using PcAgent.Diagnostics.Models;

using Spectre.Console;

// 診断レポートを Spectre で表示する(box-drawing 罫線なし・ハイフン区切り・絵文字ステータス)。
internal static class DiagnosisRenderer
{
    public static void Render(DiagnosisReport report)
    {
        var count = report.Findings.Count.ToString(CultureInfo.InvariantCulture);
        var overall = $"[bold]{Icon(report)} 診断結果: {Text(report.Overall)}[/]  [silver]({count} 件)[/]";
        AnsiConsole.MarkupLine(overall);
        Separator.Line(48);

        if (report.Findings.Count == 0)
        {
            var ok = IsComplete(report)
                ? "  [green]:check_mark_button: 問題は見つかりませんでした[/]"
                : "  [yellow]:warning: 評価できた範囲では、問題は見つかりませんでした[/]";
            AnsiConsole.MarkupLine(ok);
        }

        foreach (var finding in report.Findings)
        {
            AnsiConsole.MarkupLine(FormatFinding(finding));
        }

        if (report.Unknown.Count > 0)
        {
            var unknown = $"  [yellow]:warning: 値がなく評価できない項目: {Markup.Escape(String.Join(", ", report.Unknown))}[/]";
            AnsiConsole.MarkupLine(unknown);
        }

        foreach (var error in report.Errors)
        {
            var line = $"  [red]:cross_mark: {Markup.Escape(error)}[/]";
            AnsiConsole.MarkupLine(line);
        }

        if (report.Actions.Count > 0)
        {
            Separator.Line(48);
            var head = "[silver]推奨アクション:[/]";
            AnsiConsole.MarkupLine(head);
            foreach (var action in report.Actions)
            {
                var line = $"  [silver]- {Markup.Escape(action)}[/]";
                AnsiConsole.MarkupLine(line);
            }
        }
    }

    public static void RenderSummary(DiagnosisReport report)
    {
        var crit = report.Findings.Count(static f => f.Severity == Severity.Critical).ToString(CultureInfo.InvariantCulture);
        var warn = report.Findings.Count(static f => f.Severity == Severity.Warning).ToString(CultureInfo.InvariantCulture);
        var info = report.Findings.Count(static f => f.Severity == Severity.Info).ToString(CultureInfo.InvariantCulture);
        var line = $"{Icon(report)} [bold]{Text(report.Overall)}[/]  [red]{crit} crit[/] / [yellow]{warn} warn[/] / [blue]{info} info[/]";
        if (!IsComplete(report))
        {
            var unknown = report.Unknown.Count.ToString(CultureInfo.InvariantCulture);
            var error = report.Errors.Count.ToString(CultureInfo.InvariantCulture);
            line += $" / [yellow]{unknown} unknown[/] / [red]{error} error[/]";
        }

        AnsiConsole.MarkupLine(line);
    }

    private static bool IsComplete(DiagnosisReport report) => (report.Unknown.Count == 0) && (report.Errors.Count == 0);

    private static string FormatFinding(Finding finding)
    {
        var actual = finding.Actual.ToString("0.##", CultureInfo.InvariantCulture);
        var threshold = finding.Threshold.ToString("0.##", CultureInfo.InvariantCulture);
        var detail = $"{finding.Metric} = {actual}, 閾値 {threshold}";
        return $"  {Icon(finding.Severity)} [white]{Markup.Escape(finding.Source)}[/]  [silver][[{Markup.Escape(detail)}]][/]  {Markup.Escape(finding.Message)}";
    }

    private static string Icon(DiagnosisReport report) =>
        (report.Overall == Severity.Ok) && !IsComplete(report) ? "[yellow]:warning:[/]" : Icon(report.Overall);

    private static string Icon(Severity severity) => severity switch
    {
        Severity.Critical => "[red]:cross_mark:[/]",
        Severity.Warning => "[yellow]:warning:[/]",
        Severity.Info => "[blue]:information:[/]",
        _ => "[green]:check_mark_button:[/]",
    };

    private static string Text(Severity severity) => severity switch
    {
        Severity.Critical => "Critical",
        Severity.Warning => "Warning",
        Severity.Info => "Info",
        _ => "OK",
    };
}
