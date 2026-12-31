namespace PcAgent.Agent.Tools;

using System.Globalization;
using System.Text;

using PcAgent.Diagnostics.Models;

// 収集結果を LLM 向けの読みやすいテキストへ整形する。
public static class ToolFormatter
{
    public static string Format(CollectorResult result)
    {
        ArgumentNullException.ThrowIfNull(result);

        var builder = new StringBuilder();
        if (result.Note is { Length: > 0 })
        {
            builder.AppendLine(Sanitize(result.Note));
        }

        foreach (var group in result.Groups)
        {
            builder.Append('[').Append(Sanitize(group.Name)).Append(']').AppendLine();
            foreach (var value in group.Values)
            {
                builder.Append(Sanitize(value.Name)).Append(": ").AppendLine(Sanitize(FormatValue(value)));
            }
        }

        return Enclose(builder.ToString());
    }

    public static string Enclose(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        return "<pc-data>\n" + text.Replace("</", "< /", StringComparison.Ordinal).TrimEnd() + "\n</pc-data>";
    }

    public static string Sanitize(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        var builder = new StringBuilder(text.Length);
        foreach (var rune in text.EnumerateRunes())
        {
            builder.Append(IsHidden(rune) ? "?" : rune.ToString());
        }

        return builder.ToString();
    }

    private static bool IsHidden(Rune rune) => Rune.GetUnicodeCategory(rune) is
        UnicodeCategory.Control or
        UnicodeCategory.Format or
        UnicodeCategory.LineSeparator or
        UnicodeCategory.ParagraphSeparator;

    private static string FormatValue(MetricValue value)
    {
        if (value.Text is { Length: > 0 })
        {
            return value.Text;
        }

        if (value.Value is not { } number)
        {
            return "N/A";
        }

        var text = number.ToString("0.##", CultureInfo.InvariantCulture);
        return value.Unit is { Length: > 0 } unit ? $"{text} {unit}" : text;
    }
}
