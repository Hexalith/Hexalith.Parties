using System.Collections.Concurrent;

using Microsoft.Extensions.Logging;

namespace Hexalith.Parties.Tests.Security;

internal sealed class CapturingStartupLoggerProvider : ILoggerProvider
{
    private readonly ConcurrentQueue<CapturedStartupLogEntry> _entries = new();

    public IReadOnlyList<CapturedStartupLogEntry> Entries => [.. _entries];

    public ILogger CreateLogger(string categoryName)
        => new CapturingStartupLogger(categoryName, _entries);

    public void Dispose()
    {
    }
}
