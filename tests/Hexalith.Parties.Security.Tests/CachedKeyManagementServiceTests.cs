using Hexalith.Parties.Contracts.Security;
using Hexalith.Parties.Security;

using NSubstitute;

using Shouldly;
using System.Diagnostics;

namespace Hexalith.Parties.Security.Tests;

public class CachedKeyManagementServiceTests
{
    private readonly IPartyKeyManagementService _inner = Substitute.For<IPartyKeyManagementService>();

    private CachedPartyKeyManagementService CreateService() => new(_inner);

    [Theory]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public async Task InFlightLookupCannotRefillAfterLocalEviction(bool versioned, bool failure)
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        var pending = new TaskCompletionSource<byte[]>(TaskCreationOptions.RunContinuationsAsynchronously);
        Task<byte[]> Read(IPartyKeyManagementService keys) => versioned
            ? keys.GetKeyVersionAsync("acme", "p1", 1, token)
            : keys.GetKeyAsync("acme", "p1", token);
        Read(_inner).Returns(pending.Task, Task.FromException<byte[]>(new IOException()));
        _inner.DeleteKeyAsync("acme", "p1", token).Returns(failure
            ? Task.FromException<ErasureCertificate>(new IOException())
            : Task.FromResult(new ErasureCertificate
            {
                PartyId = "p1", TenantId = "acme", Timestamp = DateTimeOffset.UtcNow,
                KeyVersionsDestroyed = [1], VerificationStatus = ErasureVerificationStatus.Verified,
            }));
        CachedPartyKeyManagementService service = CreateService();
        Task<byte[]> late = Read(service);
        if (failure)
        {
            await Should.ThrowAsync<IOException>(() => service.DeleteKeyAsync("acme", "p1", token));
        }
        else
        {
            await service.DeleteKeyAsync("acme", "p1", token);
        }

