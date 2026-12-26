---
type: "decision"
title: "ADR: ErasePartyRequested worker, cancellation fence, and overdue monitoring seam"
created: "2026-12-26"
---

# ADR: ErasePartyRequested worker, cancellation fence, and overdue monitoring seam

Status: Accepted

Date: 2026-12-26

## Context

`epic-8-retro-erasure-status-after-commit` tracks two halves of end-to-end GDPR Article 17 erasure in `Hexalith.Parties`:

1. **Committed-event lifecycle authority (done):** `PartyDetailSdkProjectionHandler` derives `PartyDetailSdkReadModel.ErasureLifecycle` solely from committed domain events (`ErasePartyRequested`, `PartyErasureCancelled`, `PartyEncryptionKeyDeleted`, `ErasureVerified`, `PartyErased`), and `PartySdkQueryService.GetErasureStatusAsync` serves it with zero pre-commit status writes.
2. **Initial execution worker and monitoring (this ADR):** Accepting `EraseParty` commits `ErasePartyRequested` (`ErasureStatus.ErasurePending`), and `PartyAggregate`, `PartyErasureOrchestrator`, `IPartyErasureRecordStore`, `PartySdkReadModelEraser`, `PartySdkLastKnownReadModelCache`, `PartyMemoryCleanupService`, and `PartyDomainProcessor` (`RetryErasureVerification`) already implement the downstream crypto-shredding, certification, read-model redaction, and terminal event steps — **but nothing automatically triggers those steps when `ErasePartyRequested` commits**, nothing durably fences `CancelPartyErasure` against an in-flight key shred, and nothing monitors overdue pending erasure requests.

Three verified platform constraints govern the seam in `Hexalith.EventStore` (`7.3.0` source / `7.6.0` package) and `Hexalith.Platform` (`v2.32.0`):

1. **Multi-tenant pub/sub topics are tenant-scoped (`{tenant}.party.events`):** `TopicNameValidator` derives per-tenant topics for every non-`system` tenant, while `PlatformServerBindings` enables `Dapr__DeclarativeSubscriptions=true` and `module/hexalith.module-manifest.v2.json` declares static `integration.topics`. A static Dapr pub/sub subscriber (`MapEventStoreDomainEvents`) cannot subscribe across dynamically onboarded tenants without broker wildcards or per-tenant subscription manifests. By contrast, EventStore already pushes every committed `party` event across all tenants to `parties/domain` through `POST /project/v2`.
2. **All erasure dependencies are co-located in `parties/domain`:** `IPartyKeyManagementService`, `PartyErasureOrchestrator`, `IErasureVerificationService`, `IPartyErasureRecordStore`, `PartySdkReadModelEraser`, `PartySdkLastKnownReadModelCache`, and `PartyMemoryCleanupService` already live in `src/Hexalith.Parties`. Splitting out a separate `parties/workers` container today would duplicate KMS credentials, add a new container image and `PlatformServerBindings` entry, and complicate in-process cache eviction before Rule of Three justifies a split.
3. **Outbound EventStore command submission is currently ungranted in Platform:** `parties/domain` currently declares `identityNeeds: []` in `module/hexalith.module-manifest.v2.json` and has no outbound gateway ACL in `PlatformDaprBindings` / `PlatformLocalRealm`. EventStore `7.6.0` already ships `POST /api/v1/commands/bound/workload` (`CommandsController.SubmitBoundWorkload`) and `GET /api/v1/commands/status/workload/{tenant}/{messageId}` (`CommandStatusController.GetWorkloadStatus`), both of which authorize multi-tenant calls using an unbound workload assertion plus an RSA-signed `BoundWorkloadCommandProof` backed by the same `Authentication:BoundStreamRead:PrivateKey` key material Parties already uses in `PartyChatBotSourceGateway`.

## Decision

Adopt a four-part seam in `Hexalith.Parties` and refine it into Story #9:

