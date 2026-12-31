namespace PcAgent.Agent.Tools;

using System.ComponentModel;
using System.Globalization;

using Microsoft.Extensions.AI;

using PcAgent.Diagnostics.Actions;

// 修復系ツール。ApprovalRequiredAIFunction でラップされ、承認後にのみ実行される。
public static class MaintenanceTools
{
    private const int MaxPlanItems = 5;

    [Description("一時ファイル(%TEMP%)を削除します。実行には承認が必要です。")]
    public static string CleanTemporaryFiles()
    {
        var result = MaintenanceService.Execute(MaintenanceService.PlanTemp());
        return Format(result);
    }

    [Description("指定ルート配下の Visual Studio プロジェクトの bin/obj を削除します。実行には承認が必要です。")]
    public static string CleanBinObj([Description("探索ルートフォルダの絶対パス")] string root)
    {
        if (String.IsNullOrWhiteSpace(root) || !Path.IsPathFullyQualified(root))
        {
            return "root に絶対パスを指定してください。";
        }

        var result = MaintenanceService.Execute(MaintenanceService.PlanBinObj([Path.GetFullPath(root)]));
        return Format(result);
    }

    internal static IReadOnlyList<string> DescribePlan(FunctionCallContent call)
    {
        switch (call.Name)
        {
            case nameof(CleanTemporaryFiles):
                return Describe(Path.GetTempPath(), MaintenanceService.PlanTemp());
            case nameof(CleanBinObj):
                var root = (call.Arguments is { } arguments) && arguments.TryGetValue("root", out var value) ? value?.ToString() : null;
                if (String.IsNullOrWhiteSpace(root) || !Path.IsPathFullyQualified(root))
                {
                    return [];
                }

                var path = Path.GetFullPath(root);
                return Describe(path, MaintenanceService.PlanBinObj([path]));
            default:
                return [];
        }
    }

    private static List<string> Describe(string root, CleanupPlan plan)
    {
        var lines = new List<string>
        {
            String.Create(CultureInfo.InvariantCulture, $"{root}: {plan.Items.Count} 件 / 合計 {Megabytes(plan.TotalBytes):F1} MB"),
        };
        lines.AddRange(plan.Items.Take(MaxPlanItems).Select(static x => String.Create(CultureInfo.InvariantCulture, $"  {x.Path} ({Megabytes(x.Bytes):F1} MB)")));
        if (plan.Items.Count > MaxPlanItems)
        {
            lines.Add(String.Create(CultureInfo.InvariantCulture, $"  ... 他 {plan.Items.Count - MaxPlanItems} 件"));
        }

        return lines;
    }

    private static string Format(CleanupResult result) =>
        String.Create(CultureInfo.InvariantCulture, $"deleted {result.Deleted}, failed {result.Failed}, freed {Megabytes(result.BytesFreed):F1} MB");

    private static double Megabytes(long bytes) => bytes / (1024.0 * 1024.0);
}
