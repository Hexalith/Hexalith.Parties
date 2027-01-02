using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

using Hexalith.EventStore.Client.Projections;
using Hexalith.Parties.Projections.Configuration;
using Hexalith.Parties.Projections.Models;

using Microsoft.Extensions.Options;

namespace Hexalith.Parties.Search;

/// <summary>SDK persistence for bounded ingestion metadata, cleanup receipts and admission generations.</summary>
internal sealed class PartyMemoryIngestionIntentStore(
    IReadModelStore store,
    IOptions<PartyMemoryUnitMappingStoreOptions> options,
    IOptions<PartySdkReadModelOptions>? projectionOptions = null) : IPartyMemoryIngestionIntentStore
{
    /// <summary>Maximum retained attempts and receipts per party; exhaustion blocks submission.</summary>
    internal const int Capacity = 1024;

    private readonly string _storeName = options.Value.StateStoreName;

    /// <inheritdoc/>
    public async Task ProbeAsync(CancellationToken cancellationToken)
    {
        if (store is not IReadModelConditionalEraser eraser || store is not IReadModelExpiringStore expiring)
        {
            throw new InvalidOperationException("memory-ingestion-probe-capabilities-unavailable");
        }

        const string tenant = "_health-probe";
        string party = $"_health-probe-{Guid.NewGuid():N}";
        string key = Key(tenant, party);
        var intent = new PartyMemoryIngestionIntent("_probe-attempt", "_probe-case", "urn:_probe");
        bool primaryFailed = true;
        try
        {
            var probeStore = new PartyMemoryProbeReadModelStore(store, expiring, _storeName, key);
            var probe = new PartyMemoryIngestionIntentStore(probeStore, options, projectionOptions);
            _ = await probe.RegisterAsync(tenant, party, intent, cancellationToken).ConfigureAwait(false);
            ReadModelEntry<PartyMemoryIngestionInventory> read = await store.GetAsync<PartyMemoryIngestionInventory>(
                _storeName, key, cancellationToken).ConfigureAwait(false);
            if (!IsProbeInventory(read.Value, intent) || string.IsNullOrWhiteSpace(read.ETag))
            {
                throw new InvalidOperationException("memory-ingestion-probe-roundtrip-failed");
            }

            primaryFailed = false;
        }
        finally
        {
            try
            {
                // A failed/cancelled write can have committed. Always read back and dispose only
                // this invocation's exact reserved sentinel under an independent bounded budget.
                using var cleanupBudget = new CancellationTokenSource(TimeSpan.FromSeconds(5));
                ReadModelEntry<PartyMemoryIngestionInventory> current = await store.GetAsync<PartyMemoryIngestionInventory>(
                    _storeName, key, cleanupBudget.Token).ConfigureAwait(false);
                if (current.Value is not null)
                {
                    if (!IsProbeInventory(current.Value, intent) || string.IsNullOrWhiteSpace(current.ETag)
                        || !await eraser.TryEraseAsync(_storeName, key, current.ETag, cleanupBudget.Token).ConfigureAwait(false))
                    {
                        throw new InvalidOperationException("memory-ingestion-probe-cleanup-failed");
                    }
                }

                ReadModelEntry<PartyMemoryIngestionInventory> absent = await store.GetAsync<PartyMemoryIngestionInventory>(
                    _storeName, key, cleanupBudget.Token).ConfigureAwait(false);
                if (absent.Value is not null || !string.IsNullOrEmpty(absent.ETag))
                {
                    throw new InvalidOperationException("memory-ingestion-probe-cleanup-unverified");
                }
            }
            catch (Exception) when (primaryFailed)
            {
                // Preserve the primary read/write/cancellation failure, including its stack.
            }
        }

        cancellationToken.ThrowIfCancellationRequested();
    }

    private static bool IsProbeInventory(PartyMemoryIngestionInventory? inventory, PartyMemoryIngestionIntent intent)
        => inventory is { CleanupRequested: false, PermanentCleanup: false, Generation: 0 }
            && inventory.Intents.SequenceEqual([intent]) && (inventory.CleanupReceipts?.Count ?? 0) == 0;

    /// <inheritdoc/>
    public async Task<PartyMemoryIngestionRegistration> RegisterAsync(string tenantId, string partyId, PartyMemoryIngestionIntent intent, CancellationToken cancellationToken)
    {
        bool created = false;
        string attemptId = intent.AttemptId;
        PartyMemoryIngestionInventory saved = await ChangeAsync(tenantId, partyId, current =>
        {
            created = false;
            if (current.CleanupRequested)
            {
                throw new InvalidOperationException("memory-ingestion-cleanup-requested");
            }

            attemptId = current.Generation == 0 ? intent.AttemptId : Convert.ToHexStringLower(SHA256.HashData(
                Encoding.UTF8.GetBytes(intent.AttemptId + ":" + current.Generation.ToString(CultureInfo.InvariantCulture))));
            PartyMemoryIngestionIntent? existing = current.Intents.Find(item => item.AttemptId == attemptId);
            if (existing is not null)
            {
                for (int hop = 0; existing.SuccessorAttemptId is not null && hop < Capacity; hop++)
                {
                    existing = current.Intents.Single(item => item.AttemptId == existing.SuccessorAttemptId);
                    attemptId = existing.AttemptId;
                }
                if (existing.SuccessorAttemptId is not null) { throw new InvalidOperationException("memory-ingestion-successor-cycle"); }
                if (existing.CaseId != intent.CaseId || existing.SourceUri != intent.SourceUri
                    || (intent.ProducerAuthority is not null && existing.ProducerAuthority != intent.ProducerAuthority)
                    || (intent.RefreshProtocolVersion is not null && (existing.RefreshProtocolVersion != intent.RefreshProtocolVersion
                        || existing.SourceRevisionNumber != intent.SourceRevisionNumber || string.IsNullOrWhiteSpace(existing.RefreshIdentityDigest))))
                {
                    throw new InvalidOperationException("memory-ingestion-intent-identity-mismatch");
                }

                if (existing.SubmissionRejected)
                {
                    if (existing.WorkflowInstanceId is not null || existing.MemoryUnitId is not null)
                    { throw new InvalidOperationException("memory-ingestion-rejected-attempt-has-producer"); }
                    created = true;
                    // Refresh preparation keeps non-admission proof until the final claim.
                    // Already submitted or ambiguous attempts never enter this branch.
                    return current with { Intents = [.. current.Intents.Select(item => item.AttemptId == attemptId
                        ? item with { SubmissionRejected = intent.SubmissionRejected, RefreshIdentityDigest = intent.RefreshIdentityDigest } : item)] };
                }

                return current;
            }

            if (current.Intents.Count + (current.CleanupReceipts?.Count ?? 0) >= Capacity)
            {
                throw new InvalidOperationException("memory-ingestion-intent-capacity");
            }

            created = true;
            return current with { Intents = [.. current.Intents, intent with { AttemptId = attemptId, Generation = current.Generation }] };
        }, cancellationToken).ConfigureAwait(false);
        return new(saved.Intents.Single(item => item.AttemptId == attemptId), created);
    }

    /// <inheritdoc/>
    public async Task<bool> TryClaimSubmissionAsync(string tenantId, string partyId, PartyMemoryIngestionIntent prepared, CancellationToken cancellationToken)
    {
        bool claimed = false;
        _ = await ChangeAsync(tenantId, partyId, current =>
        {
            claimed = !current.CleanupRequested && current.Generation == prepared.Generation
                && prepared is { SubmissionRejected: true, WorkflowInstanceId: null, MemoryUnitId: null, SuccessorAttemptId: null }
                && current.Intents.Contains(prepared);
            return claimed ? current with { Intents = [.. current.Intents.Select(item => item == prepared
                ? item with { SubmissionRejected = false } : item)] } : current;
        }, cancellationToken).ConfigureAwait(false);
        return claimed;
    }

    /// <inheritdoc/>
    public async Task RegisterSupersededSuccessorAsync(string tenantId, string partyId, PartyMemoryIngestionIntent prior,
        string supersededOutputId, string? currentPredecessor, CancellationToken cancellationToken)
    {
        _ = await ChangeAsync(tenantId, partyId, current =>
        {
            if (current.CleanupRequested || current.Generation != prior.Generation) { throw new InvalidOperationException("memory-ingestion-cleanup-requested"); }
            PartyMemoryIngestionIntent existing = current.Intents.Single(item => item.AttemptId == prior.AttemptId);
            if (existing.SuccessorAttemptId is not null) { return current; }
            if (existing.WorkflowInstanceId != prior.WorkflowInstanceId || existing.CaseId != prior.CaseId || existing.SourceUri != prior.SourceUri
                || existing.MemoryUnitId is not null || string.IsNullOrWhiteSpace(supersededOutputId))
            {
                throw new InvalidOperationException("memory-ingestion-superseded-identity-mismatch");
            }
            if (current.Intents.Count + (current.CleanupReceipts?.Count ?? 0) >= Capacity) { throw new InvalidOperationException("memory-ingestion-intent-capacity"); }
            string successorId = Convert.ToHexStringLower(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(new
                { Prior = prior.AttemptId, CurrentPredecessor = currentPredecessor })));
            var successor = new PartyMemoryIngestionIntent(successorId, prior.CaseId, prior.SourceUri, Generation: current.Generation,
                SubmissionRejected: true, ProducerAuthority: prior.ProducerAuthority, RefreshProtocolVersion: prior.RefreshProtocolVersion,
                SourceRevisionNumber: prior.SourceRevisionNumber, RefreshIdentityDigest: prior.RefreshIdentityDigest);
            return current with { Intents = [.. current.Intents.Select(item => item == existing ? item with
            {
                MemoryUnitId = supersededOutputId, RequiresTerminalEvidence = false, SuccessorAttemptId = successorId,
            } : item), successor] };
        }, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public async Task UpdateAsync(string tenantId, string partyId, PartyMemoryIngestionIntent intent, CancellationToken cancellationToken)
    {
        _ = await ChangeAsync(tenantId, partyId, current =>
        {
            PartyMemoryIngestionIntent existing = current.Intents.Concat(current.CleanupReceipts ?? [])
                .FirstOrDefault(item => item.AttemptId == intent.AttemptId)
                ?? throw new InvalidOperationException("memory-ingestion-intent-missing");
            if (existing.CaseId != intent.CaseId || existing.SourceUri != intent.SourceUri
                || existing.Generation != intent.Generation
                || existing.ProducerAuthority != intent.ProducerAuthority
                || existing.AbsenceAuthority != intent.AbsenceAuthority
                || existing.RefreshProtocolVersion != intent.RefreshProtocolVersion
                || existing.SourceRevisionNumber != intent.SourceRevisionNumber
                || existing.RefreshIdentityDigest != intent.RefreshIdentityDigest
                || (existing.WorkflowInstanceId is not null && existing.WorkflowInstanceId != intent.WorkflowInstanceId)
                || (existing.MemoryUnitId is not null && existing.MemoryUnitId != intent.MemoryUnitId)
                || (intent.SubmissionRejected && (intent.WorkflowInstanceId is not null || intent.MemoryUnitId is not null)))
            {
                throw new InvalidOperationException("memory-ingestion-intent-identity-mismatch");
            }

            if (existing.SuccessorAttemptId is not null) { return current; }
            // A delayed recovery write cannot unset an already verified absence receipt.
            if ((current.CleanupReceipts ?? []).Any(item => item.AttemptId == intent.AttemptId))
            {
                return current;
            }

            if (intent.CleanupSettled)
            {
                throw new InvalidOperationException("memory-ingestion-intent-identity-mismatch");
            }

            return current with
            {
                Intents = [.. current.Intents.Select(item => item.AttemptId == intent.AttemptId ? intent with { TerminalObservationId = existing.TerminalObservationId } : item)],
            };
        }, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public async Task<IReadOnlyList<PartyMemoryIngestionIntent>> BeginCleanupAsync(string tenantId, string partyId, CancellationToken cancellationToken, bool permanent = true)
    {
        PartyMemoryIngestionInventory inventory = await ChangeAsync(tenantId, partyId, current => current with
        {
            CleanupRequested = true,
            PermanentCleanup = current.PermanentCleanup || permanent,
        }, cancellationToken).ConfigureAwait(false);
        // Retained receipts reconcile mappings published by a writer after an earlier cleanup.
        return CleanupSnapshot(inventory);
    }

    /// <inheritdoc/>
    public async Task ConfirmDirectCleanupAsync(string tenantId, string partyId, string caseId,
        IReadOnlyCollection<PartyMemoryIngestionIntent> expected, IReadOnlyList<PartyMemoryIngestionIntent> confirmed,
        string producerAuthority, CancellationToken cancellationToken)
    {
        HashSet<PartyMemoryIngestionIntent> expectedItems = [.. expected];
        HashSet<PartyMemoryIngestionIntent> targets = [.. confirmed];
        if (!targets.IsSubsetOf(expectedItems)
            || targets.Any(item => item.CleanupSettled || item.CaseId != caseId || item.ProducerAuthority != producerAuthority))
        {
            throw new InvalidOperationException("memory-ingestion-direct-cleanup-scope-mismatch");
        }

        _ = await ChangeAsync(tenantId, partyId, current =>
        {
            RequireCleanupSnapshot(current, caseId, expectedItems);

            // The conditional write arbitrates with inventory imports on the same durable key.
            return targets.Count == 0 ? current : Settle(current, targets, producerAuthority);
        }, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public Task<PartyMemoryIngestionIntent> SetTerminalObservationAsync(string tenantId, string partyId,
        PartyMemoryIngestionIntent snapshot, string? observationId, CancellationToken cancellationToken)
        => ReplaceCleanupIntentAsync(tenantId, partyId, snapshot, snapshot with { TerminalObservationId = observationId }, cancellationToken);

    /// <inheritdoc/>
    public Task<PartyMemoryIngestionIntent> RetainTerminalStatusAsync(string tenantId, string partyId,
        PartyMemoryIngestionIntent snapshot, string canonicalId, string producerAuthority, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(canonicalId);
        ArgumentException.ThrowIfNullOrWhiteSpace(producerAuthority);
        if (snapshot.CleanupSettled || snapshot.SubmissionRejected || string.IsNullOrWhiteSpace(snapshot.WorkflowInstanceId)
            || (snapshot.ProducerAuthority is not null && snapshot.ProducerAuthority != producerAuthority)
            || (snapshot.MemoryUnitId is not null && snapshot.MemoryUnitId != canonicalId))
        {
            throw new InvalidOperationException("memory-ingestion-terminal-status-identity-mismatch");
        }

        PartyMemoryIngestionIntent retained = snapshot with
        {
            MemoryUnitId = canonicalId,
            RequiresTerminalEvidence = false,
            ProducerAuthority = producerAuthority,
            TerminalObservationId = null,
        };
        return ReplaceCleanupIntentAsync(tenantId, partyId, snapshot, retained, cancellationToken);
    }

    private async Task<PartyMemoryIngestionIntent> ReplaceCleanupIntentAsync(string tenantId, string partyId,
        PartyMemoryIngestionIntent snapshot, PartyMemoryIngestionIntent retained, CancellationToken cancellationToken)
    {
        _ = await ChangeAsync(tenantId, partyId, current => current.CleanupRequested && current.Intents.Contains(snapshot)
            ? current with { Intents = [.. current.Intents.Select(item => item == snapshot ? retained : item)] }
            : throw new InvalidOperationException("memory-ingestion-cleanup-snapshot-changed"), cancellationToken).ConfigureAwait(false);
        return retained;
    }

    /// <inheritdoc/>
    public async Task<PartyMemoryIngestionIntent> RetainLegacyAsync(string tenantId, string partyId,
        PartyMemoryUnitMappingEntry mapping, string caseId, string canonicalId, CancellationToken cancellationToken,
        string? producerAuthority = null, bool requirePending = false,
        IReadOnlyCollection<PartyMemoryIngestionIntent>? expectedCase = null)
    {
        ArgumentNullException.ThrowIfNull(mapping);
        ArgumentException.ThrowIfNullOrWhiteSpace(caseId);
        ArgumentException.ThrowIfNullOrWhiteSpace(canonicalId);
        string attemptId = "legacy-" + Convert.ToHexStringLower(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(
            new { mapping.MemoryUnitId, mapping.SourceUri, CaseId = caseId, ProducerAuthority = producerAuthority })));
        PartyMemoryIngestionIntent? retained = null;
        _ = await ChangeAsync(tenantId, partyId, current =>
        {
            if (!current.CleanupRequested)
            {
                throw new InvalidOperationException("memory-ingestion-cleanup-not-requested");
            }

            if (requirePending && (current.CleanupReceipts ?? []).Any(item => item.AttemptId == attemptId))
            {
                throw new InvalidOperationException("memory-ingestion-legacy-snapshot-changed");
            }

            PartyMemoryIngestionIntent? receipt = requirePending ? null : (current.CleanupReceipts ?? []).FirstOrDefault(item =>
                item.CaseId == caseId && item.MemoryUnitId == canonicalId
                && !string.IsNullOrWhiteSpace(producerAuthority) && item.AbsenceAuthority == producerAuthority);
            if (receipt is not null && expectedCase is not null)
            {
                RequireCleanupSnapshot(current, caseId, expectedCase);
            }

            if (receipt is not null && (receipt.WorkflowInstanceId == mapping.MemoryUnitId || receipt.MemoryUnitId == mapping.MemoryUnitId))
            {
                retained = receipt with { CleanupSettled = true };
                return current;
            }

            PartyMemoryIngestionIntent? existing = current.Intents.Find(item => item.AttemptId == attemptId);
            if (existing is not null)
            {
                if (existing.CaseId != caseId || existing.SourceUri != mapping.SourceUri
                    || existing.WorkflowInstanceId != mapping.MemoryUnitId || existing.MemoryUnitId != canonicalId)
                {
                    throw new InvalidOperationException("memory-ingestion-intent-identity-mismatch");
                }

                retained = existing;
                return current;
            }

            if (current.Intents.Count + (current.CleanupReceipts?.Count ?? 0) >= Capacity)
            {
                throw new InvalidOperationException("memory-ingestion-intent-capacity");
            }

            retained = new(attemptId, caseId, mapping.SourceUri, mapping.MemoryUnitId, canonicalId, current.Generation,
                CleanupSettled: receipt is not null, ProducerAuthority: producerAuthority, AbsenceAuthority: receipt?.AbsenceAuthority);
            // A different legacy workflow still needs its own durable association, even
            // when an existing canonical receipt supplies the already verified absence.
            return receipt is null
                ? current with { Intents = [.. current.Intents, retained] }
                : current with { CleanupReceipts = [.. current.CleanupReceipts ?? [], retained] };
        }, cancellationToken).ConfigureAwait(false);
        return retained!;
    }

    /// <inheritdoc/>
    public async Task<bool> RetainDiscoveredAsync(string tenantId, string partyId, string caseId, string sourceUri, string? workflowId,
        string? canonicalId, string? retryIdentityHash, bool terminalVerified, CancellationToken cancellationToken, string? producerAuthority = null,
        bool requireTerminalEvidence = false, (string? ProtocolVersion, long? SourceRevision, string? IdentityDigest) admission = default,
        bool unitPresent = false)
    {
        bool[] retained = await RetainDiscoveredBatchAsync(
            tenantId,
            partyId,
            [new PartyMemoryDiscoveredIngestion(caseId, sourceUri, workflowId, canonicalId, retryIdentityHash, terminalVerified,
                producerAuthority, requireTerminalEvidence, admission, unitPresent)],
            cancellationToken).ConfigureAwait(false);
        return retained[0];
    }

    /// <inheritdoc/>
    public async Task<bool[]> RetainDiscoveredBatchAsync(string tenantId, string partyId,
        IReadOnlyList<PartyMemoryDiscoveredIngestion> items, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(items);
        if (items.Count == 0)
        {
            return [];
        }

        string expectedSourceUri = PartyMemoryUrn.Build(tenantId, partyId);
        bool[] retained = new bool[items.Count];
        _ = await ChangeAsync(tenantId, partyId, current =>
        {
            List<PartyMemoryIngestionIntent> intents = [.. current.Intents];
            List<PartyMemoryIngestionIntent> receipts = [.. current.CleanupReceipts ?? []];
            bool mutated = false;
            Dictionary<string, List<int>>? intentsByWorkflow = null;
            Dictionary<string, List<int>>? intentsByUnit = null;
            Dictionary<string, List<int>>? receiptsByWorkflow = null;
            Dictionary<string, List<int>>? receiptsByUnit = null;

            void BuildIndexes()
            {
                intentsByWorkflow = new Dictionary<string, List<int>>(StringComparer.Ordinal);
                intentsByUnit = new Dictionary<string, List<int>>(StringComparer.Ordinal);
                for (int i = 0; i < intents.Count; i++)
                {
                    IndexIntent(intentsByWorkflow, intentsByUnit, intents[i], i);
                }

                receiptsByWorkflow = new Dictionary<string, List<int>>(StringComparer.Ordinal);
                receiptsByUnit = new Dictionary<string, List<int>>(StringComparer.Ordinal);
                for (int i = 0; i < receipts.Count; i++)
                {
                    IndexIntent(receiptsByWorkflow, receiptsByUnit, receipts[i], i);
                }
            }

            void InvalidateIndexes()
            {
                intentsByWorkflow = null;
                intentsByUnit = null;
                receiptsByWorkflow = null;
                receiptsByUnit = null;
            }

            for (int itemIndex = 0; itemIndex < items.Count; itemIndex++)
            {
                PartyMemoryDiscoveredIngestion item = items[itemIndex];
                if (!current.CleanupRequested || item.SourceUri != expectedSourceUri
                    || string.IsNullOrWhiteSpace(item.CaseId)
                    || (string.IsNullOrWhiteSpace(item.WorkflowId) && string.IsNullOrWhiteSpace(item.CanonicalId))
                    || (item.UnitPresent && (item.WorkflowId is not null || string.IsNullOrWhiteSpace(item.ProducerAuthority))))
                {
                    throw new InvalidOperationException("memory-ingestion-remote-scope-mismatch");
                }

                PartyMemoryIngestionIntent? typedRetry = item.RetryIdentityHash is null ? null : intents.Find(candidate =>
                    PartyMemoryIngestionEvidence.HasTypedRefreshAdmission(candidate)
                    && (candidate.WorkflowInstanceId is null || item.Admission.ProtocolVersion is not null)
                    && PartyMemoryIngestionEvidence.RetryIdentityHash(candidate.AttemptId) == item.RetryIdentityHash);
                if (typedRetry is not null && (typedRetry.CaseId != item.CaseId || typedRetry.SourceUri != item.SourceUri || item.WorkflowId is null
                    || (typedRetry.WorkflowInstanceId is not null && typedRetry.WorkflowInstanceId != item.WorkflowId)
                    || item.RequireTerminalEvidence || string.IsNullOrWhiteSpace(item.ProducerAuthority) || typedRetry.ProducerAuthority != item.ProducerAuthority
                    || !PartyMemoryIngestionEvidence.MatchesRefreshAdmission(typedRetry,
                        item.Admission.ProtocolVersion, item.Admission.SourceRevision, item.Admission.IdentityDigest)))
                {
                    retained[itemIndex] = false;
                    continue;
                }

                retained[itemIndex] = true;
                if (intentsByWorkflow is null && (items.Count > 1 || intents.Count + receipts.Count >= 16))
                {
                    BuildIndexes();
                }

                PartyMemoryIngestionIntent? existing = typedRetry;
                bool existingIsReceipt = false;
                if (existing is null)
                {
                    existing = FindMatchingIntent(intents, intentsByWorkflow, intentsByUnit, item, isReceipt: false);
                    if (existing is null && !item.UnitPresent && !string.IsNullOrWhiteSpace(item.ProducerAuthority))
                    {
                        existing = FindMatchingIntent(receipts, receiptsByWorkflow, receiptsByUnit, item, isReceipt: true);
                        existingIsReceipt = existing is not null;
                    }
                }

                // A unit-only inventory row can precede the workflow row on another page.
                // Attach that observation to its producer without merging independent workflows.
                PartyMemoryIngestionIntent? unitObservation = item.WorkflowId is null || item.CanonicalId is null
                    ? null
                    : FindUnitObservation(intents, intentsByUnit, item);
                if (existing is null && unitObservation is not null)
                {
                    existing = unitObservation;
                    existingIsReceipt = false;
                }

                if (existing is not null)
                {
                    if (existing.MemoryUnitId is not null && item.CanonicalId is not null && existing.MemoryUnitId != item.CanonicalId)
                    {
                        throw new InvalidOperationException("memory-ingestion-remote-identity-mismatch");
                    }

                    if (existingIsReceipt)
                    {
                        continue;
                    }

                    bool unverifiedLegacyWorkflow = existing.ProducerAuthority is null && existing.WorkflowInstanceId is not null
                        && (item.WorkflowId is null || item.CanonicalId is null || !item.TerminalVerified);
                    PartyMemoryIngestionIntent captured = existing with
                    {
                        SubmissionRejected = false,
                        ProducerAuthority = existing.ProducerAuthority
                            ?? (item.WorkflowId is null && existing.WorkflowInstanceId is not null ? null : item.ProducerAuthority),
                        WorkflowInstanceId = existing.WorkflowInstanceId ?? item.WorkflowId,
                        MemoryUnitId = existing.MemoryUnitId ?? item.CanonicalId,
                        CleanupRevision = item.UnitPresent && existing.ProducerAuthority == item.ProducerAuthority
                            ? checked(existing.CleanupRevision + 1) : existing.CleanupRevision,
                        TerminalObservationId = item.TerminalVerified && item.WorkflowId is not null && item.CanonicalId is not null
                            ? null : existing.TerminalObservationId,
                        RequiresTerminalEvidence = item.RequireTerminalEvidence || unverifiedLegacyWorkflow || (item.WorkflowId is null ? existing.RequiresTerminalEvidence
                            : !item.TerminalVerified && (existing.RequiresTerminalEvidence || existing.WorkflowInstanceId is null || existing.MemoryUnitId is null)),
                    };
                    intents = [.. intents.Where(candidate => candidate == existing || candidate != unitObservation)
                        .Select(candidate => candidate == existing ? captured : candidate)];
                    mutated = true;
                    InvalidateIndexes();
                    continue;
                }

                string attemptId = "inventory-" + Convert.ToHexStringLower(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(
                    new { item.CaseId, item.WorkflowId, CanonicalId = item.WorkflowId is null ? item.CanonicalId : null, item.SourceUri, item.ProducerAuthority })));
                // Reopen the exact inventory slot, including any workflow alias adopted later.
                // Separate workflow receipts normally stay historical, but an exact scoped receipt
                // can carry the current obligation when no new slot is available.
                bool atCapacity = intents.Count + receipts.Count >= Capacity;
                if (item.UnitPresent)
                {
                    PartyMemoryIngestionIntent? reopened = receipts.Find(candidate => candidate.AttemptId == attemptId && MatchesUnitReceipt(candidate, item));
                    if (reopened is null && atCapacity)
                    {
                        reopened = receipts.Find(candidate => MatchesUnitReceipt(candidate, item));
                    }

                    if (reopened is not null)
                    {
                        intents.Add(reopened with
                        {
                            CleanupSettled = false,
                            AbsenceAuthority = null,
                            CleanupRevision = checked(reopened.CleanupRevision + 1),
                        });
                        receipts = [.. receipts.Where(candidate => candidate != reopened)];
                        mutated = true;
                        InvalidateIndexes();
                        continue;
                    }
                }

                if (atCapacity)
                {
                    throw new InvalidOperationException("memory-ingestion-intent-capacity");
                }

                var discovered = new PartyMemoryIngestionIntent(attemptId, item.CaseId, item.SourceUri, item.WorkflowId, item.CanonicalId, current.Generation,
                    RequiresTerminalEvidence: item.WorkflowId is not null && !item.TerminalVerified, ProducerAuthority: item.ProducerAuthority);
                intents.Add(discovered);
                if (intentsByWorkflow is not null && intentsByUnit is not null)
                {
                    IndexIntent(intentsByWorkflow, intentsByUnit, discovered, intents.Count - 1);
                }

                mutated = true;
            }

            if (!mutated)
            {
                return current;
            }

            return current with
            {
                Intents = intents,
                CleanupReceipts = current.CleanupReceipts is null && receipts.Count == 0 ? null : receipts,
            };
        }, cancellationToken).ConfigureAwait(false);
        return retained;

        static void IndexIntent(
            Dictionary<string, List<int>> byWorkflow,
            Dictionary<string, List<int>> byUnit,
            PartyMemoryIngestionIntent intent,
            int index)
        {
            if (intent.WorkflowInstanceId is not null)
            {
                if (!byWorkflow.TryGetValue(intent.WorkflowInstanceId, out List<int>? workflowIndices))
                {
                    workflowIndices = [];
                    byWorkflow.Add(intent.WorkflowInstanceId, workflowIndices);
                }

                workflowIndices.Add(index);
            }

            if (intent.MemoryUnitId is not null)
            {
                if (!byUnit.TryGetValue(intent.MemoryUnitId, out List<int>? unitIndices))
                {
                    unitIndices = [];
                    byUnit.Add(intent.MemoryUnitId, unitIndices);
                }

                unitIndices.Add(index);
            }
        }

        static PartyMemoryIngestionIntent? FindMatchingIntent(
            List<PartyMemoryIngestionIntent> candidates,
            Dictionary<string, List<int>>? byWorkflow,
            Dictionary<string, List<int>>? byUnit,
            PartyMemoryDiscoveredIngestion item,
            bool isReceipt)
        {
            if (item.RetryIdentityHash is null && byWorkflow is not null && byUnit is not null)
            {
                List<int>? indices = item.WorkflowId is not null
                    ? (byWorkflow.TryGetValue(item.WorkflowId, out List<int>? workflowIndices) ? workflowIndices : null)
                    : (item.CanonicalId is not null && byUnit.TryGetValue(item.CanonicalId, out List<int>? unitIndices) ? unitIndices : null);
                if (indices is null)
                {
                    return null;
                }

                for (int i = 0; i < indices.Count; i++)
                {
                    PartyMemoryIngestionIntent candidate = candidates[indices[i]];
                    if (MatchesDiscovered(candidate, item, isReceipt))
                    {
                        return candidate;
                    }
                }

                return null;
            }

            for (int i = 0; i < candidates.Count; i++)
            {
                PartyMemoryIngestionIntent candidate = candidates[i];
                if (MatchesDiscovered(candidate, item, isReceipt))
                {
                    return candidate;
                }
            }

            return null;
        }

        static bool MatchesDiscovered(PartyMemoryIngestionIntent candidate, PartyMemoryDiscoveredIngestion item, bool isReceipt)
            => candidate.CaseId == item.CaseId && candidate.SourceUri == item.SourceUri
                && (isReceipt
                    ? !string.IsNullOrWhiteSpace(item.ProducerAuthority) && candidate.AbsenceAuthority == item.ProducerAuthority
                    : candidate.ProducerAuthority is null || candidate.ProducerAuthority == item.ProducerAuthority)
                && ((item.WorkflowId is not null && candidate.WorkflowInstanceId == item.WorkflowId)
                    || (item.WorkflowId is null && candidate.MemoryUnitId == item.CanonicalId)
                    || (candidate.WorkflowInstanceId is null && item.RetryIdentityHash is not null
                        && PartyMemoryIngestionEvidence.RetryIdentityHash(candidate.AttemptId) == item.RetryIdentityHash));

        static PartyMemoryIngestionIntent? FindUnitObservation(
            List<PartyMemoryIngestionIntent> candidates,
            Dictionary<string, List<int>>? byUnit,
            PartyMemoryDiscoveredIngestion item)
        {
            if (byUnit is not null)
            {
                if (!byUnit.TryGetValue(item.CanonicalId!, out List<int>? indices))
                {
                    return null;
                }

                for (int i = 0; i < indices.Count; i++)
                {
                    PartyMemoryIngestionIntent candidate = candidates[indices[i]];
                    if (MatchesUnitObservation(candidate, item))
                    {
                        return candidate;
                    }
                }

                return null;
            }

            return candidates.Find(candidate => MatchesUnitObservation(candidate, item));
        }

        static bool MatchesUnitObservation(PartyMemoryIngestionIntent candidate, PartyMemoryDiscoveredIngestion item)
            => candidate.WorkflowInstanceId is null && candidate.MemoryUnitId == item.CanonicalId
                && candidate.CaseId == item.CaseId && candidate.SourceUri == item.SourceUri
                && candidate.ProducerAuthority == item.ProducerAuthority
                && candidate.AttemptId.StartsWith("inventory-", StringComparison.Ordinal);

        static bool MatchesUnitReceipt(PartyMemoryIngestionIntent receipt, PartyMemoryDiscoveredIngestion item)
            => !receipt.SubmissionRejected
                && receipt.CaseId == item.CaseId && receipt.SourceUri == item.SourceUri && receipt.MemoryUnitId == item.CanonicalId
                && receipt.ProducerAuthority == item.ProducerAuthority && receipt.AbsenceAuthority == item.ProducerAuthority;
    }

    /// <inheritdoc/>
    public async Task<string?> GetSourceClosureVersionAsync(string tenantId, string partyId, CancellationToken cancellationToken, string? producerAuthority = null)
    {
        PartyMemoryIngestionInventory? current = (await store.GetAsync<PartyMemoryIngestionInventory>(
            _storeName, Key(tenantId, partyId), cancellationToken).ConfigureAwait(false)).Value;
        return current is { CleanupRequested: true, PermanentCleanup: true, Intents.Count: 0 }
            && !string.IsNullOrWhiteSpace(producerAuthority) && current.SourceClosureAuthority == producerAuthority
            ? current.SourceClosureVersion : null;
    }

    /// <inheritdoc/>
    public async Task RetainSourceClosureVersionAsync(string tenantId, string partyId, string version, CancellationToken cancellationToken, string? producerAuthority = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(version);
        ArgumentException.ThrowIfNullOrWhiteSpace(producerAuthority);
        _ = await ChangeAsync(tenantId, partyId, current => current is { CleanupRequested: true, PermanentCleanup: true, Intents.Count: 0 }
            ? current with { SourceClosureVersion = version, SourceClosureAuthority = producerAuthority }
            : throw new InvalidOperationException("memory-source-closure-not-settled"), cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public async Task<bool> CanPublishAsync(string tenantId, string partyId, PartyMemoryIngestionIntent intent, CancellationToken cancellationToken)
    {
        PartyMemoryIngestionInventory? current = (await store.GetAsync<PartyMemoryIngestionInventory>(
            _storeName, Key(tenantId, partyId), cancellationToken).ConfigureAwait(false)).Value;
        return current is { CleanupRequested: false, PermanentCleanup: false }
            && current.Generation == intent.Generation && current.Intents.Contains(intent)
            && !(current.CleanupReceipts ?? []).Any(receipt => receipt.CaseId == intent.CaseId
                && receipt.MemoryUnitId is not null && receipt.MemoryUnitId == intent.MemoryUnitId);
    }

    /// <inheritdoc/>
    public async Task<bool> TryReopenAsync(string tenantId, string partyId, CancellationToken cancellationToken)
    {
        PartyMemoryIngestionInventory? observed = (await store.GetAsync<PartyMemoryIngestionInventory>(
            _storeName, Key(tenantId, partyId), cancellationToken).ConfigureAwait(false)).Value;
        if (observed is null || !observed.CleanupRequested)
        {
            return true;
        }

        if (observed.PermanentCleanup || observed.Intents.Count != 0)
        {
            return false;
        }

        string projectionStore = projectionOptions?.Value.ReadModelStateStoreName ?? "statestore";
        PartyIndexSdkReadModel? canonical = (await store.GetAsync<PartyIndexSdkReadModel>(projectionStore,
            PartySdkReadModelAddresses.Index(tenantId), cancellationToken).ConfigureAwait(false)).Value;
        if (canonical is not { Entries: not null, ErasureSequenceNumbers: not null, LastIndexedEvents: not null, LastSequenceNumbers: not null }
            || canonical.ErasureSequenceNumbers.ContainsKey(partyId)
            || !canonical.Entries.TryGetValue(partyId, out var entry)
            || entry is null || entry.IsErased || entry.Id != partyId)
        {
            return false;
        }

        PartyMemoryIngestionInventory saved = await ChangeAsync(tenantId, partyId, current =>
            current.CleanupRequested && !current.PermanentCleanup && current.Intents.Count == 0
                && current.Generation == observed.Generation
                ? current with { CleanupRequested = false, Generation = checked(current.Generation + 1) }
                : current, cancellationToken).ConfigureAwait(false);
        return !saved.CleanupRequested && !saved.PermanentCleanup;
    }

    /// <inheritdoc/>
    public async Task<IReadOnlyList<PartyMemoryIngestionIntent>> GetAsync(string tenantId, string partyId, CancellationToken cancellationToken)
        => (await store.GetAsync<PartyMemoryIngestionInventory>(_storeName, Key(tenantId, partyId), cancellationToken).ConfigureAwait(false)).Value?.Intents ?? [];

    /// <inheritdoc/>
    public async Task<int> RemoveAsync(string tenantId, string partyId, IReadOnlyList<PartyMemoryIngestionIntent> intents, CancellationToken cancellationToken, string? absenceAuthority = null)
    {
        HashSet<PartyMemoryIngestionIntent> targets = [.. intents];
        return (await ChangeAsync(tenantId, partyId, current => Settle(current, targets, absenceAuthority),
            cancellationToken).ConfigureAwait(false)).Intents.Count;
    }

    private static void RequireCleanupSnapshot(PartyMemoryIngestionInventory inventory, string caseId,
        IReadOnlyCollection<PartyMemoryIngestionIntent> expected)
    {
        if (!inventory.CleanupRequested || !CleanupSnapshot(inventory).Where(item => item.CaseId == caseId).ToHashSet().SetEquals(expected))
        {
            throw new InvalidOperationException("memory-ingestion-cleanup-snapshot-changed");
        }
    }

    private static IReadOnlyList<PartyMemoryIngestionIntent> CleanupSnapshot(PartyMemoryIngestionInventory inventory)
        => [.. inventory.Intents, .. (inventory.CleanupReceipts ?? []).Select(item => item with { CleanupSettled = true })];

    private static PartyMemoryIngestionInventory Settle(PartyMemoryIngestionInventory current,
        HashSet<PartyMemoryIngestionIntent> targets, string? absenceAuthority)
        => current with
        {
            Intents = [.. current.Intents.Where(item => !targets.Contains(item))],
            // Preserve provenance rather than waiting for process-local writers or guessing that
            // a crashed writer cannot resume. A late mapping remains resolvable after restart.
            CleanupReceipts = [.. (current.CleanupReceipts ?? []).Concat(current.Intents.Where(targets.Contains)
                .Select(item => item with { CleanupSettled = true, AbsenceAuthority = absenceAuthority })).Distinct()],
        };

    private Task<PartyMemoryIngestionInventory> ChangeAsync(string tenantId, string partyId, Func<PartyMemoryIngestionInventory, PartyMemoryIngestionInventory> change, CancellationToken cancellationToken)
        => ReadModelWritePolicy.UpdateAsync<PartyMemoryIngestionInventory>(store, _storeName, Key(tenantId, partyId),
            current => change(current ?? new(false, [])), maxAttempts: 5, cancellationToken: cancellationToken);

    private static string Key(string tenantId, string partyId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tenantId);
        ArgumentException.ThrowIfNullOrWhiteSpace(partyId);
        return PartyMemoryUnitMappingStore.BuildKey(tenantId, partyId).Replace("memory-mapping", "memory-ingestion", StringComparison.Ordinal);
    }
}
