using System.Collections.Concurrent;

using Microsoft.Extensions.Logging;

namespace Hexalith.Parties.Tests.Security;

internal sealed class CapturingStartupLogger(
    string categoryName,
    ConcurrentQueue<CapturedStartupLogEntry> entries) : ILogger
{
    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull
        => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(
        LogLevel logLevel,
        EventId eventId,
        TState state,
        Exception? exception,
        Func<TState, Exception?, string> formatter)
    {
        ArgumentNullException.ThrowIfNull(formatter);

        entries.Enqueue(new CapturedStartupLogEntry(
            logLevel,
            eventId,
            categoryName,
            formatter(state, exception),
            exception));
    }
}
