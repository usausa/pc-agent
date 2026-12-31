namespace PcAgent.Tui.Repl;

public sealed class FrontMatterTests
{
    [Fact]
    public void HeaderIsParsed()
    {
        // Act
        var document = FrontMatter.Parse("---\r\nname: check\r\ndescription: a: b\r\nargument-hint: <name>\r\n---\r\nline1\r\nline2\r\n");

        // Assert
        Assert.Equal(new FrontMatter.Document("check", "a: b", "<name>", "line1\nline2"), document);
    }

    [Fact]
    public void TextWithoutHeaderIsBody()
    {
        Assert.Equal(new FrontMatter.Document(string.Empty, string.Empty, null, "sample"), FrontMatter.Parse("sample\n"));
    }

    [Fact]
    public void UnclosedHeaderIsRejected()
    {
        Assert.Null(FrontMatter.Parse("---\nname: check\nsample"));
    }
}
