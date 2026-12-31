namespace PcAgent.Tui.Rendering;

using PcAgent.Diagnostics.Models;

[Collection<ConsoleGroup>]
public sealed class DiagnosisRendererTests
{
    [Fact]
    public void CompleteReportShowsNoProblem()
    {
        // Arrange
        using var console = new ConsoleCapture();

        // Act
        DiagnosisRenderer.Render(CreateReport([], []));
        DiagnosisRenderer.RenderSummary(CreateReport([], []));

        // Assert
        Assert.Contains("✅ 問題は見つかりませんでした", console.Output, StringComparison.Ordinal);
        Assert.DoesNotContain("⚠", console.Output, StringComparison.Ordinal);
        Assert.DoesNotContain("unknown", console.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void UnknownMetricsAndErrorsAreShown()
    {
        // Arrange
        using var console = new ConsoleCapture();
        var report = CreateReport(["cpu.temperature", "gpu.temperature"], ["disk: [sample]"]);

        // Act
        DiagnosisRenderer.Render(report);
        DiagnosisRenderer.RenderSummary(report);

        // Assert
        Assert.DoesNotContain("✅", console.Output, StringComparison.Ordinal);
        Assert.Contains("評価できた範囲では、問題は見つかりませんでした", console.Output, StringComparison.Ordinal);
        Assert.Contains("値がなく評価できない項目: cpu.temperature, gpu.temperature", console.Output, StringComparison.Ordinal);
        Assert.Contains("disk: [sample]", console.Output, StringComparison.Ordinal);
        Assert.Contains("2 unknown / 1 error", console.Output, StringComparison.Ordinal);
    }

    private static DiagnosisReport CreateReport(IReadOnlyList<string> unknown, IReadOnlyList<string> errors) =>
        new(DateTimeOffset.Now, Severity.Ok, [], [], unknown, errors);
}