1. **Host and durable trigger (co-located in `parties/domain`):** Run the erasure reconciler as a hosted `BackgroundService` inside `Hexalith.Parties`, fed by a two-tier durable pending-erasure worklist persisted in `IReadModelStore` and reconciled from committed events delivered to `PartyDetailSdkProjectionHandler`.
2. **Two-phase aggregate cancellation fence:** Add a fast, pure `BeginPartyErasure` command emitting `PartyErasureStarted` and transitioning `PartyState.ErasureStatus` from `ErasurePending` to `ErasureInProgress` (`ErasureStatus.ErasureInProgress = 6`) **before** any KMS deletion runs. Only after `BeginPartyErasure` reaches terminal `Completed` may the worker invoke key destruction, persist the `ErasureCertificate`, commit `MarkPartyEncryptionKeyDeleted`, execute store cleanup/verification, persist the `ErasureVerificationReport`, and commit `MarkErasureVerified` and `CompletePartyErasure`.
3. **Outbound command submission via EventStore bound workload commands:** Submit worker lifecycle commands through a narrow internal `IPartyErasureCommandSubmitter` port backed by EventStore's `POST /api/v1/commands/bound/workload` and `GET /api/v1/commands/status/workload/{tenant}/{messageId}` routes (`BoundWorkloadCommandProof` + `IWorkloadAssertionIssuer`). Qualify the full end-to-end flow against a real EventStore gateway in Parties integration tests, and track the paired `Hexalith.Platform` outbound grant/ACL change explicitly.
4. **Configurable grace period and PII-free overdue monitoring:** Expose `Parties:Erasure:GracePeriod` (default `TimeSpan.Zero`, evaluated strictly through `TimeProvider`) and `Parties:Erasure:OverduePendingThreshold` (default `15 minutes`), reporting pending/overdue counts and oldest age through PII-free OpenTelemetry metrics on the `"Hexalith.Parties"` meter, coarse count-only warning logs, and a `/health` check (reporting `Degraded` without failing `/ready`).

## Architecture & Component Design

### 1. Durable Two-Tier Pending-Erasure Worklist (`IReadModelStore`)

`ITenantProjectionStore` supports point lookups only (`GetAsync(tenantId)`), not tenant enumeration. To discover pending erasures across all tenants without scanning active party records or creating hot-path contention on ordinary CRUD:

- **Store:** Reuse the configured `IReadModelStore` (`PartySdkReadModelOptions.GetStoreName()`) with optimistic concurrency (`ReadModelWritePolicy.UpdateAsync`).
- **Keys (PII-free operational metadata only):**
  - Global active-tenants pointer: `parties:erasure-worklist:v1:tenants` — bounded set of canonical `tenantId` values that currently hold at least one non-terminal erasure work item. Updated **only** when a tenant transitions between empty and non-empty.
  - Per-tenant worklist: `parties:erasure-worklist:v1:tenant:{tenantId}` — dictionary keyed by `partyId` holding `PendingErasureWorkItem`:
    - `TenantId` (`string`)
    - `PartyId` (`string`)
    - `Status` (`ErasureStatus`: `ErasurePending`, `ErasureInProgress`, `KeyDestroyed`, `VerificationInProgress`, or `Verified`)
    - `RequestedAt` (`DateTimeOffset` from `ErasePartyRequested.RequestedAt`)
    - `RequestedSequenceNumber` (`long`, sequence of the active `ErasePartyRequested`)
    - `LastSequenceNumber` (`long`, highest erasure lifecycle sequence incorporated — guards against stale/out-of-order updates)
    - `LastTransitionAt` (`DateTimeOffset`)
    - `LeaseOwner` (`string?`) and `LeaseExpiresAt` (`DateTimeOffset?`) — bounded lease so multiple replicas avoid duplicate concurrent execution and crashed leases expire automatically
    - `AttemptCount` (`int`) and `NextAttemptAt` (`DateTimeOffset?`) — exponential backoff state for failed external calls
