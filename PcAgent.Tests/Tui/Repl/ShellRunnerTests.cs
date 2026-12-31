namespace PcAgent.Tui.Repl;

using Microsoft.Extensions.Options;

using PcAgent.Diagnostics.Options;

[Collection<ConsoleGroup>]
public sealed class ShellRunnerTests
{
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
        var runner = new ShellRunner(new OptionsWrapper<ActionsOptions>(new ActionsOptions()), handler);

        // Act
        var text = await runner.CaptureAsync(command, "/check  check.md", TestContext.Current.CancellationToken);

        // Assert
        var (_, arguments, details) = Assert.Single(handler.Requests);
        Assert.Equal(command, arguments);
        Assert.Equal(["/check  check.md"], details);
        Assert.Equal(approved, File.Exists(file));
        Assert.Equal(approved ? string.Empty : "(承認されなかったため、実行していません)", text);
    }
}
