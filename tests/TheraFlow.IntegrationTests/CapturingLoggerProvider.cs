using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace TheraFlow.IntegrationTests;

/// <summary>
/// Captures every log line written through the host's <see cref="ILogger"/> pipeline so tests can
/// assert a specific message was produced — used to verify TheraFlow.Notifications' handlers
/// (which only log, never persist anything) actually ran.
/// </summary>
public class CapturingLoggerProvider : ILoggerProvider
{
    public ConcurrentQueue<string> Entries { get; } = new();

    public ILogger CreateLogger(string categoryName) => new CapturingLogger(Entries);

    public void Dispose()
    {
    }

    private class CapturingLogger(ConcurrentQueue<string> entries) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            entries.Enqueue(formatter(state, exception));
    }
}
