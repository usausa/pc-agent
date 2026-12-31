namespace PcAgent;

using Microsoft.Extensions.Logging;

internal sealed class TestLogger<T> : ILogger<T>
{
    public List<Exception?> Exceptions { get; } = [];

    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
        Exceptions.Add(exception);
}