- **Projection handoff (`PartyDetailSdkProjectionHandler`):**
  - Keep `PartyDetailSdkProjectionHandler`'s canonical two-slot aggregate batch (`Detail` + `Processing`) and `ProjectionReadModelSlots` contract **unchanged** so existing rebuild/backfill contracts (`DW-50`, `DW-58`) stay intact.
  - Pure folds never perform key deletion or command submission.
  - Only when a live delivery contains an erasure lifecycle event (`ErasePartyRequested`, `PartyErasureCancelled`, `PartyErasureStarted`, `PartyEncryptionKeyDeleted`, `ErasureVerified`, `PartyErased`) — including on idempotent redelivery (`AlreadyCompleted` branch, matching `PartyIndexSdkProjectionHandler`'s `NotifySearchIndexerAsync` reconciliation pattern) — reconcile the worklist via `IPendingErasureWorklistStore.ReconcileAsync(...)`:
    - Non-terminal lifecycle status (`ErasurePending`, `ErasureInProgress`, `KeyDestroyed`, `VerificationInProgress`, `Verified`) → upsert item when `sequence >= existing.LastSequenceNumber` (preserving `RequestedAt` and `RequestedSequenceNumber` across transitions for the same erasure request) and ensure `tenantId` is present in `tenants`.
    - Terminal / cancelled lifecycle status (`Active` after `PartyErasureCancelled`, or `Erased` after `PartyErased`) → remove item when `sequence >= existing.LastSequenceNumber`, and prune `tenantId` from `tenants` when the per-tenant dictionary is empty.
    - If worklist reconciliation fails transiently, return `DomainProjectionHandlerResult.Retryable("erasure-worklist-reconciliation-required")` so EventStore redelivers until the worklist converges.
  - `PrepareRebuildAsync` remains completely side-effect-free.

### 2. Two-Phase Aggregate State Machine & Cancellation Fence

```mermaid
stateDiagram-v2
    [*] --> Active
    Active --> ErasurePending : EraseParty -> ErasePartyRequested
    ErasurePending --> Active : CancelPartyErasure -> PartyErasureCancelled
    ErasurePending --> ErasureInProgress : BeginPartyErasure -> PartyErasureStarted
    ErasureInProgress --> KeyDestroyed : MarkPartyEncryptionKeyDeleted -> PartyEncryptionKeyDeleted
    ErasurePending --> KeyDestroyed : MarkPartyEncryptionKeyDeleted (legacy compat)
    KeyDestroyed --> Verified : MarkErasureVerified -> ErasureVerified
    Verified --> Erased : CompletePartyErasure -> PartyErased
    KeyDestroyed --> Erased : RetryErasureVerification -> ErasureVerified + PartyErased
    Verified --> Erased : RetryErasureVerification -> PartyErased
    Erased --> [*]
```

- **Additive enum value:** Append `ErasureInProgress = 6` at the end of `ErasureStatus` (`Active = 0`, `ErasurePending = 1`, `KeyDestroyed = 2`, `VerificationInProgress = 3`, `Verified = 4`, `Erased = 5`, `ErasureInProgress = 6`) so existing numeric snapshot encodings (`PartyStateSnapshotCodec`) remain wire-compatible.
- **Additive command & event (`Hexalith.Parties.Contracts`):**
  - `BeginPartyErasure` (`PartyId`, `TenantId`, `StartedAt`) — internal catalog command (enrolled in `PartiesCatalogDeclarations` as `internal`, `PartiesCatalogAdapters`, `PartyDomainProcessor.AllowedCommandPayloadTypes`, and FluentValidation validator).
  - `PartyErasureStarted` (`PartyId`, `TenantId`, `StartedAt`) — implements `IEventPayload`, applied by `PartyState.Apply(PartyErasureStarted)` to set `ErasureStatus = ErasureStatus.ErasureInProgress`, folded by `PartyDetailSdkProjectionHandler.ApplyLifecycle` and `PartyProcessingActivityFold` (category `"Erasure"`).
- **Exact `PartyAggregate.Handle(BeginPartyErasure, PartyState?)` semantics:**
  - `state is null` → `DomainResult.Rejection([new PartyNotFound { Message = "Party does not exist." }])`.
  - `state.ErasureStatus == ErasureStatus.Active` → `DomainResult.Rejection([new PartyErasureInProgress { PartyId = command.PartyId, TenantId = command.TenantId, Status = ErasureStatus.Active.ToString(), Message = "Party erasure is not pending." }])`. **Crucial:** returning `Rejection` (never `NoOp`) makes a race-won `CancelPartyErasure` unambiguously distinguishable in EventStore command status (`Rejected` vs `Completed`), preventing KMS deletion on a cancelled party.
  - `state.ErasureStatus == ErasureStatus.ErasurePending` → `DomainResult.Success([new PartyErasureStarted { PartyId = command.PartyId, TenantId = command.TenantId, StartedAt = command.StartedAt }])`.
  - `state.ErasureStatus is ErasureStatus.ErasureInProgress or ErasureStatus.KeyDestroyed or ErasureStatus.VerificationInProgress or ErasureStatus.Verified or ErasureStatus.Erased` → `DomainResult.NoOp()` (idempotent replay when already past pending).
- **Preserved and updated aggregate invariants:**
  - `CancelPartyErasure` already requires `state.ErasureStatus == ErasureStatus.ErasurePending` and rejects all other non-`Active` statuses with `PartyErasureInProgress("Deletion has already begun and cannot be cancelled.")`; `ErasureInProgress` is therefore fenced automatically.
  - `MarkPartyEncryptionKeyDeleted` accepts **both** `ErasureStatus.ErasureInProgress` (two-phase worker path) and `ErasureStatus.ErasurePending` (legacy direct-command compatibility).
  - `EraseParty` treats `ErasureStatus.ErasureInProgress` as idempotent `NoOp`.
  - `RejectIfErasureInProgress` and Art. 18(3) consent guards reject writes while `ErasureStatus == ErasureStatus.ErasureInProgress`.
  - UI/client surfaces (`ConsumerPrivacyErasureClient`, `ConsumerPrivacyErasureState`, `AdminPortalGdprStateCoordinator`, `ErasureStatusPanel`) recognize `"ErasureInProgress"` as non-cancellable in-progress erasure.

### 3. Hosted Reconciler Execution Flow & Recovery Matrix

`PartyErasureReconcilerHostedService` runs on a bounded `PeriodicTimer` (using `TimeProvider`), acquires a per-party worklist lease, and drives one party at a time through the committed lifecycle stages:

1. **Grace gate (`ErasurePending`):** Skip while `clock.GetUtcNow() < item.RequestedAt + options.GracePeriod`.
2. **Stage 1 — Fence (`ErasurePending` → `ErasureInProgress`):**
   - Submit `BeginPartyErasure` and await terminal command status.
   - If `Rejected` (cancelled before start) → re-read authoritative `PartyDetailSdkReadModel.ErasureLifecycle` (or wait for projection convergence), do **not** call KMS, and clear the worklist entry if confirmed `Active`/`Erased`.
   - If `TransientFailure` → release lease with exponential backoff; retry next pass.
   - Only on terminal `Completed` proceed to Stage 2.
3. **Stage 2 — Key Destruction & Durable Certificate (`ErasureInProgress` → `KeyDestroyed`):**
   - Read `IPartyErasureRecordStore.GetCertificateAsync(tenantId, partyId)`. If a valid, scoped, `Verified` certificate with non-negative/positive version list already exists (crash recovery after a prior `DeleteKeyAsync` succeeded), reuse it so original `KeyVersionsDestroyed` evidence is preserved.
   - Otherwise call `PartyErasureOrchestrator.ExecuteKeyDestructionAsync(tenantId, partyId)`, validate scope + `VerificationStatus == Verified`, and persist via `IPartyErasureRecordStore.SaveCertificateAsync(certificate)`.
   - If key destruction or certificate persistence fails → keep entry in worklist (`ErasureInProgress`), back off, and retry; never submit `MarkPartyEncryptionKeyDeleted` without a durably persisted verified certificate.
   - Submit `MarkPartyEncryptionKeyDeleted(DeletedAt = certificate.Timestamp)` and await terminal `Completed`.
4. **Stage 3 — Store Cleanup, Verification Report & Terminal Events (`KeyDestroyed` | `VerificationInProgress` | `Verified` → `Erased`):**
   - Load the persisted verified `ErasureCertificate` (fail closed and retain worklist entry if absent or invalid — never fabricate verification).
   - If `Status != Verified`, run `PartyErasureOrchestrator.ExecuteVerificationAsync(tenantId, partyId, certificate)` (which runs `PartySdkReadModelEraser`, `PartySdkLastKnownReadModelCache` eviction, and `PartyMemoryCleanupService`) and persist via `IPartyErasureRecordStore.SaveVerificationReportAsync(report)`.
   - If `report.OverallStatus != ErasureVerificationOverallStatus.Complete` → do **not** submit `MarkErasureVerified` or `CompletePartyErasure`; retain worklist entry with backoff so subsequent passes (or a manual DPO `RetryErasureVerification`) converge once the failing store recovers.
   - When `report.OverallStatus == Complete`:
     - If `Status != Verified`, submit `MarkErasureVerified(VerifiedAt = report.Timestamp, VerificationReportId = correlationId)` and await terminal `Completed`.
     - Submit `CompletePartyErasure(ErasedAt = report.Timestamp)` and await terminal `Completed`.
   - Once `CompletePartyErasure` reaches terminal `Completed`, projection of `PartyErased` removes the entry from the worklist (and the worker may release/complete the lease safely).

| Failure / Interleaving Scenario | Guaranteed Outcome |
| --- | --- |
| `CancelPartyErasure` commits before `BeginPartyErasure` | `BeginPartyErasure` returns terminal `Rejected`; worker never invokes KMS; party stays `Active` and readable. |
| `BeginPartyErasure` commits before `CancelPartyErasure` | `PartyErasureStarted` is persisted (`ErasureInProgress`); `CancelPartyErasure` rejects with `PartyErasureInProgress` ("Deletion has already begun and cannot be cancelled."). |
| Host crashes after `BeginPartyErasure` commits, before `DeleteKeyAsync` | Worklist retains entry (`ErasureInProgress` or `ErasurePending`); after lease expiry/restart, worker resumes; `BeginPartyErasure` is idempotent `NoOp` (`Completed`) and destruction proceeds. |
| Host crashes after `DeleteKeyAsync` + `SaveCertificateAsync`, before `MarkPartyEncryptionKeyDeleted` appends | Restarted worker finds persisted verified certificate, skips duplicate destruction, and commits `MarkPartyEncryptionKeyDeleted` with a fresh attempt `MessageId`. |
| EventStore append fails transiently on `MarkPartyEncryptionKeyDeleted`, `MarkErasureVerified`, or `CompletePartyErasure` | No pre-commit status is written; `GetErasureStatus` never claims `KeyDestroyed`/`Verified`/`Erased` before event commit; retry submits a fresh ULID `MessageId` until EventStore commits; aggregate idempotency prevents duplicate events. |
| `Memories` or read-model store fails transiently during verification | `ErasureVerificationReport` records `Partial`/`Failed`; `ErasureVerified` and `PartyErased` are withheld; worklist keeps entry at `KeyDestroyed` and retries with backoff until `Complete`. |
| Duplicate `/project/v2` delivery or projection replay after `PartyErased` | Sequence-guarded worklist reconciliation is a no-op; `PartyErased` tombstone prevents resurrection; `GetParty` returns redacted PII-free tombstone and `PartyIndex`/`PartySearch` exclude the erased party. |

### 4. Outbound Command Submission Seam & Platform Handoff

- **Internal port:** `IPartyErasureCommandSubmitter` in `src/Hexalith.Parties/`:
  - `SubmitAndAwaitAsync(string tenantId, string partyId, string commandType, object payload, string principalId, CancellationToken ct)` returning a typed result (`Completed`, `Rejected`, `TransientFailure`).
  - Uses a fresh ULID `MessageId` per submission attempt so a transient EventStore failure never pins a retry to a cached failed `CommandStatusRecord` (aggregate handlers provide idempotency).
  - Uses a bounded principal identifier (`"parties-erasure-worker"`, opaque non-PII workload principal).
- **Production adapter (`BoundWorkloadPartyErasureCommandSubmitter`):**
  - Reuses EventStore's `EventStoreGatewayClient.SubmitBoundWorkloadCommandAsync` (`POST api/v1/commands/bound/workload`) and `GetBoundWorkloadCommandStatusAsync` (`GET api/v1/commands/status/workload/{tenant}/{messageId}`).
  - Signs requests with `BoundWorkloadCommandProof.Issue` and `BoundWorkloadCommandProof.IssueStatusLookup` using `Authentication:BoundStreamRead:PrivateKey` (the same RSA PKCS#8 key seam already used by `PartyChatBotSourceGateway`) and attaches an unbound workload assertion from `IWorkloadAssertionIssuer` (`audience: "eventstore"`, operations `eventstore:command-submit` / `eventstore:command-status`).
  - **Why unbound workload assertion + signed proof:** `CommandsController.SubmitBoundWorkload` (`boundPrincipalId != null`) and `CommandStatusController.GetWorkloadStatus` (`hasAnyJwtBinding == false && hasProof == true`) authorize across **all dynamically onboarded tenants** via `BoundWorkloadCommandProof` + `Authentication:BoundCommand:AllowedDomains:parties=party` without requiring per-tenant static JWT binding grants.
  - **Fail-closed startup/runtime posture:** When `Authentication:BoundStreamRead:PrivateKey` or `IWorkloadAssertionIssuer` is absent (for example, legacy local hosts without outbound worker credentials), the adapter reports unavailable without crashing startup, retains pending worklist entries without dropping them, and marks the erasure worker health check `Degraded`.
- **Paired `Hexalith.Platform` / external-deployment handoff (tracked explicitly outside Story #9):**
  1. Add `parties` outbound `identityNeeds` (`audience: "eventstore"`, operations `["eventstore:command-submit", "eventstore:command-status"]`, `applicationPrincipal: true`) and unbound workload grant in `PlatformLocalRealm`.
  2. Add `parties` → `eventstore` Dapr service-invocation rules in `PlatformDaprBindings` for `POST /api/v1/commands/bound/workload` and `GET /api/v1/commands/status/workload/*`.
  3. Provision `parties` RSA keypair (`Authentication:BoundStreamRead:PrivateKey` on `parties/domain`, `Authentication:BoundStreamRead:PublicKeys:parties` and `Authentication:BoundCommand:AllowedDomains:parties=party` on `eventstore/gateway`).

### 5. Grace Period & PII-Free Overdue-Pending Monitoring

- **Options (`PartiesErasureWorkerOptions`, section `Parties:Erasure`, validated on start):**
  - `Enabled` (`bool`, default `true`)
  - `GracePeriod` (`TimeSpan`, default `TimeSpan.Zero`, must be `>= TimeSpan.Zero`)
  - `OverduePendingThreshold` (`TimeSpan`, default `TimeSpan.FromMinutes(15)`, must be `> TimeSpan.Zero`)
  - `PollInterval` (`TimeSpan`, default `TimeSpan.FromSeconds(5)`, must be `> TimeSpan.Zero`)
  - `LeaseDuration` (`TimeSpan`, default `TimeSpan.FromMinutes(2)`, must be `> TimeSpan.Zero`)
  - `MaxBackoff` (`TimeSpan`, default `TimeSpan.FromMinutes(5)`, must be `>= PollInterval`)
  - `CommandStatusPollInterval` (`TimeSpan`, default `TimeSpan.FromMilliseconds(100)`) and `CommandStatusTimeout` (`TimeSpan`, default `TimeSpan.FromSeconds(30)`)
- **Overdue definition:** A worklist entry is overdue when `now - (entry.RequestedAt + options.GracePeriod) >= options.OverduePendingThreshold` (measuring overdue lag *after* any operator-configured grace window expires, so an intentional grace window never triggers false alerts).
- **Observability (zero PII — never log party IDs, tenant IDs, actor IDs, payloads, or raw exception messages):**
  - OpenTelemetry metrics on the existing `"Hexalith.Parties"` meter:
    - `parties.erasure.pending.count` (observable gauge, current worklist size)
    - `parties.erasure.pending.overdue_count` (observable gauge, entries exceeding `OverduePendingThreshold`)
    - `parties.erasure.pending.oldest_age_seconds` (observable gauge, age in seconds past grace of oldest non-terminal item, `0` when empty)
    - `parties.erasure.worker.attempts` / `parties.erasure.worker.completed` / `parties.erasure.worker.failed` (counters tagged only by coarse stage/outcome, e.g. `begin`, `key_destruction`, `verification`, `complete`)
  - Coarse structured warning log when `overdue_count > 0` (logs count, oldest overdue seconds, and configured threshold only).
  - ASP.NET Core health check (`"parties-erasure-worker"`, included on `/health`, **not** tagged `"ready"` so external KMS/gateway outages do not crash-loop healthy party `/ready` probes): returns `Healthy` normally, `Degraded` when `overdue_count > 0` or outbound submission credentials are unavailable.

## Alternatives Considered

- **EventStore `AddEventStoreReminders<IReminderIntentSource>` + `POST /api/v1/trusted-effects`:** Platform-native reminder scheduling with `wrk-` receipts and `TrustedEffectOriginScope`, but requires a dedicated Trusted-Effect delegation authority/verifier in `EventStoreHost` (`WorksDelegationService`-style infrastructure) and `eventstore:trusted-effect` Platform grants before Parties can run end-to-end. Keeping `IPartyErasureCommandSubmitter` narrow preserves an easy migration path if EventStore later standardizes a general module delegation issuer.
- **Dedicated `parties/workers` container host:** Better fault/scaling isolation, but duplicates KMS secrets and requires a new container image and `PlatformServerBindings` enrollment before workload volume justifies a second deployable host (Rule of Three).
- **Dapr pub/sub subscriber on `{tenant}.party.events`:** Blocked by per-tenant dynamic topic naming under Platform's declarative subscription model (`Dapr__DeclarativeSubscriptions=true`), and still requires durable reconciliation for missed deliveries and overdue monitoring.
- **Single-step `ExecutePartyErasure` inside `PartyDomainProcessor` (`/process`):** Avoids adding `PartyErasureStarted` and `ErasureStatus.ErasureInProgress`, but executes KMS/Memories HTTP I/O inside `AggregateActor`'s `/process` turn and leaves a crash window between KMS deletion and `PartyEncryptionKeyDeleted` event append during which `CancelPartyErasure` could still commit.
- **`POST /api/v1/commands/workload`:** Enforces a single static `eventstore:tenant` JWT claim binding, which fits single-tenant workloads poorly for multi-tenant Parties.

## Boundaries & Non-Goals

- Does **not** add public HTTP/REST/MCP endpoints to `src/Hexalith.Parties/` or modify the 13 inbound `eventstore`-only DAPR ACL routes in `accesscontrol.parties.yaml` / `module/hexalith.module-manifest.v2.json`.
- Does **not** alter `PartyDetailSdkProjectionHandler`'s two canonical aggregate-owned slots (`Detail`, `Processing`) or weaken `DW-50`/`DW-58` backfill guarantees.
- Does **not** implement a production KMS vendor adapter or close `GATE-KMS` (`audit-key-custody`), cross-replica raw-key cache revocation (`audit-replica-key-revocation`), or external runtime deployment handoff (`DW-11`).
- Does **not** modify `references/Hexalith.Platform` or `references/Hexalith.EventStore` inside Story #9; Platform outbound grant/ACL enrollment is tracked as an explicit paired follow-up.

## Verification Strategy

Story #9 must prove:

1. **Aggregate & contract invariants:** Unit tests for `BeginPartyErasure` / `PartyErasureStarted` (`ErasurePending` → `ErasureInProgress`, `Active` → `Rejected`, `ErasureInProgress`+ → idempotent `NoOp`, `CancelPartyErasure` rejected with `"Deletion has already begun and cannot be cancelled."`, `MarkPartyEncryptionKeyDeleted` accepts both `ErasureInProgress` and `ErasurePending`, `PartyStateSnapshotCodec` round-trip, `ContractsPublicApiSnapshot`).
2. **Projection & worklist reconciliation:** Tests proving pure fold, sequence-guarded upsert/removal on `ErasePartyRequested`/`PartyErasureCancelled`/`PartyErasureStarted`/`PartyEncryptionKeyDeleted`/`ErasureVerified`/`PartyErased`, retryable failure on worklist write fault, idempotent redelivery convergence, and zero side effects during `PrepareRebuildAsync`.
3. **Worker state machine & fault injection:** Deterministic `TimeProvider` tests covering:
   - grace-period deferral and `CancelPartyErasure` winning before start (zero KMS calls, party stays `Active`),
   - race where `CancelPartyErasure` commits concurrently before `BeginPartyErasure` (`Rejected` → zero KMS calls),
   - `CancelPartyErasure` attempted after `BeginPartyErasure` commits (`PartyErasureInProgress` rejection),
   - crash/restart after `BeginPartyErasure`, after `SaveCertificateAsync`, after failed `MarkPartyEncryptionKeyDeleted` append, after partial Memories cleanup, and after `MarkErasureVerified`,
   - failed EventStore append never reporting `KeyDestroyed`/`Verified`/`Erased` before commit,
   - overdue-pending detection past `GracePeriod + OverduePendingThreshold`, OTel gauges/counters, `/health` `Degraded` (while `/ready` stays `Healthy`), and strict PII-free logging/diagnostics.
4. **Live gateway integration proof:** An integration test against a real EventStore gateway configured with `BoundWorkloadCommandProof` (`Authentication:BoundCommand:AllowedDomains:parties=party` + `Authentication:BoundStreamRead:PublicKeys:parties`) proving that **one accepted `EraseParty` gateway command** progresses automatically through `BeginPartyErasure` → KMS key destruction → persisted `ErasureCertificate` → `MarkPartyEncryptionKeyDeleted` → store cleanup + persisted `ErasureVerificationReport` → `MarkErasureVerified` → `CompletePartyErasure` (`PartyErased`) → redacted `PartyDetail` tombstone and removed `PartyIndex` / `PartySearch`, surviving host restart and redelivery.

## Consequences

- Closes the architectural ambiguity in `epic-8-retro-erasure-status-after-commit` and unblocks Story #9 implementation with boring, co-located technology that respects every Hexalith EventStore and Parties invariant.
- Leaves a clean upgrade seam (`IPartyErasureCommandSubmitter`) if EventStore later introduces a turnkey multi-tenant Trusted-Effect delegation authority or if operational load ever warrants splitting out a dedicated `parties/workers` process.
- Explicitly isolates the `Hexalith.Platform` outbound grant/ACL change so Parties Story #9 can ship and pass Release CI immediately while deployment owners adopt the outbound bound-command grant in `Hexalith.Platform`.
