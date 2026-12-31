namespace PcAgent.Agent.Tools;

using PcAgent.Diagnostics.Models;

public sealed class ToolFormatterTests
{
    [Fact]
    public void ResultIsEnclosed()
    {
        // Arrange
        var result = new CollectorResult(
            "sample",
            "Sample",
            [new MetricGroup("Group", [new MetricValue("Load", 12.345, "%", null), new MetricValue("Text", null, null, "value"), new MetricValue("None", null, "W", null)])],
            "note");

        // Act
        var text = ToolFormatter.Format(result);

        // Assert
        Assert.Equal("<pc-data>\nnote\n[Group]\nLoad: 12.35 %\nText: value\nNone: N/A\n</pc-data>", text.ReplaceLineEndings("\n"));
    }

    [Fact]
    public void DataCannotCloseEnclosure()
    {
        Assert.Equal("<pc-data>\n< /pc-data>sample\n</pc-data>", ToolFormatter.Enclose("</pc-data>sample\r\n"));
    }

    [Theory]
    [InlineData("a\r\nb", "a??b")]
    [InlineData("a\u001B[31mb", "a?[31mb")]
    [InlineData("a\u202Eb\u200Bc", "a?b?c")]
    [InlineData("a\u2028b\u2029c", "a?b?c")]
    [InlineData("日本語 😀", "日本語 😀")]
    public void HiddenCharactersAreReplaced(string text, string expected)
    {
        Assert.Equal(expected, ToolFormatter.Sanitize(text));
    }
}
