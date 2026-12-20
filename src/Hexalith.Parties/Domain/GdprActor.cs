using System.Globalization;
using System.Text;

using Hexalith.EventStore.Contracts.Commands;

namespace Hexalith.Parties.Domain;

/// <summary>Validates gateway attribution for new GDPR writes only.</summary>
internal static class GdprActor
{
    /// <summary>Returns the opaque subject without exposing rejected values in diagnostics.</summary>
    internal static string Require(CommandEnvelope envelope)
    {
        string? subject = envelope?.UserId;
        if (string.IsNullOrWhiteSpace(subject)
            || subject.EnumerateRunes().Any(rune => Rune.GetUnicodeCategory(rune) is UnicodeCategory.Control or UnicodeCategory.Format))
        {
            throw new UnauthorizedAccessException("An authenticated gateway subject is required.");
        }

        string actor = subject.Trim();
        if (actor.Contains('@') || actor.Any(char.IsWhiteSpace))
        {
            throw new UnauthorizedAccessException("An authenticated gateway subject is required.");
        }

        return actor;
    }
}
