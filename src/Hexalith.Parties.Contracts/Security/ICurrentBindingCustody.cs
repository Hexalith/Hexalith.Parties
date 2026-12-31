using Hexalith.EventStore.Contracts.Identity;

namespace Hexalith.Parties.Contracts.Security;

/// <summary>Independent lifecycle authority. No default provider or production registration.</summary>
public interface ICurrentBindingCustody
{
    /// <summary>Require independent scope, complete head, monotonic time and lifecycle evidence.</summary>
    bool Confirm(AggregateIdentity target, long head, byte[]? lastAuthentication, DateTimeOffset now);

    /// <summary>Stage a unique durable key. Never reuse an attempt, including at the same head.</summary>
    Task<string> StageAsync(AggregateIdentity target, string deliveryId, CancellationToken cancellationToken);

    /// <summary>Authenticate immutable replay facts and both ciphertexts. Survives erasure.</summary>
    byte[] Authenticate(AggregateIdentity target, byte[] data);

    /// <summary>Compute a tenant and Party scoped keyed comparison. Never retain the input.</summary>
    byte[] CompareIntent(AggregateIdentity target, byte[] data);

    /// <summary>Seal under the exact staged grant or the independent receipt key.</summary>
    byte[] Seal(AggregateIdentity target, string? grantKey, byte[] plaintext, byte[] associatedData);

    /// <summary>Verify the new seal against its exact input before commit without authorizing a staged read.</summary>
    bool VerifySeal(AggregateIdentity target, string? grantKey, byte[] ciphertext, byte[] plaintext, byte[] associatedData);

    /// <summary>Open a receipt or the single confirmed live key. Never create missing keys.</summary>
    byte[] Open(AggregateIdentity target, string? grantKey, byte[] ciphertext, byte[] associatedData);

    /// <summary>Verify the exact live key without opening actor data.</summary>
    bool IsLive(AggregateIdentity target, string grantKey, DateTimeOffset now);

    /// <summary>Prove destruction of all grants, attempts, comparison and receipt material across copies.</summary>
    bool IsDestroyed(AggregateIdentity target);
}
