namespace PcAgent.Tui.Repl;

using Microsoft.Extensions.Options;

using PcAgent.Diagnostics.Options;

[Collection<ConsoleGroup>]
public sealed class ShellRunnerTests
{
    [Fact]
    public async Task OutputIsShown()
    {
        // Arrange
        using var console = new ConsoleCapture();
        var runner = CreateRunner(true, 30);

        // Act
        await runner.RunAsync("echo [sample]& echo error 1>&2", TestContext.Current.CancellationToken);

        // Assert
        Assert.Contains("[sample]", console.Output, StringComparison.Ordinal);
        Assert.Contains("error", console.Output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task EndlessCommandIsStopped()
    {
        // Arrange
        using var console = new ConsoleCapture();
        var runner = CreateRunner(true, 1);

        // Act
        await runner.RunAsync("ping -t 127.0.0.1", TestContext.Current.CancellationToken);
        var text = await runner.CaptureAsync("ping -t 127.0.0.1", "sample.md", TestContext.Current.CancellationToken);

        // Assert
        Assert.StartsWith("コマンドが 1 秒以内に終了しなかったため中断しました", text, StringComparison.Ordinal);
        Assert.Contains(text, console.Output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task DisabledShellIsNotExecuted()
    {
        // Arrange
        using var console = new ConsoleCapture();
        var handler = new FakeApprovalHandler(true);
        var runner = CreateRunner(false, 30, handler);

        // Act
        await runner.RunAsync("echo sample", TestContext.Current.CancellationToken);
        var text = await runner.CaptureAsync("echo sample", "sample.md", TestContext.Current.CancellationToken);

        // Assert
        Assert.DoesNotContain("sample", console.Output, StringComparison.Ordinal);
        Assert.DoesNotContain("sample", text, StringComparison.Ordinal);
        Assert.Empty(handler.Requests);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task CapturedCommandIsExecutedOnlyWhenApproved(bool approved)
    {
        // Arrange
        using var directory = new TestDirectory();
        var file = Path.Combine(directory.Root, "executed.txt");
        var command = $"echo sample> \"{file}\"";
        var handler = new FakeApprovalHandler(approved);

        // Act
        var text = await CreateRunner(true, 30, handler).CaptureAsync(command, "/check  check.md", TestContext.Current.CancellationToken);

        // Assert
        var (_, arguments, details) = Assert.Single(handler.Requests);
        Assert.Equal(command, arguments);
        Assert.Equal(["/check  check.md"], details);
        Assert.Equal(approved, File.Exists(file));
        Assert.Equal(approved ? string.Empty : "(承認されなかったため、実行していません)", text);
    }

    [Fact]
    public async Task TypedCommandIsExecutedWithoutApproval()
    {
        // Arrange
        using var console = new ConsoleCapture();
        var handler = new FakeApprovalHandler(false);

        // Act
        await CreateRunner(true, 30, handler).RunAsync("echo sample", TestContext.Current.CancellationToken);

        // Assert
        Assert.Contains("sample", console.Output, StringComparison.Ordinal);
        Assert.Empty(handler.Requests);
    }

    private static ShellRunner CreateRunner(bool allow, int timeoutSeconds, FakeApprovalHandler? handler = null) =>
        new(new OptionsWrapper<ActionsOptions>(new ActionsOptions { AllowShell = allow, Shell = { TimeoutSeconds = timeoutSeconds } }), handler ?? new FakeApprovalHandler(true));
}
