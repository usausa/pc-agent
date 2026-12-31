namespace PcAgent.Agent.Tools;

public sealed class ToolFormatterTests
{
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
