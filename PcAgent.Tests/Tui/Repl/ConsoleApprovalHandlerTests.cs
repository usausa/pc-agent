namespace PcAgent.Tui.Repl;

[Collection<ConsoleGroup>]
public sealed class ConsoleApprovalHandlerTests
{
    [Fact]
    public async Task RedirectedInputIsRejected()
    {
        // Arrange
        Assert.SkipUnless(Console.IsInputRedirected, "The input is not redirected.");
        using var console = new ConsoleCapture();
        var handler = new ConsoleApprovalHandler(new InterruptWatcher());

        // Act
        var approved = await handler.ApproveAsync("CleanBinObj", "root=C:\\[a]\u001B[2J", ["C:\\[a]: 1 件", "\u202Efile"], TestContext.Current.CancellationToken);

        // Assert
        Assert.False(approved);
        Assert.Contains("ツール 'CleanBinObj' (root=C:\\[a]?[2J) を拒否しました", console.Output, StringComparison.Ordinal);
        Assert.Contains("C:\\[a]: 1 件", console.Output, StringComparison.Ordinal);
        Assert.Contains("?file", console.Output, StringComparison.Ordinal);
    }
}
