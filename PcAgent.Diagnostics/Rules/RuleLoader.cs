namespace PcAgent.Diagnostics.Rules;

using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

internal sealed record RuleSet(IReadOnlyDictionary<string, double> Thresholds, IReadOnlyList<RuleDefinition> Rules, IReadOnlyList<string> Errors);

// thresholds.json / rules.json を読み込む。呼び出すたびに読み直すため、外部ファイルの変更が即反映される。
internal static class RuleLoader
{
    private static readonly string[] Operators = ["<", "<=", ">", ">=", "==", "!="];

    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        Converters = { new JsonStringEnumConverter() },
    };

    public static RuleSet Load(string thresholdsPath, string rulesPath)
    {
        var errors = new List<string>();
        var thresholds = LoadThresholds(thresholdsPath, errors);
        var rules = LoadRules(rulesPath, thresholds, errors);
        return new RuleSet(thresholds, rules, errors);
    }

    private static Dictionary<string, double> LoadThresholds(string path, List<string> errors)
    {
        var result = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
        var nested = Read<Dictionary<string, Dictionary<string, double>>>(path, errors);
        if (nested is not null)
        {
            foreach (var (group, entries) in nested)
            {
                foreach (var (key, value) in entries)
                {
                    result[group + "." + key] = value;
                }
            }
        }

        return result;
    }

    private static List<RuleDefinition> LoadRules(string path, Dictionary<string, double> thresholds, List<string> errors)
    {
        var rules = new List<RuleDefinition>();
        var file = Path.GetFileName(path);
        foreach (var (index, element) in (Read<List<JsonElement>>(path, errors) ?? []).Index())
        {
            try
            {
                if ((element.Deserialize<RuleDefinition>(Options) is { } rule) && Resolve(file, rule, thresholds, errors))
                {
                    rules.Add(rule);
                }
            }
            catch (JsonException ex)
            {
                errors.Add($"{file} [{index.ToString(CultureInfo.InvariantCulture)}]: {ex.Message}");
            }
        }

        return rules;
    }

    private static bool Resolve(string file, RuleDefinition rule, Dictionary<string, double> thresholds, List<string> errors)
    {
        if (!Operators.Contains(rule.Op, StringComparer.Ordinal))
        {
            errors.Add($"{file} {rule.Id}: op '{rule.Op}' は使えません。");
            return false;
        }

        if (rule.Value is null)
        {
            if (String.IsNullOrEmpty(rule.ValueRef) || !thresholds.TryGetValue(rule.ValueRef, out var threshold))
            {
                errors.Add($"{file} {rule.Id}: 閾値 '{rule.ValueRef}' が見つかりません。");
                return false;
            }

            rule.Value = threshold;
        }

        return true;
    }

    private static T? Read<T>(string path, List<string> errors)
        where T : class
    {
        try
        {
            return JsonSerializer.Deserialize<T>(File.ReadAllText(path), Options);
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            errors.Add($"{Path.GetFileName(path)}: {ex.Message}");
            return null;
        }
    }
}
