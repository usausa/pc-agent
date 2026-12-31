namespace PcAgent.Tui.Repl;

using Microsoft.Extensions.Options;

using PcAgent.Diagnostics.Options;
using PcAgent.Tui.Options;

[Collection<ConsoleGroup>]
public sealed class ReplSessionTests
{
    [Fact]
    public async Task FailedInputDoesNotEndSession()
    {
        // Arrange
        using var console = new ConsoleCapture();
        using var directory = new TestDirectory();
        var conversation = new FakeConversation { Respond = static x => x == "first" ? throw new InvalidOperationException("[sample]") : "response" };
        var logger = new TestLogger<ReplSession>();

        // Act
        await RunAsync(CreateSession(directory, conversation, logger), "first\nsecond\n");

        // Assert
        Assert.Equal(["first", "second"], conversation.Messages);
        Assert.Equal("[sample]", Assert.IsType<InvalidOperationException>(Assert.Single(logger.Exceptions)).Message);
        Assert.Contains("エラー: [sample]", console.Output, StringComparison.Ordinal);
        Assert.Contains("bye.", console.Output, StringComparison.Ordinal);
        Assert.Contains("入力 2 件", console.Output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task CustomCommandIsShownWithLocation()
    {
        // Arrange
        using var console = new ConsoleCapture();
        using var directory = new TestDirectory();
        var file = directory.Write("check.md", "sample $1");
        var conversation = new FakeConversation();

        // Act
        await RunAsync(CreateSession(directory, conversation, new TestLogger<ReplSession>()), "/check a\n/exit\nafter\n");

        // Assert
        Assert.Contains($"カスタムコマンド: /check  {file}", console.Output, StringComparison.Ordinal);
        Assert.Equal(["sample a"], conversation.Messages);
    }

    private static async Task RunAsync(ReplSession session, string input)
    {
        var previous = Console.In;
        using var reader = new StringReader(input);
        Console.SetIn(reader);
        try
        {
            await session.RunAsync(TestContext.Current.CancellationToken);
        }
        finally
        {
            Console.SetIn(previous);
        }
    }

    private static ReplSession CreateSession(TestDirectory directory, FakeConversation conversation, TestLogger<ReplSession> logger)
    {
        var shell = new ShellRunner(new OptionsWrapper<ActionsOptions>(new ActionsOptions()), new FakeApprovalHandler(true));
        var responder = new AgentResponder(conversation, new LastResponseStore(), new InterruptWatcher());
        var customization = new CustomizationOptions { CommandsPaths = { directory.Root } };
        return new ReplSession(
            new InputDispatcher(conversation, [], shell, responder),
            [new ExitCommand()],
            [],
            new CustomCommandLoader(new OptionsWrapper<CustomizationOptions>(customization), [], shell, conversation, responder, new TestLogger<CustomCommandLoader>()),
            new OptionsWrapper<UiOptions>(new UiOptions { CompletionEngine = CompletionEngine.Builtin }),
            logger);
    }
}
