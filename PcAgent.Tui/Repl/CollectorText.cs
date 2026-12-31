namespace PcAgent.Tui.Repl;

using PcAgent.Agent.Tools;
using PcAgent.Diagnostics.Models;

// CollectorResult を、エージェントへ注入する用のプレーンテキストへ整形する。
internal static class CollectorText
{
    public static string ToText(CollectorResult result) => ToolFormatter.Format(result);
}
