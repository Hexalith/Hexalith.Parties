using Microsoft.Extensions.Logging;

namespace Hexalith.Parties.Tests.Erasure;

internal sealed record CapturedLogEntry(
    string Category,
    LogLevel Level,
    EventId EventId,
    string Message,
    string? ExceptionText);
