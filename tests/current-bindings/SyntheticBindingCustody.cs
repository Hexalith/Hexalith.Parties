using System.Security.Cryptography;
using System.Text.Json;

using Hexalith.EventStore.Contracts.Events;

using Hexalith.EventStore.Contracts.Identity;
using Hexalith.Parties.Contracts.Events;
using Hexalith.Parties.Contracts.Security;

namespace Hexalith.Parties.IntegrationTests.Identity;

/// <summary>Test-only independent key inventory. Lives outside each replacement service provider.</summary>
internal sealed class SyntheticBindingCustody(MutableUtcClock clock, Lock fence) : ICurrentBindingCustody
{
    private readonly Dictionary<(AggregateIdentity, string), byte[]> _keys = [];
    private readonly Dictionary<(AggregateIdentity, string), string> _attempts = [];
    private readonly Dictionary<AggregateIdentity, (int Head, CurrentHumanBindingChanged? Last, DateTimeOffset Time)> _heads = [];
    private readonly HashSet<(AggregateIdentity, string)> _inFlight = [];
    private readonly Dictionary<AggregateIdentity, byte[]> _prefixes = [];
    private readonly HashSet<AggregateIdentity> _destroyed = [];
    private readonly HashSet<(AggregateIdentity, string)> _pending = [];
    public List<string> Opens { get; } = [];
    public bool Available { get; set; } = true;
    public bool CorruptSeal { get; set; }
    public bool DelayRetirement { get; set; }
    public Func<Task>? DuringStage { get; set; }

    public void Seed(AggregateIdentity target, EventEnvelope[] source)
    {
        foreach (string purpose in new[] { "authenticate", "compare", "receipt" })
            _keys.Add((target, purpose), RandomNumberGenerator.GetBytes(32));
        _prefixes.Add(target, Digest(source));
        _heads.Add(target, (1, null, clock.UtcNow));
    }

