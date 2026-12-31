namespace PcAgent.Agent;

using System.Text.Json;

using Microsoft.Extensions.Options;

using PcAgent.Agent.Options;
using PcAgent.Agent.Tools;
using PcAgent.Diagnostics.Options;

public sealed class PcAgentConversationTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task MaintenanceToolsAreRegisteredOnlyWhenEnabled(bool enabled)
    {
        // Arrange
        await using var server = new FakeChatServer(FakeReply.Text("response"));
        using var telemetry = CreateTelemetry();
        var conversation = CreateConversation(server, telemetry, new FakeApprovalHandler(false), new ActionsOptions { Enabled = enabled });

        // Act
        await SendAsync(conversation, "question", TestContext.Current.CancellationToken);

        // Assert
        var request = Assert.Single(server.Requests);
        var tools = request.GetProperty("tools").EnumerateArray().Select(static x => x.GetProperty("function").GetProperty("name").ToString()).ToList();
        Assert.Equal(tools, conversation.GetContextInfo().Tools);
        Assert.Contains(nameof(PcInfoTools.GetPcInfo), tools);
        Assert.Equal(enabled, tools.Contains(nameof(MaintenanceTools.CleanTemporaryFiles)));
        Assert.Equal(enabled, tools.Contains(nameof(MaintenanceTools.CleanBinObj)));
        Assert.Equal(enabled, request.GetProperty("messages")[0].GetProperty("content").ToString().Contains("修復", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task MaintenanceToolIsExecutedOnlyWhenApproved(bool approved)
    {
        // Arrange
        using var directory = new TestDirectory();
        directory.Write(@"app\app.csproj", string.Empty);
        var file = directory.Write(@"app\bin\app.dll", "sample");
        await using var server = new FakeChatServer(FakeReply.Call(nameof(MaintenanceTools.CleanBinObj), new { root = directory.Root }), FakeReply.Text("response"));
        using var telemetry = CreateTelemetry();
        var handler = new FakeApprovalHandler(approved);
        var conversation = CreateConversation(server, telemetry, handler, new ActionsOptions());

        // Act
        var events = await SendAsync(conversation, "clean", TestContext.Current.CancellationToken);

        // Assert
        var (name, arguments, details) = Assert.Single(handler.Requests);
        Assert.Equal(nameof(MaintenanceTools.CleanBinObj), name);
        Assert.Equal("root=" + directory.Root, arguments);
        Assert.StartsWith(directory.Root + ": 1 件", details[0], StringComparison.Ordinal);
        Assert.Equal(!approved, File.Exists(file));
        Assert.Contains(new TextDelta("response"), events);
        Assert.IsType<ResponseCompleted>(events[^1]);
    }

    [Fact]
    public async Task InterruptedTurnIsRemovedFromHistory()
    {
        // Arrange
        await using var server = new FakeChatServer(FakeReply.Text("answer 1"), FakeReply.EndlessText("answer 2"), FakeReply.Text("answer 3"));
        using var telemetry = CreateTelemetry();
        var conversation = CreateConversation(server, telemetry, new FakeApprovalHandler(false), new ActionsOptions());

        // Act
        await SendAsync(conversation, "question 1", TestContext.Current.CancellationToken);
        await InterruptAsync(conversation, "question 2");
        await SendAsync(conversation, "question 3", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(["question 1", "answer 1", "question 3"], GetHistory(server.Requests.Last()));
        Assert.Equal(2, conversation.GetContextInfo().TurnCount);
    }

    [Fact]
    public async Task ConversationContinuesAfterInterruptedApproval()
    {
        // Arrange
        using var directory = new TestDirectory();
        await using var server = new FakeChatServer(
            FakeReply.Text("answer 1"),
            FakeReply.Call(nameof(MaintenanceTools.CleanBinObj), new { root = directory.Root }),
            FakeReply.EndlessText("answer 2"),
            FakeReply.Text("answer 3"));
        using var telemetry = CreateTelemetry();
        var handler = new FakeApprovalHandler(true);
        var conversation = CreateConversation(server, telemetry, handler, new ActionsOptions());

        // Act
        await SendAsync(conversation, "question 1", TestContext.Current.CancellationToken);
        await InterruptAsync(conversation, "question 2");
        var events = await SendAsync(conversation, "question 3", TestContext.Current.CancellationToken);

        // Assert
        Assert.Single(handler.Requests);
        Assert.Contains(new TextDelta("answer 3"), events);
        Assert.Equal(["question 1", "answer 1", "question 3"], GetHistory(server.Requests.Last()));
    }

    private static async Task<List<AgentEvent>> SendAsync(PcAgentConversation conversation, string message, CancellationToken cancellationToken)
    {
        var events = new List<AgentEvent>();
        await foreach (var agentEvent in conversation.SendAsync(message, cancellationToken))
        {
            events.Add(agentEvent);
        }

        return events;
    }

    private static async Task InterruptAsync(PcAgentConversation conversation, string message)
    {
        using var source = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
        {
            await foreach (var agentEvent in conversation.SendAsync(message, source.Token))
            {
                if (agentEvent is TextDelta)
                {
                    await source.CancelAsync();
                }
            }
        });
    }

    private static IEnumerable<string> GetHistory(JsonElement request) =>
        request.GetProperty("messages").EnumerateArray()
            .Where(static x => x.GetProperty("role").GetString() is "user" or "assistant")
            .Select(static x => GetText(x.GetProperty("content")));

    private static string GetText(JsonElement content) =>
        content.ValueKind == JsonValueKind.Array ? String.Concat(content.EnumerateArray().Select(static x => x.GetProperty("text").GetString())) : content.ToString();

    private static AgentTelemetry CreateTelemetry() => new(new OptionsWrapper<TelemetryOptions>(new TelemetryOptions()));

    private static PcAgentConversation CreateConversation(FakeChatServer server, AgentTelemetry telemetry, FakeApprovalHandler handler, ActionsOptions actions)
    {
        var options = new OptionsWrapper<ActionsOptions>(actions);
        return new PcAgentConversation(
            new OptionsWrapper<LlmOptions>(new LlmOptions { Provider = LlmProvider.FoundryLocal, Endpoint = server.Endpoint, Model = "fake" }),
            new OptionsWrapper<RagOptions>(new RagOptions { Enabled = false }),
            new OptionsWrapper<CompactionOptions>(new CompactionOptions()),
            new PcInfoTools([]),
            options,
            new ShellTools(options),
            handler,
            telemetry,
            new TestLogger<PcAgentConversation>());
    }
}
