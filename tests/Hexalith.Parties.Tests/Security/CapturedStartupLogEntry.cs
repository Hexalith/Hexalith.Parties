using Microsoft.Extensions.Logging;

namespace Hexalith.Parties.Tests.Security;

internal sealed record CapturedStartupLogEntry(
    LogLevel Level,
    EventId EventId,
    string Category,
    string Message,
    Exception? Exception);
