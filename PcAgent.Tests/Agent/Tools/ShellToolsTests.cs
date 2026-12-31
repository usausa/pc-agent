namespace PcAgent.Agent.Tools;

using Microsoft.Extensions.Options;

using PcAgent.Diagnostics.Options;

public sealed class ShellToolsTests
{
    [Fact]
    public async Task OutputIsEnclosed()
    {
        // Arrange
        var tools = CreateTools(30, "echo");

        // Act
        var text = await tools.RunShellCommand("echo sample", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal("<pc-data>\n$ echo sample (exit 0)\nsample\n</pc-data>", text);
    }

    [Theory]
    [InlineData("echo a & echo b")]
    [InlineData("echo a | more")]
    [InlineData("echo a > file")]
    [InlineData("echo a < file")]
    [InlineData("echo a ^ b")]
    [InlineData("echo %PATH%")]
    [InlineData("echo a\necho b")]
    public async Task OperatorIsRejected(string command)
    {
        // Arrange
        var tools = CreateTools(30, "echo");

        // Act
        var text = await tools.RunShellCommand(command, TestContext.Current.CancellationToken);

        // Assert
        Assert.StartsWith("コマンドにシェル演算子", text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("hostname")]
    [InlineData("echo.exe sample")]
    [InlineData(@"C:\Windows\System32\hostname.exe")]
    public async Task CommandOutsideOfListIsRejected(string command)
    {
        // Arrange
        var tools = CreateTools(30, "echo");

        // Act
        var text = await tools.RunShellCommand(command, TestContext.Current.CancellationToken);

        // Assert
        Assert.Contains("許可リストにありません", text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task EndlessCommandIsStopped()
    {
        // Arrange
        var tools = CreateTools(1, "ping");

        // Act
        var text = await tools.RunShellCommand("ping -t 127.0.0.1", TestContext.Current.CancellationToken);

        // Assert
        Assert.Contains("1 秒以内に終了しなかったため中断しました", text, StringComparison.Ordinal);
    }

    private static ShellTools CreateTools(int timeoutSeconds, string command) =>
        new(new OptionsWrapper<ActionsOptions>(new ActionsOptions { Shell = { TimeoutSeconds = timeoutSeconds, AllowedCommands = { command } } }));
}
