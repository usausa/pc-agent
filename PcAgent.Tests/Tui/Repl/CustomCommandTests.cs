namespace PcAgent.Tui.Repl;

using Microsoft.Extensions.Options;

using PcAgent.Diagnostics.Collectors;
using PcAgent.Diagnostics.Models;
using PcAgent.Diagnostics.Options;

[Collection<ConsoleGroup>]
public sealed class CustomCommandTests
{
    [Theory]
    [InlineData("[$ARGUMENTS]", "a  b", "[a  b]")]
    [InlineData("$1 $2", "a b", "a b")]
    [InlineData("$1 $10 $11", "a b c d e f g h i j", "a j $11")]
    [InlineData("$3 $0 $", "a b", "$3 $0 $")]
    [InlineData("$1 $2", "$2 b", "$2 b")]
    [InlineData("$1", "$ARGUMENTS", "$ARGUMENTS")]
    public async Task ArgumentsAreExpandedOnce(string body, string arguments, string expected)
    {
        Assert.Equal(expected, await ExpandAsync(body, arguments));
    }

    [Fact]
    public async Task CollectorIsExpanded()
    {
        // Arrange
        var collector = FakeCollector.Create("cpu", new MetricGroup("CPU", [new MetricValue("Load", 10, "%", null)]));

        // Act
        var text = await ExpandAsync("check @cpu @none", string.Empty, collector);

        // Assert
        Assert.Equal("check \n[参考情報: cpu]\n<pc-data>\n[CPU]\nLoad: 10 %\n</pc-data> @none", text.ReplaceLineEndings("\n"));
    }

    [Fact]
    public async Task ShellOutputIsEnclosed()
    {
        Assert.Equal("check \n[$ echo sample]\n<pc-data>\nsample\n</pc-data>", await ExpandAsync("check !`echo sample`", string.Empty));
    }

    [Theory]
    [InlineData("$ARGUMENTS", "!`echo executed`", "!`echo executed`")]
    [InlineData("$1 $2", "!`echo executed`", "!`echo executed`")]
    [InlineData("!$ARGUMENTS", "`echo executed`", "!`echo executed`")]
    [InlineData("$1", "@cpu", "@cpu")]
    public async Task ArgumentIsNotScanned(string body, string arguments, string expected)
    {
        // Arrange
        var handler = new FakeApprovalHandler(true);

        // Assert
        Assert.Equal(expected, await ExpandAsync(body, arguments, handler, FakeCollector.Create("cpu")));
        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task CollectedValueIsNotScanned()
    {
        // Arrange
        var handler = new FakeApprovalHandler(true);
        var collector = FakeCollector.Create("system", new MetricGroup("Process", [new MetricValue("!`echo executed`", null, null, "$1 @system")]));

        // Act
        var text = await ExpandAsync("@system", "argument", handler, collector);

        // Assert
        Assert.Equal("\n[参考情報: system]\n<pc-data>\n[Process]\n!`echo executed`: $1 @system\n</pc-data>", text.ReplaceLineEndings("\n"));
        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task CommandIsApprovedAsWritten()
    {
        // Arrange
        var handler = new FakeApprovalHandler(true);

        // Act
        var text = await ExpandAsync("!`echo $1` $1 !`echo $1`", "argument", handler);

        // Assert
        var (_, arguments, details) = Assert.Single(handler.Requests);
        Assert.Equal("echo $1", arguments);
        Assert.Equal(["/sample  sample.md"], details);
        const string output = "\n[$ echo $1]\n<pc-data>\n$1\n</pc-data>";
        Assert.Equal(output + " argument " + output, text);
    }

    [Fact]
    public async Task RejectedCommandIsNotExecuted()
    {
        // Arrange
        using var directory = new TestDirectory();
        var file = Path.Combine(directory.Root, "executed.txt");

        // Act
        var text = await ExpandAsync($"check !`echo sample> \"{file}\"`", string.Empty, new FakeApprovalHandler(false));

        // Assert
        Assert.False(File.Exists(file));
        Assert.Contains("(承認されなかったため、実行していません)", text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ResponseIsStored()
    {
        // Arrange
        using var console = new ConsoleCapture();
        var store = new LastResponseStore();
        var command = CreateCommand("sample", new FakeConversation { Respond = static x => x + " response" }, store, new FakeApprovalHandler(true));

        // Act
        await command.ExecuteAsync(new SlashCommandContext { Commands = [] }, string.Empty, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal("sample response", store.Text);
    }

    private static Task<string> ExpandAsync(string body, string arguments, params IReadOnlyList<ICollector> collectors) =>
        ExpandAsync(body, arguments, new FakeApprovalHandler(true), collectors);

    private static async Task<string> ExpandAsync(string body, string arguments, FakeApprovalHandler handler, params IReadOnlyList<ICollector> collectors)
    {
        using var console = new ConsoleCapture();
        var conversation = new FakeConversation();
        var command = CreateCommand(body, conversation, new LastResponseStore(), handler, collectors);
        await command.ExecuteAsync(new SlashCommandContext { Commands = [] }, arguments, TestContext.Current.CancellationToken);
        return Assert.Single(conversation.Messages);
    }

    private static CustomCommand CreateCommand(string body, FakeConversation conversation, LastResponseStore store, FakeApprovalHandler handler, params IReadOnlyList<ICollector> collectors) =>
        new(
            "sample",
            "sample.md",
            string.Empty,
            null,
            body,
            collectors,
            new ShellRunner(new OptionsWrapper<ActionsOptions>(new ActionsOptions()), handler),
            conversation,
            new AgentResponder(conversation, store, new InterruptWatcher()));
}
