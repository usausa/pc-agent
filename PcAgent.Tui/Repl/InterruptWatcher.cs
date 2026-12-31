namespace PcAgent.Tui.Repl;

public sealed class InterruptWatcher
{
    private static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(50);

    private readonly Lock sync = new();

    private bool watching;

    private bool suspended;

    public async Task<bool> RunAsync(Func<CancellationToken, Task> action, CancellationToken cancellationToken)
    {
        if (Console.IsInputRedirected)
        {
            await action(cancellationToken);
            return true;
        }

        using var interrupt = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        using var stop = new CancellationTokenSource();
        SetWatching(true);
        var watch = WatchAsync(interrupt.CancelAsync, stop.Token);
        try
        {
            await action(interrupt.Token);
            return true;
        }
        catch (OperationCanceledException) when (interrupt.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
        {
            return false;
        }
        finally
        {
            await stop.CancelAsync();
            await watch;
            SetWatching(false);
        }
    }

    public IDisposable Suspend()
    {
        SetSuspended(true);
        return new Suspension(this);
    }

    private async Task WatchAsync(Func<Task> interrupt, CancellationToken stop)
    {
        while (!stop.IsCancellationRequested)
        {
            if (IsInterrupted())
            {
                SetWatching(false);
                await interrupt();
                return;
            }

            await Task.Delay(Interval, stop).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }
    }

    private bool IsInterrupted()
    {
        lock (sync)
        {
            while (!suspended && Console.KeyAvailable)
            {
                var key = Console.ReadKey(true);
                if ((key.Key == ConsoleKey.Escape) || ((key.Key == ConsoleKey.C) && (key.Modifiers == ConsoleModifiers.Control)))
                {
                    return true;
                }
            }

            return false;
        }
    }

    private void SetWatching(bool value)
    {
        lock (sync)
        {
            watching = value;
            Console.TreatControlCAsInput = value && !suspended;
        }
    }

    private void SetSuspended(bool value)
    {
        lock (sync)
        {
            suspended = value;
            if (watching)
            {
                Console.TreatControlCAsInput = !value;
            }
        }
    }

    private sealed class Suspension(InterruptWatcher watcher) : IDisposable
    {
        public void Dispose() => watcher.SetSuspended(false);
    }
}