        pending.SetResult(new byte[32]);
        await Should.ThrowAsync<InvalidOperationException>(() => late);
        await Should.ThrowAsync<IOException>(() => Read(service));
    }

    [Fact]
    public async Task DeleteFailureAlsoEvictsLocalKey()
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        _inner.GetKeyAsync("acme", "p1", token).Returns(new byte[32]);
        _inner.DeleteKeyAsync("acme", "p1", token).Returns(Task.FromException<ErasureCertificate>(new IOException()));
        CachedPartyKeyManagementService service = CreateService();
        await service.GetKeyAsync("acme", "p1", token);
        await Should.ThrowAsync<IOException>(() => service.DeleteKeyAsync("acme", "p1", token));
        await service.GetKeyAsync("acme", "p1", token);
        await _inner.Received(2).GetKeyAsync("acme", "p1", token);
    }

    [Fact]
    public async Task GetKeyAsync_CacheHit_DoesNotCallInner()
    {
        byte[] key = new byte[32];
        Random.Shared.NextBytes(key);
        _inner.GetKeyAsync("acme", "p1", Arg.Any<CancellationToken>()).Returns((byte[])key.Clone());

        CachedPartyKeyManagementService service = CreateService();
        await service.GetKeyAsync("acme", "p1"); // Cache miss — calls inner
        await service.GetKeyAsync("acme", "p1"); // Cache hit — should NOT call inner

        await _inner.Received(1).GetKeyAsync("acme", "p1", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetKeyAsync_DifferentParties_CallsInnerForEach()
    {
        byte[] key = new byte[32];
        _inner.GetKeyAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns((byte[])key.Clone());

        CachedPartyKeyManagementService service = CreateService();
        await service.GetKeyAsync("acme", "p1");
        await service.GetKeyAsync("acme", "p2");

        await _inner.Received(1).GetKeyAsync("acme", "p1", Arg.Any<CancellationToken>());
        await _inner.Received(1).GetKeyAsync("acme", "p2", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreateKeyAsync_DelegatesToInner()
    {
        var expected = new PartyKeyInfo
        {
            KeyId = "acme/parties/p1/v1",
            Version = 1,
            TenantId = "acme",
            PartyId = "p1",
            Algorithm = EncryptionAlgorithm.AES256GCM,
            CreatedAt = DateTimeOffset.UtcNow,
        };
        _inner.CreateKeyAsync("acme", "p1", Arg.Any<CancellationToken>()).Returns(expected);

        PartyKeyInfo result = await CreateService().CreateKeyAsync("acme", "p1");

        result.ShouldBe(expected);
    }

    [Fact]
    public async Task RotateKeyAsync_InvalidatesCacheForParty()
    {
        byte[] oldKey = new byte[32];
        byte[] newKey = new byte[32];
        Random.Shared.NextBytes(oldKey);
        Random.Shared.NextBytes(newKey);

        _inner.GetKeyAsync("acme", "p1", Arg.Any<CancellationToken>())
            .Returns(oldKey, newKey);
        _inner.RotateKeyAsync("acme", "p1", Arg.Any<CancellationToken>())
            .Returns(new PartyKeyInfo
            {
                KeyId = "acme/parties/p1/v2",
                Version = 2,
                TenantId = "acme",
                PartyId = "p1",
                Algorithm = EncryptionAlgorithm.AES256GCM,
                CreatedAt = DateTimeOffset.UtcNow,
            });

        CachedPartyKeyManagementService service = CreateService();
        await service.GetKeyAsync("acme", "p1"); // Cache the key
        await service.RotateKeyAsync("acme", "p1"); // Should invalidate cache
        await service.GetKeyAsync("acme", "p1"); // Should call inner again

        await _inner.Received(2).GetKeyAsync("acme", "p1", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task DeleteKeyAsync_InvalidatesCacheForParty()
    {
        byte[] key = new byte[32];
        _inner.GetKeyAsync("acme", "p1", Arg.Any<CancellationToken>()).Returns((byte[])key.Clone());
        _inner.DeleteKeyAsync("acme", "p1", Arg.Any<CancellationToken>()).Returns(new ErasureCertificate
        {
            PartyId = "p1",
            TenantId = "acme",
            Timestamp = DateTimeOffset.UtcNow,
            KeyVersionsDestroyed = [1],
            VerificationStatus = ErasureVerificationStatus.Verified,
        });

        CachedPartyKeyManagementService service = CreateService();
        await service.GetKeyAsync("acme", "p1"); // Cache the key
        await service.DeleteKeyAsync("acme", "p1"); // Should invalidate cache

        // The cache entry should be evicted (key material zeroed)
        // Subsequent call would go to inner again
        await service.GetKeyAsync("acme", "p1");
        await _inner.Received(2).GetKeyAsync("acme", "p1", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetKeyAsync_CacheHit_StaysWellUnderOneSecond_WhenBackendIsSlow()
    {
        byte[] key = new byte[32];
        Random.Shared.NextBytes(key);
        _inner.GetKeyAsync("acme", "p1", Arg.Any<CancellationToken>()).Returns(async _ =>
        {
            await Task.Delay(TimeSpan.FromMilliseconds(250)).ConfigureAwait(false);
            return (byte[])key.Clone();
        });

        CachedPartyKeyManagementService service = CreateService();
        _ = await service.GetKeyAsync("acme", "p1");

        Stopwatch stopwatch = Stopwatch.StartNew();
        _ = await service.GetKeyAsync("acme", "p1");
        stopwatch.Stop();

        stopwatch.Elapsed.ShouldBeLessThan(TimeSpan.FromSeconds(1));
    }

    [Fact]
    public async Task GetKeyVersionAsync_CacheHit_DoesNotCallInner()
    {
        byte[] key = new byte[32];
        Random.Shared.NextBytes(key);
        _inner.GetKeyVersionAsync("acme", "p1", 2, Arg.Any<CancellationToken>()).Returns((byte[])key.Clone());

        CachedPartyKeyManagementService service = CreateService();
        await service.GetKeyVersionAsync("acme", "p1", 2); // Cache miss
        await service.GetKeyVersionAsync("acme", "p1", 2); // Cache hit

        await _inner.Received(1).GetKeyVersionAsync("acme", "p1", 2, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetKeyVersionAsync_DifferentVersions_CallsInnerForEach()
    {
        byte[] key = new byte[32];
        _inner.GetKeyVersionAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns((byte[])key.Clone());

        CachedPartyKeyManagementService service = CreateService();
        await service.GetKeyVersionAsync("acme", "p1", 1);
        await service.GetKeyVersionAsync("acme", "p1", 2);

        await _inner.Received(1).GetKeyVersionAsync("acme", "p1", 1, Arg.Any<CancellationToken>());
        await _inner.Received(1).GetKeyVersionAsync("acme", "p1", 2, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RotateKeyAsync_EvictsVersionedCacheEntries()
    {
        byte[] key = new byte[32];
        Random.Shared.NextBytes(key);
        _inner.GetKeyVersionAsync("acme", "p1", 1, Arg.Any<CancellationToken>()).Returns((byte[])key.Clone());
        _inner.RotateKeyAsync("acme", "p1", Arg.Any<CancellationToken>())
            .Returns(new PartyKeyInfo
            {
                KeyId = "acme/parties/p1/v2",
                Version = 2,
                TenantId = "acme",
                PartyId = "p1",
                Algorithm = EncryptionAlgorithm.AES256GCM,
                CreatedAt = DateTimeOffset.UtcNow,
            });

        CachedPartyKeyManagementService service = CreateService();
        await service.GetKeyVersionAsync("acme", "p1", 1); // Cache version 1
        await service.RotateKeyAsync("acme", "p1"); // Should evict all cached entries for party
        await service.GetKeyVersionAsync("acme", "p1", 1); // Should call inner again

        await _inner.Received(2).GetKeyVersionAsync("acme", "p1", 1, Arg.Any<CancellationToken>());
    }
}