    private static byte[] Digest(EventEnvelope[] events) => SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(events));

    public bool ConfirmSource(AggregateIdentity target, EventEnvelope[] source)
    {
        lock (fence)
        {
            if (!_heads.TryGetValue(target, out var saved) || !Confirm(target, source.Length, saved.Last?.Authentication, clock.UtcNow)
                || !_prefixes[target].SequenceEqual(Digest(source))) return false;
            return !IsDestroyed(target) && Has(target, "authenticate") && Has(target, "receipt") && Has(target, "compare")
                && (saved.Last is not { GrantKey: { } key } last || clock.UtcNow >= last.ValidUntil || IsLive(target, key, clock.UtcNow));
        }
    }

    public bool Confirm(AggregateIdentity target, long head, byte[]? lastAuthentication, DateTimeOffset now)
    {
        lock (fence)
        {
            if (!Available || !_heads.TryGetValue(target, out var saved) || saved.Head != head || now < saved.Time
                || !(saved.Last?.Authentication ?? []).SequenceEqual(lastAuthentication ?? [])) return false;
            _heads[target] = (saved.Head, saved.Last, now);
            return true;
        }
    }

    public async Task<string> StageAsync(AggregateIdentity target, string deliveryId, CancellationToken cancellationToken)
    {
        string id = Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
        lock (fence)
        {
            if (!Available || IsDestroyed(target)) throw new InvalidOperationException();
            _attempts.Add((target, deliveryId), id);
            _keys.Add((target, id), RandomNumberGenerator.GetBytes(32));
        }

        if (DuringStage is { } pause) await pause().ConfigureAwait(false);
        cancellationToken.ThrowIfCancellationRequested();
        return id;
    }

    public bool CanCommit(AggregateIdentity target, CurrentHumanBindingChanged change)
    {
        var saved = _heads[target];
        return Available && !IsDestroyed(target) && saved.Head + 1 == change.Position && saved.Time <= clock.UtcNow
            && (change.Operation == "EstablishHumanActorBinding" || saved.Last?.ValidUntil > clock.UtcNow)
            && (change.GrantKey is null || _keys.ContainsKey((target, change.GrantKey)));
    }

    public Action PrepareCommit(AggregateIdentity target, CurrentHumanBindingChanged? change, EventEnvelope[] source)
    {
        var saved = _heads[target];
        byte[] digest = Digest(source);
        if (source.Length != saved.Head + 1 || !_prefixes[target].SequenceEqual(Digest(source[..^1])))
            throw new InvalidOperationException("Unconfirmed synthetic predecessor.");
        return () =>
        {
            _prefixes[target] = digest;
            _heads[target] = (saved.Head + 1, change ?? saved.Last, clock.UtcNow);
            if (change is not null && saved.Last?.GrantKey is { } old) Retire(target, old);
        };
    }

    public bool Begin(AggregateIdentity target, string delivery)
    {
        lock (fence) return _inFlight.Add((target, delivery));
    }

    public void Finish(AggregateIdentity target, string delivery)
    {
        lock (fence)
        {
            _inFlight.Remove((target, delivery));
            Reconcile(target, delivery);
        }
    }

    private void Reconcile(AggregateIdentity target, string delivery)
    {
        // This inventory advances under the append fence. Never infer absence from a failed read.
        if (!Available || _inFlight.Contains((target, delivery))
            || !_attempts.TryGetValue((target, delivery), out string? key)) return;
        if (_heads[target].Last?.GrantKey != key) Retire(target, key);
        _attempts.Remove((target, delivery));
    }

    public void Sweep()
    {
        lock (fence)
        {
            if (!Available) return;
            foreach (var (target, delivery) in _attempts.Keys.ToArray()) Reconcile(target, delivery);
            foreach (var pair in _heads)
                if (pair.Value.Last is { GrantKey: { } key } last && last.ValidUntil <= clock.UtcNow) Retire(pair.Key, key);
            foreach (var (target, key) in _pending.ToArray()) Retire(target, key);
        }
    }

    public void Retire(AggregateIdentity target, string key)
    {
        if (DelayRetirement) { _pending.Add((target, key)); return; }
        if (_keys.Remove((target, key), out var bytes)) CryptographicOperations.ZeroMemory(bytes);
        _pending.Remove((target, key));
    }

    public bool Destroy(AggregateIdentity target)
    {
        foreach (var pair in _keys.Keys.Where(k => k.Item1 == target && k.Item2 != "authenticate").ToArray())
            Retire(target, pair.Item2);
        if (_pending.Any(k => k.Item1 == target)) return false;
        _destroyed.Add(target);
        return true;
    }

    public Hexalith.Parties.Domain.ProtectedBindingOutcome InspectReceipt(AggregateIdentity target, CurrentHumanBindingChanged item)
    {
        byte[] facts = Hexalith.Parties.Domain.CurrentBindingLifecycle.Facts(item);
        byte[] bytes = Open(target, null, item.Receipt, facts);
        try { return JsonSerializer.Deserialize<Hexalith.Parties.Domain.ProtectedBindingOutcome>(bytes, Hexalith.Parties.Contracts.PartiesJsonOptions.Default)!; }
        finally { CryptographicOperations.ZeroMemory(bytes); }
    }

    public bool Has(AggregateIdentity target, string key) => _keys.ContainsKey((target, key));
    public int Grants(AggregateIdentity target) => _keys.Keys.Count(k => k.Item1 == target && k.Item2.Length == 32);
    public bool IsDestroyed(AggregateIdentity target) => _destroyed.Contains(target);
    public bool IsLive(AggregateIdentity target, string grantKey, DateTimeOffset now)
        => !IsDestroyed(target) && Has(target, grantKey) && _heads[target].Last is { } e
            && e.GrantKey == grantKey && e.EffectiveAt <= now && now < e.ValidUntil;

    public byte[] Authenticate(AggregateIdentity target, byte[] data) => Mac(target, "authenticate", data);
    public byte[] CompareIntent(AggregateIdentity target, byte[] data) => Mac(target, "compare", data);

    private byte[] Mac(AggregateIdentity target, string purpose, byte[] data)
    {
        lock (fence) return HMACSHA256.HashData(_keys[(target, purpose)], data);
    }

    public byte[] Seal(AggregateIdentity target, string? grantKey, byte[] plaintext, byte[] associatedData)
    {
        lock (fence)
        {
            byte[] result = new byte[plaintext.Length + 28];
            RandomNumberGenerator.Fill(result.AsSpan(0, 12));
            using var aes = new AesGcm(_keys[(target, grantKey ?? "receipt")], 16);
            aes.Encrypt(result.AsSpan(0, 12), plaintext, result.AsSpan(28), result.AsSpan(12, 16), associatedData);
            if (CorruptSeal) result[^1] ^= 1;
            return result;
        }
    }

    public bool VerifySeal(AggregateIdentity target, string? grantKey, byte[] ciphertext, byte[] plaintext, byte[] associatedData)
    {
        lock (fence)
        {
            if (!Available || grantKey is not null && !_attempts.ContainsValue(grantKey)) return false;
            byte[] copy = new byte[plaintext.Length];
            try
            {
                using var aes = new AesGcm(_keys[(target, grantKey ?? "receipt")], 16);
                aes.Decrypt(ciphertext.AsSpan(0, 12), ciphertext.AsSpan(28), ciphertext.AsSpan(12, 16), copy, associatedData);
                return CryptographicOperations.FixedTimeEquals(copy, plaintext);
            }
            finally { CryptographicOperations.ZeroMemory(copy); }
        }
    }

    public byte[] Open(AggregateIdentity target, string? grantKey, byte[] ciphertext, byte[] associatedData)
    {
        lock (fence)
        {
            if (grantKey is not null)
            {
                Opens.Add(grantKey);
                if (!IsLive(target, grantKey, clock.UtcNow)) throw new InvalidOperationException();
            }
            byte[] result = new byte[ciphertext.Length - 28];
            using var aes = new AesGcm(_keys[(target, grantKey ?? "receipt")], 16);
            aes.Decrypt(ciphertext.AsSpan(0, 12), ciphertext.AsSpan(28), ciphertext.AsSpan(12, 16), result, associatedData);
            return result;
        }
    }
}
