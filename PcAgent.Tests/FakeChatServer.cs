namespace PcAgent;

using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text.Json;

internal sealed class FakeChatServer : IAsyncDisposable
{
    private readonly CancellationTokenSource stop = new();

    private readonly HttpListener listener = new();

    private readonly ConcurrentQueue<FakeReply> replies;

    private readonly ConcurrentQueue<Task> tasks = new();

    private readonly Task processing;

    public string Endpoint { get; }

    public ConcurrentQueue<JsonElement> Requests { get; } = new();

    public FakeChatServer(params IEnumerable<FakeReply> replies)
    {
        this.replies = new ConcurrentQueue<FakeReply>(replies);
        Endpoint = $"http://localhost:{FindPort()}/";
        listener.Prefixes.Add(Endpoint);
        listener.Start();
        processing = ProcessAsync();
    }

    public async ValueTask DisposeAsync()
    {
        await stop.CancelAsync();
        await Task.WhenAll(tasks).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        listener.Close();
        await processing;
        stop.Dispose();
    }

    private static int FindPort()
    {
        using var socket = new TcpListener(IPAddress.Loopback, 0);
        socket.Start();
        return ((IPEndPoint)socket.LocalEndpoint).Port;
    }

    private async Task ProcessAsync()
    {
        try
        {
            while (true)
            {
                tasks.Enqueue(ReplyAsync(await listener.GetContextAsync()));
            }
        }
        catch (Exception ex) when ((ex is HttpListenerException or ObjectDisposedException) && stop.IsCancellationRequested)
        {
            await Task.WhenAll(tasks);
        }
    }

    private async Task ReplyAsync(HttpListenerContext context)
    {
        Requests.Enqueue(await JsonSerializer.DeserializeAsync<JsonElement>(context.Request.InputStream, cancellationToken: stop.Token));
        if (!replies.TryDequeue(out var reply))
        {
            throw new InvalidOperationException("No more replies.");
        }

        try
        {
            context.Response.ContentType = "text/event-stream";
            context.Response.SendChunked = true;
            await using var writer = new StreamWriter(context.Response.OutputStream);
            await WriteAsync(writer, reply.Delta, null);
            if (reply.IsEndless)
            {
                await Task.Delay(Timeout.Infinite, stop.Token).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
                return;
            }

            await WriteAsync(writer, new { }, reply.FinishReason);
            await writer.WriteAsync("data: [DONE]\n\n");
        }
        catch (HttpListenerException) when (reply.IsEndless)
        {
            context.Response.Abort();
        }
    }

    private static async Task WriteAsync(StreamWriter writer, object delta, string? finishReason)
    {
        var chunk = new
        {
            id = "chatcmpl-1",
            @object = "chat.completion.chunk",
            created = 0,
            model = "fake",
            choices = new[] { new { index = 0, delta, finish_reason = finishReason } }
        };
        await writer.WriteAsync($"data: {JsonSerializer.Serialize(chunk)}\n\n");
        await writer.FlushAsync();
    }
}

internal sealed record FakeReply(object Delta, string FinishReason, bool IsEndless)
{
    public static FakeReply Text(string text) => new(new { role = "assistant", content = text }, "stop", false);

    public static FakeReply EndlessText(string text) => new(new { role = "assistant", content = text }, "stop", true);

    public static FakeReply Call(string name, object arguments) =>
        new(
            new
            {
                role = "assistant",
                tool_calls = new[]
                {
                    new { index = 0, id = "call_" + name, type = "function", function = new { name, arguments = JsonSerializer.Serialize(arguments) } }
                }
            },
            "tool_calls",
            false);
}
