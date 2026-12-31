using Hexalith.Parties.Contracts.Models;

namespace Hexalith.Parties.Domain;

/// <summary>Private receipt facts. The comparison never contains a clear actor or proof.</summary>
internal sealed record ProtectedBindingOutcome(CurrentBindingReceipt Receipt, byte[] Intent,
    long GrantRevision, long ObservedRevision, bool Disabled);
