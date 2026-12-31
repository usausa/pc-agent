namespace PcAgent.Diagnostics.Actions;

using System.Text;

using PcAgent.Diagnostics.Hardware;

public sealed class ShellExecutorTests
{
    private const string EndlessCommand = "ping -t 127.0.0.1";

    [Fact]
    public async Task LargeErrorOutputDoesNotBlock()
    {
        // Act
        var result = await ShellExecutor.ExecuteAsync("(for /L %i in (1,1,2000) do @echo 0123456789 1>&2)& echo sample", 60, true, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal("sample", result.Output.Trim());
        Assert.InRange(result.Error.Length, 20000, Int32.MaxValue);
    }

    [Fact]
    public async Task EndlessCommandIsStoppedByTimeout()
    {
        // Act
        var result = await ShellExecutor.ExecuteAsync(EndlessCommand, 1, true, TestContext.Current.CancellationToken);

        // Assert
        Assert.Null(result.ExitCode);
    }

    [Fact]
    public async Task OutputIsDecodedWithOemCodePage()
    {
        // Arrange
        const string text = "日本語";
        var codePage = (int)NativeMethods.GetOEMCP();
        var encoding = CodePagesEncodingProvider.Instance.GetEncoding(codePage) ?? Encoding.GetEncoding(codePage);
        Assert.SkipUnless(encoding.GetString(encoding.GetBytes(text)) == text, "The OEM code page does not support Japanese.");

        // Act
        var result = await ShellExecutor.ExecuteAsync($"echo {text}", 30, true, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(text, result.Output.Trim());
    }
}
