---
title: 'Implement ErasePartyRequested worker seam and overdue monitoring'
type: feature
ticket: '9'
created: '2026-12-26'
status: blocked
baseline_revision: 'a7ee395276e7c6235f4d1095de4b0ad5d5ce0d37'
route: full
route_source: auto
risk: high
interactive: true
review: high
review_source: pinned
lenses_ran: [quick, quick, high, high]
review_loop_iteration: 1
context:
  - '_bmad-output/initiative-parties/adr-erasure-worker-seam-2026-12-26/adr-erasure-worker-seam-2026-12-26.md'
  - '_bmad-output/initiative-parties/parties-ui-prd/parties-ui-prd.md'
  - '_bmad-output/initiative-parties/sprint-change-proposal-2026-11-20/sprint-change-proposal-2026-11-20.md'
  - '_bmad-output/initiative-parties/architecture/epic-8-domain-focus-2026-07-06/epic-8-domain-focus-2026-07-06.md'
  - '_bmad-output/initiative-parties/initiative-parties.md'
blocked_at: "2026-12-27"
blocked_reason: "EventStore 7.6.0 blocks post-shred actor replay and projection delivery. REQ-12 and independent high-depth re-review remain open."
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Traces:** REQ-01, REQ-02, REQ-03, REQ-04, REQ-05, REQ-06, REQ-07, REQ-08, REQ-09, REQ-10, REQ-11, REQ-12, FR-Admin-4, FR-Consumer-4, NFR3, NFR4, I5, I7, I8

**Problem:** Accepting `EraseParty` commits `ErasePartyRequested` (`ErasurePending`), but nothing automatically executes key destruction, certification, store cleanup, or terminal events, nothing durably fences `CancelPartyErasure` before KMS shredding begins, and nothing monitors overdue pending erasures.

**Approach:** Add a two-phase aggregate fence (`BeginPartyErasure` -> `PartyErasureStarted`, `ErasureStatus.ErasureInProgress = 6`), a sequence-guarded two-tier `IReadModelStore` pending-erasure worklist reconciled from `PartyDetailSdkProjectionHandler`, a co-located `parties/domain` hosted reconciler submitting commands via EventStore bound-workload endpoints, UI status parity, and PII-free overdue monitoring proven against a real EventStore gateway.

## Boundaries & Constraints

**Always:**
- Preserve I5 (additive-only public contracts; append `ErasureInProgress = 6`, keep numeric values `0..5` intact), I7 (two-front-door GDPR erasure semantics, Art. 18(3) consent rules, exact cancellation rejection copy), I8 & NFR3 (zero PII, event payloads, raw exception messages, or party/tenant/actor IDs in worker/overdue logs, metrics tags, health descriptions, or tombstones), NFR4 (UX-DR13/15/16 honest copy), FR-Admin-4, FR-Consumer-4.
- Never invoke `DeleteKeyAsync` before `BeginPartyErasure` commits (`Completed`) and `RequestedAt + GracePeriod` has elapsed via `TimeProvider`.
- Keep `GetErasureStatusAsync` strictly derived from committed-event `PartyDetailSdkReadModel.ErasureLifecycle` (never write pre-commit status records).
- Reuse an already-persisted valid `Verified` `ErasureCertificate` on crash/restart recovery; withhold `MarkErasureVerified` and `CompletePartyErasure` unless `OverallStatus == Complete`.
- Keep `PartyDetailSdkProjectionHandler.PrepareRebuildAsync` side-effect-free and its two canonical `ProjectionReadModelSlots` (`Detail`, `Processing`) unchanged.
- Keep one C# type per `.cs` file, Allman braces, file-scoped namespaces, CRLF, and `PartyState.Apply` `IRejectionEvent` overloads before `Apply(PartyCreated)`.

**Never:**
- Add public HTTP/REST/MCP endpoints to `src/Hexalith.Parties/`.
- Modify the 13 inbound DAPR ACL routes in `src/Hexalith.Parties.AppHost/DaprComponents/accesscontrol.parties.yaml` or `module/hexalith.module-manifest.v2.json`.
- Modify `src/Hexalith.Parties.Mcp/`, `references/*` submodules, or `Hexalith.CiCd`-owned files.
- Implement a production KMS vendor adapter (`GATE-KMS`), cross-replica key-cache revocation (`audit-replica-key-revocation`), or `Hexalith.Platform` outbound bound-command grants/ACLs (tracked externally).
- Tag the erasure worker health check with `"ready"` or return `HealthStatus.Unhealthy`.

## I/O & Edge-Case Matrix

| ID | Scenario | Input / State | Expected Output / Behavior | Error Handling |
| --- | --- | --- | --- | --- |
| REQ-01 | Start fence from pending | `BeginPartyErasure` on `ErasurePending` | Emits `PartyErasureStarted`, state becomes `ErasureInProgress` (`6`) | None |
| REQ-01 | Start fence after cancel | `BeginPartyErasure` on `Active` | Rejects with `PartyErasureInProgress` (`Status="Active"`, `"Party erasure is not pending."`), 0 events | Domain rejection (never `NoOp`) |
| REQ-01 | Start fence idempotency | `BeginPartyErasure` on `ErasureInProgress..Erased` | Returns `DomainResult.NoOp()` | None |
| REQ-02 | Cancel after fence | `CancelPartyErasure` on `ErasureInProgress` | Rejects with `PartyErasureInProgress("Deletion has already begun and cannot be cancelled.")` | Domain rejection |
| REQ-02 | Guard & legacy compat | `EraseParty`, writes/consent, `MarkPartyEncryptionKeyDeleted` on `ErasureInProgress` & `ErasurePending` | `EraseParty` `NoOp`; writes/consent rejected; `MarkPartyEncryptionKeyDeleted` succeeds on both | Domain rejection on writes/consent |
| REQ-03 | Worklist lifecycle & rebuild | Live `/project/v2` (inline, bucketed, redelivery) + `PrepareRebuildAsync` | Monotonic sequence upsert/prune across 2-tier keys; `PrepareRebuildAsync` does 0 worklist writes; 2-slot batch intact | Worklist write error -> `Retryable("erasure-worklist-reconciliation-required")` |
| REQ-04 | Cancel wins before shred | Cancel within `GracePeriod` OR concurrent cancel commits before `BeginPartyErasure` | 0 `DeleteKeyAsync` calls; party remains `Active` & readable; worklist clears on convergence | `BeginPartyErasure` `Rejected` stops shred |
| REQ-05 | Automated full erasure | One `EraseParty` command after `GracePeriod` | `BeginPartyErasure` -> `DeleteKeyAsync` -> `SaveCertificateAsync` -> `MarkPartyEncryptionKeyDeleted` -> cleanup + `SaveVerificationReportAsync` -> `MarkErasureVerified` -> `CompletePartyErasure` | Each stage awaits terminal `Completed` |
| REQ-06 | Failed event append | EventStore fails appending any lifecycle event | `GetErasureStatus` stays at last committed event; worklist retained; retry submits fresh ULID `MessageId` | Exponential backoff, never advance pre-commit |
| REQ-07 | Crash, restart & partial cleanup | Crash after `Begin`, after `SaveCertificateAsync`, after `Partial`/`Failed` cleanup, or after `Verified` | Lease expires; valid `Verified` cert reused; terminal events withheld until `Complete`; converges with 0 duplicates & no resurrection | Backoff + retry until `Complete` |
| REQ-08 | Bound workload submitter | Valid RSA PKCS#8 + unbound assertion vs missing key / 403 / 503 | Signs `POST /api/v1/commands/bound/workload` & `GET /api/v1/commands/status/workload/{tenant}/{messageId}` across tenants | Missing creds fail closed; worklist retained; `/health` `Degraded` |
| REQ-09 | Additive contracts & UI | `"ErasureInProgress"` in snapshot codec, catalog, AdminPortal & ConsumerPortal | Snapshot `0..6` round-trip; UI shows non-cancellable in-progress erasure & disables mutations without error/fallback | Never misclassify as `Unknown`/`Active` |
| REQ-10, REQ-11 | Overdue monitoring & no-leak | Advance `TimeProvider` past `GracePeriod + OverduePendingThreshold` | `overdue_count==1`, `oldest_age_seconds>=threshold`, `/health` `Degraded`, `/ready` `Healthy`, coarse warning log | 0 PII, payloads, raw exceptions, or party/tenant/actor IDs |
| REQ-04 | Stale worklist after cancel + re-request | Worklist still holds request #1 `RequestedAt` while aggregate is `ErasurePending` for request #2 | `BeginPartyErasure` carrying #1's expected request time is rejected; 0 `DeleteKeyAsync`; worker retries once worklist reflects #2 and only after #2's grace ends | Domain rejection on request-time mismatch or `StartedAt` before grace end |
| REQ-07 | Lease expiry during a long run | Stage work outlives `LeaseDuration` and another replica could take over | Lease is renewed between stages; a worker that lost its lease stops before the next side effect; an already-persisted valid certificate is never overwritten | Abort pass without side effects when renewal fails |
| REQ-10 | Worker disabled | `Parties:Erasure:Enabled=false` with pending items past threshold | No commands or KMS calls run; gauges, overdue warning log and `/health` `Degraded` still reported | Monitoring continues while processing is off |
| REQ-12 | Live real-EventStore proof | Real EventStore gateway (`BoundWorkloadCommandProof`) + Parties host, 2 parties | Party A cancelled stays `Active` & readable; Party B erased through restart + redelivery -> destroyed key, cert+report, `PartyErased`, redacted `PartyDetail`, removed `PartyIndex`/`PartySearch` | Assert persisted state & redelivery idempotency |

**Decisions (2026-12-27, review pass 1):**
- Grace fence is enforced in the aggregate: `PartyState` records the active request's `RequestedAt` (from `ErasePartyRequested`, cleared on cancel); `BeginPartyErasure` carries the worker's expected request time and grace end; the aggregate rejects when the expected request time does not match the active request or `StartedAt` is before the grace end. This adds one `PartyState` property to the snapshot format, which must stay backward compatible with existing 21-property snapshots.
- `Parties:Erasure:Enabled=false` disables processing only; overdue monitoring (gauges, warning log, `/health` `Degraded`) keeps running.
- Review gaps are fixed on top of the existing implementation (no revert), per user direction.

</frozen-after-approval>

## Code Map

- `src/Hexalith.Parties.Contracts/Security/ErasureStatus.cs:3-11` -- append `ErasureInProgress = 6`; keep `0..5` unchanged.
- `src/Hexalith.Parties.Contracts/Commands/`, `Events/` -- add `BeginPartyErasure` (`PartyId`, `TenantId`, `StartedAt`) and `PartyErasureStarted : IEventPayload` (`PartyId`, `TenantId`, `StartedAt`), no `[HexalithCommand]`.
- `src/Hexalith.Parties.Contracts/State/PartyState.cs:353-393` -- add `Apply(PartyErasureStarted)` after `Apply(PartyCreated)` (never above `IRejectionEvent` overloads L75-122).
- `src/Hexalith.Parties.Contracts/Routing/PartiesCatalogDeclarations.cs:42-46,96-124` & `src/Hexalith.Parties.EventStoreExtensions/PartiesCatalogAdapters.cs:17-45` -- enroll `BeginPartyErasure` as `internal` (`subject: false`).
- `src/Hexalith.Parties/Domain/PartyAggregate.cs:940-1033,1594-1615` -- add `Handle(BeginPartyErasure, PartyState?)`; update `Handle(EraseParty)`, `Handle(MarkPartyEncryptionKeyDeleted)`, and `RejectIfErasureInProgress` for `ErasureInProgress`.
- `src/Hexalith.Parties/Domain/PartyDomainProcessor.cs:61-89` -- add `typeof(BeginPartyErasure)` to `AllowedCommandPayloadTypes`; add `BeginPartyErasureValidator` in `src/Hexalith.Parties/Validation/` (auto-registered at `PartiesServiceCollectionExtensions.cs:433`).
- `src/Hexalith.Parties.Security/PartyStateSnapshotCodec.cs:21-74` -- reuse unchanged (validates `Enum.IsDefined` + numeric/string JSON); verify round-trip in `IdentityHistoryProtectionTests.cs`.
- `src/Hexalith.Parties.Projections/Handlers/PartyDetailSdkProjectionHandler.cs:21-388` & `.ProcessingBuckets.cs:15-175` -- add `PartyErasureStarted` in `ApplyLifecycle`; inject optional `IPendingErasureWorklistStore?`; reconcile worklist on erasure lifecycle events in inline, bucketed, and `AlreadyCompleted` paths (mirror `PartyIndexSdkProjectionHandler.cs:99-169`); keep `PrepareRebuildAsync` and 2-slot batch untouched.
- `src/Hexalith.Parties.Projections/Handlers/PartyProcessingActivityFold.cs:129-168` -- fold `PartyErasureStarted` under category `"Erasure"`.
- `src/Hexalith.Parties/Authorization/PartyChatBotSourceGateway.cs:1-77` & `Program.cs:29-55` -- reuse `Authentication:BoundStreamRead:PrivateKey`, unbound `IWorkloadAssertionIssuer`, Dapr sidecar endpoint pattern, and `"Hexalith.Parties"` OTel meter (`Program.cs:30`).
- `src/Hexalith.Parties/Extensions/PartiesServiceCollectionExtensions.cs:54,165-215,340-376` & `HealthChecks/PartiesHealthCheckExtensions.cs:21-70` -- register worklist store, `PartiesErasureWorkerOptions`, `IPartyErasureCommandSubmitter`, reconciler hosted service, metrics/monitor, and `/health`-only `"parties-erasure-worker"` check (`tags: []`, `Degraded`).
- `src/Hexalith.Parties.Security/PartyErasureOrchestrator.cs:7-82`, `PartyErasureRecordStore.cs:9-56`, `ErasureVerificationService.cs:58-63` -- reuse existing destruction/verification/record-store services; validate persisted `Verified` certificates.
- `src/Hexalith.Parties.ConsumerPortal/Services/ConsumerPrivacyErasureState.cs:3-12`, `Components/MyPrivacyPage.razor:243-286`, `src/Hexalith.Parties.UI/Services/ConsumerPrivacyErasureClient.cs:46-53,101-133` -- add `ErasureInProgress` mapped to non-cancellable `Pending` with `PrivacyErasureStarted`.
- `src/Hexalith.Parties.AdminPortal/Services/AdminPortalGdprOperationState.cs:3-21`, `AdminPortalGdprStateCoordinator.cs:58-67`, `Components/PartyGdprOperationsPanel.razor:297-299`, `ErasureStatusPanel.razor`, `ErasureVerificationReportPanel.razor` -- recognize `"ErasureInProgress"` as pending/non-mutable and unverified.
- Existing guardrail tests requiring enrollment: `tests/Hexalith.Parties.Contracts.Tests/Package/ContractsPublicApiSnapshot.txt`, `PartiesCatalogTests.cs`, `PartiesCatalogAdapterTests.cs`, `tests/Hexalith.Parties.Server.Tests/Aggregates/PartyAggregateRestrictionTests.cs:243-261`, `tests/Hexalith.Parties.Security.Tests/PartyPayloadProtectionServiceTests.cs:702-708,811-824`.
- Integration harness: `tests/Hexalith.Parties.IntegrationTests/` already references `gateway::Hexalith.Parties.EventStoreGateway.TestHost` and `Hexalith.Parties` (`WebApplicationFactory<Program>`).

## Tasks & Acceptance

**Execution:**
- [x] `src/Hexalith.Parties.Contracts/`, `src/Hexalith.Parties.EventStoreExtensions/`, `src/Hexalith.Parties/` -- add `ErasureStatus.ErasureInProgress = 6`, `BeginPartyErasure`, `PartyErasureStarted`, `PartyState.Apply`, catalog/adapter enrollment, `PartyAggregate` fence/guards, `BeginPartyErasureValidator`, `PartyDomainProcessor` allowlist, and update `ContractsPublicApiSnapshot.txt` -- satisfies REQ-01, REQ-02, REQ-09.
- [x] `src/Hexalith.Parties.Projections/` -- add two-tier `IPendingErasureWorklistStore` + `PendingErasureWorklistStore` (`IReadModelStore` + `ReadModelWritePolicy`), `PartyErasureStarted` handling in `PartyDetailSdkProjectionHandler` & `PartyProcessingActivityFold`, and live/redelivery worklist reconciliation (inline + bucketed) without touching `PrepareRebuildAsync` or 2-slot batch -- satisfies REQ-03, REQ-09.
- [x] `src/Hexalith.Parties/Erasure/` -- add `PartiesErasureWorkerOptions` (validated on start), `IPartyErasureCommandSubmitter`, `BoundWorkloadPartyErasureCommandSubmitter` (reusing `EventStoreGatewayClient` + unbound `IWorkloadAssertionIssuer` + `BoundWorkloadCommandProof`), `PartyErasureReconciler` + `PartyErasureReconcilerHostedService` (grace gate, fence, cert reuse, verification, terminal events, leases, backoff), PII-free `"Hexalith.Parties"` metrics/monitor, and `"parties-erasure-worker"` `/health`-only check; wire in `PartiesServiceCollectionExtensions.cs`, `PartiesHealthCheckExtensions.cs`, and `Program.cs` -- satisfies REQ-04, REQ-05, REQ-06, REQ-07, REQ-08, REQ-10, REQ-11.
- [x] `src/Hexalith.Parties.ConsumerPortal/`, `src/Hexalith.Parties.UI/`, `src/Hexalith.Parties.AdminPortal/` -- add `"ErasureInProgress"` parity to `ConsumerPrivacyErasureState`, `ConsumerPrivacyErasureClient`, `MyPrivacyPage.razor`, `AdminPortalGdprOperationState`, `AdminPortalGdprStateCoordinator`, and `PartyGdprOperationsPanel.razor` -- satisfies REQ-09.
- [x] `tests/Hexalith.Parties.Contracts.Tests/`, `Server.Tests/`, `Security.Tests/`, `Projections.Tests/`, `AdminPortal.Tests/`, `ConsumerPortal.Tests/`, `UI.Tests/`, `Tests/` -- update pinned catalog/restriction/protection tests and add unit, projection, UI, concurrent cancel/start race, fault-injection, gateway transport, OTel meter, `/health`-vs-`/ready`, and no-PII-leak tests covering every I/O matrix row -- verifies REQ-01 through REQ-11.
- [ ] `tests/Hexalith.Parties.IntegrationTests/` — The gateway component checks passed. REQ-12 still needs the actual server actor and production projection path after key deletion.
- [x] Run Release build (`Hexalith.Parties.Standalone.slnx`), focused test suites, `render-platform-declaration.py --check`, `check-no-warning-override.sh`, and `references/Hexalith.Builds/check.py` — the guard passed on committed remediation `945fa47b`.

**Acceptance Criteria:**
- REQ-01..REQ-02: WHEN `BeginPartyErasure`, `CancelPartyErasure`, `EraseParty`, writes/consent, or `MarkPartyEncryptionKeyDeleted` execute against every `ErasureStatus`, the aggregate shall enforce the exact transitions, rejections, and idempotent no-ops in the I/O matrix.
- REQ-03: WHEN `PartyDetailSdkProjectionHandler` processes live or redelivered erasure lifecycle events, it shall monotonically reconcile `parties:erasure-worklist:v1:tenants` and `parties:erasure-worklist:v1:tenant:{tenantId}` without changing `PrepareRebuildAsync` or canonical 2-slot batch writes.
- REQ-04..REQ-07: WHEN an erasure is cancelled within `GracePeriod` or before `BeginPartyErasure` commits, zero KMS deletions shall run; WHEN `BeginPartyErasure` commits, the reconciler shall survive crashes, failed appends, partial cleanup, restarts, and redeliveries to converge on `Erased` with verified certificate reuse and committed-event status authority.
- REQ-08: WHEN worker commands submit through `BoundWorkloadPartyErasureCommandSubmitter`, it shall use fresh ULID `MessageId`s with `BoundWorkloadCommandProof` and unbound workload assertions across tenants, failing closed (`Degraded`, retaining worklist) when credentials are absent.
- REQ-09: WHEN `"ErasureInProgress"` flows through snapshots, catalog, AdminPortal, and ConsumerPortal, all codecs, guards, and UI panels shall treat it as non-cancellable in-progress erasure without breaking `0..5` compatibility.
- REQ-10..REQ-11: WHEN pending erasures exceed `GracePeriod + OverduePendingThreshold`, `"Hexalith.Parties"` gauges/counters, coarse warning logs, and `/health` (`Degraded`, not `/ready`) shall report them with zero PII, payloads, raw exceptions, or party/tenant/actor IDs.
- REQ-12: WHEN one `EraseParty` command is submitted to a real EventStore gateway configured with `BoundWorkloadCommandProof`, the Parties host shall progress through key destruction, durable certificate and verification report, `PartyErased`, and redacted `PartyDetail`/`PartyIndex` reads across restart and redelivery while a cancelled party stays `Active` and readable.

## Implementation Notes

- Historical component fixture (2026-12-26). The bridge projected only the newly committed tail on `/project/v2`, but EventStore immediate delivery is a full stream replay (`ProjectionUpdateOrchestrator` reads `GetEventsAsync(0)`); `PartyIndexSdkProjectionHandler` correctly returned `Retryable("search-reconciliation-required")` for tail-only deliveries. The harness now delivers full history, redacts destroyed-key profile payloads like `PartyDomainProcessor` replay, and treats `Retryable` as pending EventStore redelivery that must drain before convergence (handler failures still fail hard).
- Product fix: `PartyIndexProjectionHandler.DeriveSortName` threw `NullReferenceException` on crypto-shredded (redacted, JSON-null) `PartyCreated` person names during post-shred full replay; it now treats null names as empty (unit test added).
- `GetParty` fails closed for erased parties (baseline behaviour); the bridge checks the redacted tombstone from the persisted `PartyDetailSdkReadModel` and asserts `GetParty` is not successful.
- The Builds guard requires committed inputs. The first clean-tree run passed on `945fa47b`. See verification below.
- Loop 1 (2026-12-27): `PartyState.ErasureRequestedAt` + `BeginPartyErasure.ExpectedRequestedAt`/`GracePeriodEndsAt` aggregate grace fence; `IPendingErasureWorklistStore.TryRenewLeaseAsync` with renewal before every side-effecting stage and a certificate re-read before `SaveCertificateAsync`; disabled-worker monitoring; credentials flag carried only while items past their grace window remain. Legacy 21-property snapshots restore a null request time. The aggregate skips only the null identity comparison and still enforces the supplied grace deadline. Folded snapshots remain disabled. The processor now requires a full history for Begin because a tail cannot prove protection of the omitted prefix.

## Plan Change Log

### Loop 1 (2026-12-27) — triggered by review pass 1 findings #1, #2, #5 (and patch #4)

- **Triggering findings:** #1 stale worklist can bypass grace (bad_plan); #2 lease not renewed/fenced across stages, allowing concurrent shred and certificate overwrite (bad_plan); #5 `Enabled=false` silences monitoring (intent_gap, resolved by user); #4 sticky credentials flag (patch).
- **Amended:** Design Notes "Grace fence", "Lease renewal and certificate write fence", "Disabled worker monitoring" added below; frozen Decisions + three I/O rows added by user resolution.
- **Known-bad state avoided:** shredding a re-requested erasure before its own grace window; two replicas destroying keys and overwriting verified certificate evidence; silent overdue backlog when the worker is switched off; permanent Degraded health after credentials are restored.
- **KEEP (do not re-derive, user directed no revert):** all existing contracts, catalog/adapter/validator enrollment, aggregate fence and guards, two-tier worklist store and projection reconciliation (inline/bucketed/redelivery), bound-workload submitter, observability/health wiring, UI parity, the `PartyIndexProjectionHandler.DeriveSortName` null-name fix, and all existing tests including the REQ-12 harness (full-history `/project/v2`, post-shred redaction, `Retryable` pending-redelivery tracking).

## Review Triage Log

### Pass 1 (quick lens) — high 0 / medium 4 / low 3 / false 1 / maybe-false 1 (post-shred delivery, raised by implementer)

| # | Finding | Verdict | Route | Evidence |
| --- | --- | --- | --- | --- |
| 1 | Grace gate uses projection-fed `item.RequestedAt`; `BeginPartyErasure` carries no request identity and the aggregate accepts any `ErasurePending`, so a cancel + re-request not yet projected lets request #2 shred before its own grace elapses | medium | bad_plan | Verified `PartyErasureReconciler.cs:85,194` gate on worklist `RequestedAt`; `PartyState` holds no requested-at/sequence (`PartyState.cs:353-357`), so the aggregate cannot enforce grace. Only bites when `GracePeriod > 0` and both events lag projection. Plan never designed an authoritative grace fence. |
| 2 | Lease never renewed or fenced across multi-stage run; takeover after `LeaseDuration` (2m) lets two replicas shred/verify concurrently, and the slower one can overwrite the real certificate with an empty-version one | medium | bad_plan | Verified `ProcessLeasedItemAsync` (`PartyErasureReconciler.cs:178-440`) runs up to 4 × 30s status waits + KMS + Memories cleanup with no renewal or ownership re-check; `SaveCertificateAsync` is unconditional. Plan specified leases but not renewal/fencing. |
| 3 | Empty `KeyVersionsDestroyed` accepted as valid certificate | false | reject | `docs/gdpr-key-rotation-and-shredding.md` explicitly allows a verified certificate with no destroyed versions on retry after keys are absent; `ErasureVerificationService.cs:58-63` uses the same rule. The overwrite harm only arises via the race in #2 and is carried there. |
| 4 | `CredentialsUnavailable` flag is sticky: carried into each snapshot until a command succeeds, so `/health` stays Degraded after credentials are fixed when nothing is processable | low | patch | Verified `PartyErasureReconciler.cs:161-162` ORs the prior snapshot flag; health check requires `!snapshot.CredentialsUnavailable`. Direct correction. |
| 5 | `Parties:Erasure:Enabled=false` also zeroes overdue gauges and forces `/health` Healthy | medium | intent_gap | Verified `PartyErasureReconciler.cs:50-53` and `PartiesErasureWorkerHealthCheck.cs:37`. ADR/REQ-10 do not say whether `Enabled` disables only processing or monitoring too — two readings. |
| 6 | REQ-12 harness replaces `ICommandRouter` (own stream/status, idempotency always `Miss`) and substitutes `IProjectionUpdateOrchestrator`; only gateway auth/controller/pipeline is real | low | reject | Verified `LiveEventStoreErasureWorkerProofTests.cs:758,1104-1111`. Plan's design note already prescribed an in-process actor bridge with shared in-memory stores posting `/process` and `/project/v2`; router-level vs actor-level bridging is equivalent scope. The substantive unproven behavior is #9. |
| 7 | `AdminPortalGdprOperationState.ErasureInProgress` never produced from status strings; coordinator check is dead | low | reject | Verified; mirrors pre-existing `ErasurePending` enum value which is equally unmapped. Real UI gating via `PartyGdprOperationsPanel.IsErasurePending` string check is covered by tests. Wiring a mapper adds surface. |
| 8 | `PartyKeyManagementService.DeleteKeyAsync` tags `Hexalith.Parties.Security` meter with `("tenant", tenantId)`, now hit on every automated shred | medium | defer | Pre-existing code (not in diff); REQ-11 scopes no-leak to telemetry "introduced by the worker". Real I8 tension once that meter is exported. |
| 9 | Post-shred projection delivery in real EventStore may be skipped: `ProjectionEventWireBuilder` returns Unreadable on the first unreadable protected event and `ProjectionUpdateOrchestrator` aborts delivery, so `PartyEncryptionKeyDeleted`/`ErasureVerified`/`PartyErased` might never project and the worklist would never clear | maybe-false | defer (high, unverified) | `references/Hexalith.EventStore/.../ProjectionUpdateOrchestrator.cs:352-364` + `ProjectionEventWireBuilder.cs`; Parties adapter classifies destroyed key as `KeyInvalidatedOrDeleted`. Pre-existing for the manual erasure path. Settle by running a live topology erasure (`PARTIES_MTLS_TOPOLOGY_TESTS=true`) against the EventStore 7.6.0 server and observing post-shred projection delivery. |

### Pass 2 (quick lens, after loop 1) — high 0 / medium 3 / low 2 / false 3 / maybe-false 0

| # | Finding | Verdict | Route | Evidence |
| --- | --- | --- | --- | --- |
| 10 | Gateway 403/503 map to `TransientFailure` without the credential-unavailable flag, and `HandleCommandFailure` clears it, so `/health` stays Healthy while the outbound grant is missing | medium | patch | Verified against Design Note "Bound-workload submitter" (403/503 → set credential-unavailable) and REQ-08 row; `BoundWorkloadPartyErasureCommandSubmitterTests.cs:178-179` asserts the opposite. Fix: flag 401/403/503 gateway failures as credentials-unavailable and update the test. |
| 11 | Parties already `ErasurePending` before rollout never enter the worklist (no new events, no backfill), so they are neither processed nor monitored | medium | defer | Verified: worklist is written only on live `/project/v2` erasure deliveries; `EraseParty` on pending is `NoOp`. The stuck pending state predates this change (no worker existed); no tenant enumeration source exists for a backfill. Pre-GA module (GATE-KMS open), so production exposure is unlikely but must be resolved before regulated go-live. |
| 12 | After `CompletePartyErasure` completes but before `PartyErased` projects, the next sweep sees the stale `KeyDestroyed` item, re-runs store cleanup and overwrites the persisted verification report, then sends a `NoOp` `MarkErasureVerified` with a new report id | medium | patch | Verified in `ReleaseAndPruneIfProjectedTerminalAsync` + stage 3 (prune only when Detail already shows `Erased`). Fix: in stage 3, reuse an already-persisted `Complete` verification report for the same tenant/party whose timestamp is not earlier than the certificate's, instead of re-running cleanup and overwriting it (mirrors certificate reuse). |
| 13 | Untyped `catch (InvalidOperationException)` marks credentials unavailable | low | reject | The reachable source is `EventStoreGatewayClient.SendWorkloadAsync` "EventStore workload credentials are unavailable" (`EventStoreGatewayClient.cs:330-332`), which is exactly the credentials case; other client `InvalidOperationException`s require tenant/scope headers the submitter never sets. Narrowing adds restructuring for an unreachable case. |
| 14 | `ReconcileWorklistAsync` swallows worklist write exceptions with no diagnostic, so a persistent fault is a silent retry loop | low | patch | Verified `catch (Exception) { return false; }`. Fix: log a source-generated warning with the exception type name only (no IDs), via the handler's existing logger factory, outside `Fold`. |
| 15 | Grace fence trusts caller-supplied `StartedAt`/`GracePeriodEndsAt` | false | reject | Matches the user's loop-1 decision exactly; the defect being closed (#1, stale request identity) is enforced by the aggregate via `ErasureRequestedAt`. `BeginPartyErasure` is an internal catalog command submitted only by the worker, which computes both values from `TimeProvider` and configured `GracePeriod`. No reachable bypass shown. |
| 16 | Legacy snapshot restoring `ErasurePending` with `ErasureRequestedAt == null` makes every `BeginPartyErasure` reject forever | low | patch | Verified `Handle(BeginPartyErasure)` mismatch check rejects when state value is null. Direct correction: apply the request-identity check only when `state.ErasureRequestedAt` is non-null (grace check still applies), and add a test. The `PartyNotFound` sub-claim needs a worklist item without a party and is not shown reachable. |
| 17 | Rejected begins counted on `parties.erasure.worker.completed` mislead dashboards | false | reject | The increment carries `outcome="rejected"` (`RecordCompleted(currentStage, "rejected")`), so dashboards can and must split by outcome; a cancel-wins rejection is a legitimate terminal outcome of the begin stage. |

## Design Notes

- **Worklist placement & schema (`src/Hexalith.Parties.Projections/Erasure/`):** Place `IPendingErasureWorklistStore` and `PendingErasureWorklistStore` in `Hexalith.Parties.Projections` (already references `IReadModelStore`, `ReadModelWritePolicy`, `PartySdkReadModelOptions`; zero new project refs). Keys: `parties:erasure-worklist:v1:tenants` (`PendingErasureTenantIndex`) and `parties:erasure-worklist:v1:tenant:{tenantId}` (`PendingErasureTenantWorklist` holding `Dictionary<string, PendingErasureWorkItem>`). `ReconcileAsync` uses `ReadModelWritePolicy.UpdateAsync` with sequence guard (`sequence >= existing.LastSequenceNumber`), preserves `RequestedAt`/`RequestedSequenceNumber` across transitions of the same request, removes on `Active`/`Erased`, and updates the tenants pointer only on empty<->non-empty transitions.
- **Projection reconciliation:** In `PartyDetailSdkProjectionHandler`, accept optional `IPendingErasureWorklistStore? worklistStore = null` (backward compatible with existing direct test ctors and `PartySdkProjectionCategoryTests`). Reconcile only when the batch contains an erasure lifecycle event (extracting highest sequence, lifecycle status, and `ErasePartyRequested.RequestedAt`/sequence if present), after canonical batch commit AND on `AlreadyCompleted` redelivery (both `ProjectInlineAsync` and `ProjectBucketsAsync`), returning `Retryable("erasure-worklist-reconciliation-required")` on transient failure. Never reconcile in `PrepareRebuildAsync`.
- **Reconciler & lease/backoff (`src/Hexalith.Parties/Erasure/`):** Keep core cycle logic in an injectable `PartyErasureReconciler` driven by `PartyErasureReconcilerHostedService` (`PeriodicTimer` on `TimeProvider`) so unit/fault tests invoke `ProcessOnceAsync` deterministically. Lease acquisition writes `LeaseOwner`/`LeaseExpiresAt` via `ReadModelWritePolicy.UpdateAsync`, skipping active non-expired leases. Exponential backoff caps at `MaxBackoff` (`min(PollInterval * 2^(attempt-1), MaxBackoff)`). Reuse `GetCertificateAsync` when `TenantId`/`PartyId` match, `VerificationStatus == Verified`, and `KeyVersionsDestroyed` has all versions `> 0`; pass `report.Timestamp` and a fresh ULID `VerificationReportId` to `MarkErasureVerified`.
- **Bound-workload submitter:** Wrap `EventStoreGatewayClient` with a private `UnboundEventStoreWorkloadAssertionSource` calling `IWorkloadAssertionIssuer.IssueAsync(new WorkloadAssertionRequest(audience, operation))` **without** `Bindings`, signing `BoundWorkloadCommandProof.Issue` / `IssueStatusLookup` with UTC `clock.GetUtcNow().ToUniversalTime()` and `Authentication:BoundStreamRead:PrivateKey`. Map `CommandStatus.Completed` -> `Completed`, `response.IsRejected` -> `Rejected`, and everything else (`PublishFailed`, `TimedOut`, non-domain rejection, timeout, 403/503, missing credentials) -> `TransientFailure` (setting credential-unavailable state for health `Degraded`).
- **Observability & health:** Create `Meter("Hexalith.Parties")` in `PartyErasureObservability` holding observable gauges (`parties.erasure.pending.count`, `parties.erasure.pending.overdue_count`, `parties.erasure.pending.oldest_age_seconds`) backed by an atomic snapshot updated each reconciler sweep, plus counters (`parties.erasure.worker.attempts`, `parties.erasure.worker.completed`, `parties.erasure.worker.failed`) tagged only with coarse `stage`/`outcome`. Register `"parties-erasure-worker"` health check with `tags: []` and `failureStatus: HealthStatus.Degraded` (excluded from `/ready`).
- **Historical REQ-12 gateway component fixture (`tests/Hexalith.Parties.IntegrationTests/Erasure/`):** Host real `gateway::Program` (`WebApplicationFactory<gateway::Program>`) configured with `Authentication:BoundCommand:AllowedDomains:parties=party`, `Authentication:BoundStreamRead:PublicKeys:parties`, and real `DaprInternal` workload JWT validation alongside real `Hexalith.Parties` (`WebApplicationFactory<Program>`) sharing persistent in-memory `IReadModelStore`, `IPartyErasureRecordStore`, `IKeyStorageBackend`, and EventStore stream/status store via an in-process `IAggregateActor` bridge that posts to Parties `/process` and `/project/v2`. Exercise Party A (cancelled within `GracePeriod` -> 0 `DeleteKeyAsync`, `Active`, readable) and Party B (one `EraseParty` gateway command -> restart Parties host mid-erasure -> lease expiry -> complete `PartyErased` + duplicate `/project/v2` redelivery -> destroyed key, persisted cert+report, redacted `PartyDetail`, removed `PartyIndex`/`PartySearch`).

- **Grace fence (loop 1):** Add `PartyState.ErasureRequestedAt` (`DateTimeOffset?`), set in `Apply(ErasePartyRequested)` from `RequestedAt`, cleared in `Apply(PartyErasureCancelled)`; declare it with the other erasure properties and keep `Apply` ordering rules. Add `ExpectedRequestedAt` and `GracePeriodEndsAt` to `BeginPartyErasure` (contract is new in this change, so additive; update public API snapshot and validator: `GracePeriodEndsAt >= ExpectedRequestedAt`). In `Handle(BeginPartyErasure)` while `ErasurePending`: reject with `PartyErasureInProgress` (`Status = "ErasurePending"`, message `"Party erasure request does not match the pending request."` or `"Party erasure grace period has not elapsed."`) when `state.ErasureRequestedAt != command.ExpectedRequestedAt` or `command.StartedAt < command.GracePeriodEndsAt`. Reconciler sends `item.RequestedAt` and `item.RequestedAt + GracePeriod`; on rejection it keeps the item (backoff) unless the read model confirms `Active`/`Erased`. Update `PartyStateSnapshotCodec.s_properties` and prove an existing 21-property snapshot (numeric and string enum forms) still restores, with `ErasureRequestedAt = null`.
- **Lease renewal and certificate write fence (loop 1):** Add `TryRenewLeaseAsync(tenantId, partyId, owner, now, duration, ct) -> bool` to `IPendingErasureWorklistStore` (succeeds only while `LeaseOwner == owner`). The reconciler renews before each side-effecting stage (KMS destruction, each command submission, verification) and returns without further side effects when renewal fails. Before `SaveCertificateAsync`, re-read the certificate and reuse an existing valid one instead of overwriting it.
- **Disabled worker monitoring (loop 1):** When `Enabled=false`, `ProcessOnceAsync` still collects work items and updates the snapshot (and emits the overdue warning) but does not lease or process; the health check evaluates overdue items regardless of `Enabled` (credential state only matters when enabled).
- **Credentials flag (loop 1 patch):** derive `CredentialsUnavailable` from `!AreCredentialsConfigured`, carrying the prior failure flag only while processable items remain, so restored credentials clear `Degraded` without a successful command.

## Verification

**Commands:**
- `dotnet build Hexalith.Parties.Standalone.slnx --configuration Release` -- expected: 0 errors, 0 warnings.
- `pwsh scripts/test.ps1 -Lane unit -Configuration Release` -- expected: all 13 unit test projects pass (including Contracts snapshot, Catalog, Server, Projections, Security, AdminPortal, ConsumerPortal, UI).
- `dotnet test --project tests/Hexalith.Parties.Tests/Hexalith.Parties.Tests.csproj --no-build --configuration Release --filter-class Hexalith.Parties.Tests.Erasure.*` (and full `Hexalith.Parties.Tests` + `Hexalith.Parties.IntegrationTests` REQ-12 class) -- expected: all tests pass, 0 skipped on REQ-12.
- `python3 scripts/render-platform-declaration.py --check && bash scripts/check-no-warning-override.sh && python3 references/Hexalith.Builds/check.py` -- expected: exit 0.

## Code Review

### 2026-12-27

**Code review complete.** 0 `decision-needed`, 23 `patch`, 2 `defer`, 5 rejected.

**Hold Story #9.** The aggregate rejects a start after cancellation. I found no path that proves a cancelled, active party lost its key. The remaining risks include losing new requests during replay, replacing verified evidence after lease expiry, and failing to deliver terminal events after irreversible destruction. The integration bridge supplies the very behavior that needs proof.

High · code change / sharded · 73 paths · cleanroom static review. Base `308efc9c4ab8728b8bf3e1285f6cd365df033b89`, reviewed head `86cb1bad0f8b8b3096e9faa7bf498d4967a58f9c`. EventStore references below use the 7.6.0 package source at `7642e92e54ded6f5337a0ab8f86929b34c1ce515`. Deployment bindings remain unverified. No fixes, builds, tests, live topology runs or gates ran during this review. Stories 8.7–8.9 remain parked. No ticket status changed.

#### Requirement assessment

| Requirement | Static verdict | Evidence and remaining work |
| --- | --- | --- |
| REQ-01 | Pass for specified states | `PartyAggregate.Handle(BeginPartyErasure)` starts pending, rejects active and returns an idempotent no-op after start. F10 covers the missing-party boundary. |
| REQ-02 | Partial | Exact post-start cancellation rejection, repeat erase, consent guards and legacy key marking are present. Restriction lifting remains writable (F13). |
| REQ-03 | Fail | Rebuild and the two canonical slots remain intact. Redelivery, pruning and overlapping commits can corrupt or lose work (F5, F6, F19). |
| REQ-04 | Partial | Modern request identity and grace checks protect cancellation. A stale delivery can stall a replacement request. Both concurrent commit orders still need proof (F5, F22). |
| REQ-05 | Fail | The sequential path exists. Protection, authorization on resume, cleanup readiness and terminal delivery have gaps (F1–F4, F7–F10, F15). |
| REQ-06 | Partial | Status follows committed Detail and new submissions use fresh ULIDs. Timeout, response scope and append recovery need stronger evidence (F7, F15, F16, F20). |
| REQ-07 | Fail | Sequential certificate and report reuse works. Concurrent writers can regress evidence. Crash and storage faults lack deterministic coverage (F4, F6, F20, F21). |
| REQ-08 | Partial | Bound proofs and unbound assertions are present. Resumed work, contradictory responses, timeout and multi-tenant grant failures remain (F7, F15, F16, F18). |
| REQ-09 | Partial | Enum 6, legacy 0–5, snapshot and catalog support and consumer mapping are present. Admin initial state can enable mutations (F14). |
| REQ-10 | Partial | Disabled processing retains monitoring and readiness stays separate. A missing tenant pointer or failed read can hide overdue work (F6, F17–F19, F25). |
| REQ-11 | Fail | Worker-owned coarse tags and warnings look appropriate. The real HTTP and protected replay paths can expose identifiers (F11, F12, prior #8). |
| REQ-12 | Fail | The bridge recreates protected storage and redacted projection input. Restart can succeed on host one (F1–F3, F20, F22). |

#### Handoff for high-priority patches

- [x] [Review][Patch] F1 · Establish that the history being shredded was protected [tests/Hexalith.Parties.IntegrationTests/Erasure/LiveEventStoreErasureWorkerProofTests.cs:885–909]
  - The bridge reconstructs a typed `PartyCreated` for protection. EventStore `DaprDomainServiceInvoker.cs:349–366` returns a serialized wrapper to `EventPersister.cs:221–244`. The server default is a no-op (`ServiceCollectionExtensions.cs:182`). `PartyPayloadProtectionService.cs:79–89` can skip disabled protection or a type without protected fields. `PartyKeyManagementService.cs:185–205` can verify zero versions. Prove the configured persistence path protects the actual event bytes before destruction and refuses to certify an unprotected first attempt. Test disabled protection, live encrypted storage and an idempotent retry after known destruction.
- [ ] [Review][Patch] F2 · Prove the first post-shred command reaches the domain [tests/Hexalith.Parties.IntegrationTests/Erasure/LiveEventStoreErasureWorkerProofTests.cs:825]
  - The bridge sends raw history to `/process`. For cold protected history the v7.6.0 `AggregateActor.cs:1483–1487,5459–5484` checks readability first. `EventStorePartyPayloadProtectionAdapter.cs:207–211,413–417` classifies a deleted key as unreadable. Parties redaction cannot help if the actor stops there. Exercise the configured actor after eviction and deletion and require a committed `PartyEncryptionKeyDeleted` and successful cleanup without exposing a profile.
- [ ] [Review][Patch] F3 · Deliver terminal events through the production projector [tests/Hexalith.Parties.IntegrationTests/Erasure/LiveEventStoreErasureWorkerProofTests.cs:996–1029,1104–1111]
  - The test redacts history and replaces the orchestrator. On unreadable protected history `ProjectionEventWireBuilder.cs:61–104` and `ProjectionUpdateOrchestrator.cs:317,352–364` stop delivery. `PartySdkReadModelEraser.cs:154` preserves lifecycle, so direct cleanup cannot establish committed terminal status. Demonstrate a supported delivery path using the real wire builder and orchestrator through restart and duplicate replay. Require all three post-shred events, an erased Detail tombstone, absent index and search entries and an empty worklist. This blocks acceptance even while the deployed configuration remains unverified.
- [x] [Review][Patch] F4 · Prevent stale writers from replacing erasure evidence [src/Hexalith.Parties/Erasure/PartyErasureReconciler.cs:304–340,400–457,472–510]
  - A lease can expire during KMS or cleanup. Certificate re-read and save are separate, and a late partial report can overwrite Complete before renewal. `PartyErasureRecordStore.cs:29–42` saves unconditionally. Manual `RetryErasureVerification` can also replace Complete and return NoOp while the worker advances using its local copy (`PartyDomainProcessor.cs:312,364–375`). Coordinate both writers, enforce ownership and monotonic evidence at persistence, and bind terminal submission to durable Complete evidence. Pause each save across takeover, release the older worker last, then interleave manual retry between report and terminal append. Require one authoritative verified certificate, no report regression and no stale terminal submission.
- [x] [Review][Patch] F5 · Keep request identity and sequence from the same commit [src/Hexalith.Parties.Projections/Handlers/PartyDetailSdkProjectionHandler.cs:431–465]
  - Cancel A, commit Detail for B, fail B’s worklist write, then replay A. A’s time can be stored at B’s sequence. `PendingErasureWorklistStore.cs:319–323` ignores equal-sequence repair and `PartyAggregate.cs:1028` keeps rejecting A. Reconcile from consistent evidence. Exercise inline and 64-event chunk boundaries and require B to run only after its own grace.
- [x] [Review][Patch] F6 · Repair tenant discovery after interrupted pruning [src/Hexalith.Parties.Projections/Erasure/PendingErasureWorklistStore.cs:414–425,485–529]
  - Prune observes empty, a concurrent enqueue sees the existing tenant pointer, then prune removes it and crashes before rechecking. A retried removal sees nonempty work and skips repair. Both the worker and monitor lose the tenant. Make discovery recoverable at this boundary. Crash after pointer removal, redeliver the removal and require the new item to appear in both scans.
- [x] [Review][Patch] F7 · Enforce the start receipt on resumed destruction [src/Hexalith.Parties/Erasure/PartyErasureReconciler.cs:232–291,304–312]
  - A projected `ErasureInProgress` supplies evidence of a committed start. It bypasses the explicit `Completed` result required on the pending path. After a lost response and restart, a worker without credentials can enter KMS before its next gateway refusal. Require durable matching completion or obtain it through an idempotent Begin before fresh destruction. Lose the response, project Started, restart without credentials and require retained work, degraded health and zero new deletes until confirmation.
- [x] [Review][Patch] F8 · Check mandatory cleanup configuration before destruction [src/Hexalith.Parties/Erasure/PartyErasureReconciler.cs:249–266,310–312]
  - `PartySdkReadModelEraser.cs:39–42` refuses cleanup when recovery reconciliation is unattested, the default. `PartyMemoryCleanupService.Inventory.cs:11` needs an endpoint for inventory. The proof supplies prerequisites at lines 1146–1148. Without them destruction can precede a predictable refusal while `PartySdkQueryService.cs:330–337` can still return unredacted Detail. Validate required configuration before starting, retain and alert on blocked work, and preserve cleanup safeguards. Exercise each missing prerequisite and recovery after configuration is restored.
- [x] [Review][Patch] F9 · Distinguish a missing key version from confirmed destruction [src/Hexalith.Parties/Domain/PartyDomainProcessor.cs:724–739,795–829]
  - `PartyKeyManagementService.cs:101–108` can report an unavailable individual version. Replay then redacts later protected events too. An active party with rotated, readable newer keys can lose profile state during rehydration. Require authoritative destruction evidence for redacted replay. Test missing version 1 with readable version 2 and a genuinely shredded history separately.
- [x] [Review][Patch] F10 · Require creation evidence for erasure [src/Hexalith.Parties/Domain/PartyAggregate.cs:944,1007]
  - A rejection-only stream can yield non-null state without `PartyCreated`. Erase and Begin lack the creation check used elsewhere at lines 29, 744 and 893. Reject a nonexistent party consistently. Replay a rejected creation, attempt erasure and start, and require no lifecycle event, work item or KMS call.
- [x] [Review][Patch] F11 · Keep tenant-bearing status URLs out of HTTP telemetry [src/Hexalith.Parties/Program.cs:52–60]
  - The named client uses factory logging. The status route embeds the tenant (`BoundWorkloadPartyErasureCommandSubmitterTests.cs:129–130`). [.NET logs the request URI at Information](https://raw.githubusercontent.com/dotnet/runtime/main/src/libraries/Microsoft.Extensions.Http/src/Logging/LogHelper.cs) and [query redaction leaves the path](https://learn.microsoft.com/en-us/dotnet/core/compatibility/networking/9.0/query-redaction-logs). `PartyErasureObservabilityAndHealthTests.cs:82–89,122–145` substitutes dependencies and scopes the meter. Keep coarse diagnostics while excluding identifiers from logs and spans. Capture the real named client on success, refusal and timeout and assert zero sentinel values.

#### Handoff for medium-priority patches

- [x] [Review][Patch] F13 · Guard restriction lifting during erasure [src/Hexalith.Parties/Domain/PartyAggregate.cs:1609–1626]
  - A restricted party can request erasure and `PartyState.cs:355` retains the restriction. `LiftRestriction` still emits while pending or started. Apply the erasure write guard. Test both states and preserve consent changes under restriction alone.
- [x] [Review][Patch] F14 · Load erasure status before enabling admin mutations [src/Hexalith.Parties.AdminPortal/Components/PartyGdprOperationsPanel.razor:297–329,378–401]
  - Opening the panel loads capabilities while status remains unknown. `ErasureVerificationReportPanelTests.cs:124` clicks refresh first. Resolve status for the current tenant and party before enabling writes. Open a started party and switch parties without refreshing. Verify non-cancellable copy and disabled mutations throughout.
- [x] [Review][Patch] F15 · Reject contradictory gateway scope [src/Hexalith.Parties/Erasure/BoundWorkloadPartyErasureCommandSubmitter.cs:127–134,191–197]
  - The SDK checks tenant and submission receipt. Completion still accepts conflicting aggregate or domain fields. `BoundWorkloadPartyErasureCommandSubmitterTests.cs:72,95–106` returns party-1 for party-2 and expects success. Validate the returned scope. Test mismatches with matching tenant and correlation and require zero KMS calls.
- [x] [Review][Patch] F16 · Bound the entire status wait [src/Hexalith.Parties/Erasure/BoundWorkloadPartyErasureCommandSubmitter.cs:146–219]
  - A stalled GET outlives the deadline, a late Completed wins before the timeout check and a full poll delay can exceed the remaining time. Enforce the time-provider budget across requests and delays. Simulate a hung GET, late success and host cancellation and distinguish timeout from shutdown.
- [x] [Review][Patch] F17 · Isolate tenant scan failures [src/Hexalith.Parties/Erasure/PartyErasureReconciler.cs:50–52,110–124]
  - A failed tenant read aborts the sweep. `PartyErasureReconcilerHostedService.cs:53` logs it but the old healthy snapshot can persist. Continue scanning accessible tenants, indicate incomplete scans through degraded health and retry. Fault the first of two tenants and verify the second is processed and counted, with readiness unchanged.
- [x] [Review][Patch] F18 · Preserve outstanding credential failures [src/Hexalith.Parties/Erasure/PartyErasureReconciler.cs:158–165,285,370,549–560]
  - A later success or unrelated transient can clear another tenant’s 403 during backoff. Keep the aggregate health flag until affected work succeeds or leaves the queue without exposing tenant labels. Test both tenant orders, backoff, recovery and an empty queue.
- [x] [Review][Patch] F19 · Prevent stale inserts after removal [src/Hexalith.Parties.Projections/Erasure/PendingErasureWorklistStore.cs:312–355,398–407]
  - Pause a pending delivery after Detail commits (`PartyDetailSdkProjectionHandler.cs:206–210`). Cancel and remove, then resume the delayed insert. Removal discarded the highest sequence. The old item can cause false overdue alerts until the worker converges. Preserve ordering across removal and verify no resurrection with processing disabled. This case does not demonstrate a cancelled-party deletion.
- [x] [Review][Patch] F20 · Force a real restart checkpoint [tests/Hexalith.Parties.IntegrationTests/Erasure/LiveEventStoreErasureWorkerProofTests.cs:163–166,206–228]
  - Host one can retry the single failure after 50 ms before disposal. The test waits for a certificate and Started and discards the lease result. Block the key-deleted append on host one, assert failure and lease ownership, then require host two to resume after expiry with a fresh message ID, one deletion and the original certificate.
- [x] [Review][Patch] F21 · Inject failures at irreversible boundaries [tests/Hexalith.Parties.Tests/Erasure/PartyErasureReconcilerTests.cs:190–201,846–862]
  - The key fake verifies and `InMemoryErasureRecordStore.cs:29–46` always saves. Independently fault deletion, certificate persistence after deletion and report persistence after cleanup. Assert retained work, backoff, last committed status and withheld later commands, then restart and verify convergence and evidence reuse.
- [x] [Review][Patch] F22 · Exercise both concurrent cancellation orders [tests/Hexalith.Parties.Tests/Erasure/PartyErasureReconcilerTests.cs:145–166]
  - The worker test scripts rejection. The live proof at line 121 cancels within grace. Coordinate two real command turns at the deadline. When cancellation commits first, assert readable Active, no deletion and eventual pruning. When Begin commits first, require the exact rejection and a single destruction.
- [x] [Review][Patch] F23 · Align lifecycle and legacy guidance [docs/data-models.md:38,82,133–134,184]
  - Update the lifecycle and `docs/architecture.md:227` for value 6, Started and worker operation. This result’s line 124 says missing legacy request times block indefinitely. `PartyAggregate.cs:1028` skips only the null identity check and retains grace. Reconcile documentation with `PartyAggregateErasureTests.cs:541–570` and the actual worker options.
- [x] [Review][Patch] F25 · Isolate the observability test meter [tests/Hexalith.Parties.Tests/Erasure/PartyErasureObservabilityAndHealthTests.cs:82–102,168–173]
  - The listener enables every meter with the same name and saves the last gauge by instrument name. A concurrent `PartyErasureReconcilerTests.cs:589` instance can replace the overdue sample with zero. Select the intended instance or isolate the test. Run with another same-named meter reporting conflicting values and assert stable counts.

#### Unresolved decisions

None. Keep the existing external dependencies and Stories 8.7–8.9 parked.

#### New deferrals

- [x] [Review][Defer] F12 · Remove identifiers from protected replay logs [src/Hexalith.Parties.Security/PartyPayloadProtectionService.cs:169,892–908] — deferred: The pre-existing provider logs tenant and party at Information when `PartyDomainProcessor.cs:731` opens a live protected event. Include this dependency in privacy signoff. Capture a real Begin replay with sentinel IDs after removing them and inspect all provider logs independently of the Security meter.
- [x] [Review][Defer] F24 · Qualify folded snapshot recovery before enabling it [src/Hexalith.Parties/Domain/PartyDomainProcessor.cs:713–724] — deferred: The result records folded snapshots as disabled. A protected profile-only snapshot can fail before the tail is examined (`PartyPayloadProtectionService.cs:514–521`, `PartyDomainProcessorValidationTests.cs:1017–1048`). Before enabling, verify cold recovery from full history or a validated fallback after destruction. Also exercise a stale request against a legacy null request time.

#### Previous review verification

| Prior items | Disposition at reviewed head |
| --- | --- |
| #1, #16 | The aggregate checks known request times and grace. A legacy null time skips identity only (`PartyAggregateErasureTests.cs:541–570`). The old indefinite-block note is stale. F5 covers convergence after mismatched redelivery. |
| #2, #12 | Partial. Stage renewals, a certificate re-read and reuse of a matching Complete report no older than the certificate (`PartyErasureReconciler.cs:643–656`) address sequential retries. F4 remains open under takeover or manual retry. |
| #4, #5, #10 | Empty-work credential recovery, monitoring while disabled and 401/403/503 mapping are present. A later tenant can still clear an outstanding failure (F18). |
| #14 | Corrected. `PartyDetailSdkProjectionHandler.cs:476–491` warns using the exception type outside the fold. |
| #3, #6, #7 | Prior rejections stand. Empty destroyed versions are legal on retry (`docs/gdpr-key-rotation-and-shredding.md:13–20`). The bridge is permitted but cannot prove F1–F3. The panel gates on status strings once loaded. |
| #13, #15, #17 | Prior rejections stand. Missing credentials can raise the caught exception. The trusted worker supplies time and grace. Rejected starts have an explicit rejected outcome tag. |

#### Three existing deferred findings

- **#8 — confirmed privacy dependency.** `PartyKeyManagementService.cs:197,209` tags success and failure with tenant on `Hexalith.Parties.Security`. The tag is present regardless of export. Verify both paths without identifiers before privacy signoff. Export was not established.
- **#9 — escalate to acceptance blocker.** The pinned source supports the unreadable-history failure path. The current proof bypasses it. Resolve F2 and F3 using the actual server binding, including a cold command and post-shred projection redelivery. Do not infer a production outage from this static assessment.
- **#11 — retain as rollout condition.** Live deliveries populate the worklist, rebuild intentionally leaves it alone and repeat Erase on pending emits nothing. Before rollout, demonstrate zero existing pending parties or seed them through an authorized replay or backfill and reconcile monitored counts. No new ledger entry duplicates these three items.

#### Rejected candidates

- R1 — No independent timestamp bypass was established. The trusted worker computes the deadline in `PartyErasureReconciler.cs:250–257` and the aggregate checks known request times at `PartyAggregate.cs:1028`.
- R27 and R53 — Two duplicate reports of prior #8. The tenant tag remains an open dependency.
- R32 — Duplicate of prior #11. The rollout condition remains open.
- R66 — `EventStoreGatewayClient.cs:165–167,256–259` already enforces the submission receipt message ID and canonical tenant. F15 is limited to contradictory returned scope.

### 2026-12-27 · Incremental review after remediation

**Code review complete.** 0 `decision-needed`, 2 `patch`, 0 `defer`, 8 rejected.

High · change / sharded · working tree against `86cb1bad0f8b8b3096e9faa7bf498d4967a58f9c` · uncommitted on `b4aa462828315a977c35206c11f5bfb3082d79bd`. The two open items retain the original identifiers and checkboxes above. The review used the existing result as prior evidence and scoped out the unrelated gitlinks and existing deferred ledger. The developer applied fixes between read-only passes.

#### Open patches

* **F2, high.** The pinned actor rejects protected history before dispatch. The settling test must cold-start the actual protected server after deletion, submit the bound command and read a committed `PartyEncryptionKeyDeleted` event from the same stream. A direct `/process` call cannot establish this.
* **F3, high.** The pinned wire builder returns no events and the projection orchestrator stops. Require production dispatch of KeyDeleted, Verified and Erased over restart and duplicate replay. Verify a redacted Detail, absence from Index and Search, and an empty pending worklist. Do not synthesize projection input to claim this result.

#### Decisions and prior deferrals

No open intent decision. F12 and prior #8 remain privacy dependencies, F24 remains disabled, and prior #11 requires pending-party reconciliation before rollout. Prior #9 is covered by F2 and F3. Do not enable folded snapshots. Leave Platform grants, production KMS, replica revocation and Stories 8.7–8.9 with their existing owners.

#### Rejected candidates after grouping

1. A separate tenant-check defect is refuted by `EventStoreGatewayClient.cs:252–257` and the mismatch test.
2. An empty version list remains valid on a verified retry after prior evidence under `docs/gdpr-key-rotation-and-shredding.md:13–20`. First-time absence fails.
3. Expanding admin retry to additional states exceeds the supported partial and failed states in `AdminPortalGdprOperationContractTests`.
4. A successful explicit null status is the pre-transition result in `PartySdkQueryService.cs:185–196`. Historical backfill is tracked separately.
5. The protected replay log finding duplicates F12.
6. Tenant tags on the Security meter duplicate prior #8.
7. Folded snapshot qualification duplicates F24.
8. Cross-replica raw-key revocation is excluded by the story. Local cache refill races were fixed.

## Remediation against 86cb1bad

Story #9 stays open for independent high-depth re-review. These results supersede the earlier acceptance and live-proof claims. The reviewed revision is `86cb1bad0f8b8b3096e9faa7bf498d4967a58f9c`. Remediation commit `945fa47b4c0afa1562b24b1f9e9cdd621e813f99` follows `b4aa462828315a977c35206c11f5bfb3082d79bd` on `main`. There were no intervening changes in src, tests or docs. The original implementation baseline and frozen intent remain intact.

**Deployment hold.** The new startup setting `Parties:Erasure:PostShredDeliveryQualified` defaults to false. Keep it false on the pinned server. The worker keeps scanning, retains work, degrades health for blocked requests and permits existing post-deletion cleanup when its prerequisites are present. Only qualify a deployment after a real cold command and projection proof. The test bridge opts in solely to exercise the component workflow. Its green result cannot authorize deployment.

### Evidence by finding

| Original item | Implementation and observed regression check |
| --- | --- |
| F1 | `PartyPayloadProtectionService.cs:59` resolves the serialized wrapper against the Contracts assembly and checks the actual bytes and format. The gateway fixture uses the packaged invoker conversion and `EventPersister.PersistEventsAsync` with the Parties provider. Actor-state writes contain protected metadata, the encrypted creation payload and neither sentinel name. `BeginRejectsUnprotectedHistoryEvenIfAKeyExists` covers plain, mixed and omitted snapshot prefixes. A first empty inventory fails. Disabled protection blocks work. A scoped audit and fresh readback permit retry. The actor store is a substitute. Production provider enrollment and storage remain unverified. |
| F2 | **Blocked upstream.** `LiveEventStoreErasureWorkerProofTests.cs:346` constructs a fresh packaged actor after deletion and calls its actual readability check with persisted envelopes. It throws `ProtectedDataUnreadableException` at sequence 1 with `KeyInvalidatedOrDeleted`. No post-shred domain dispatch or committed key-deleted event was proved on that route. |
| F3 | **Blocked upstream.** The same probe calls the packaged `ProjectionEventWireBuilder.BuildAsync`. It returns `KeyInvalidatedOrDeleted` and null events. The orchestrator cannot send the three terminal events through this path. Redelivery and redacted Detail, Index and Search assertions in the bridge remain component checks. |
| F4 | `PartyErasureReconciler.cs:241` checkpoints the confirmed request and winning certificate under the lease ETag. Each acquisition gets a fresh owner. KMS receives one attempt per lease-bound call. `PartyErasureRecordStore.cs:29` uses first-write ETags for worker and manual updates. Both paths reread durable evidence. `TakeoverDuringEvidenceWriteRejectsStaleWriterAndTerminalSubmission` pauses each write, expires the lease and releases the old writer last. One certificate, Complete and one terminal submission survive. `RenewalResponseAfterLeaseExpiryCannotStartCleanup` covers a successful renewal arriving too late. `CancellationDuringAuditPreventsPhysicalDeletion` guards the final call. Manual retry reuses Complete and replaces stale success with current failed cleanup. |
| F5 | `PartyDetailSdkProjectionHandler.cs:314,370,451` retains request time and sequence together in Detail, including cleanup. `OldDeliveryAfterFailedReplacementUsesCommittedRequestIdentity` fails B’s handoff, redelivers A and verifies B at sequences starting at 2 and 64. `StaleWorklistAfterCancelAndReRequest` verifies B’s grace. |
| F6 | `PendingErasureWorklistStore.cs:424` reads the index before the tenant, refreshes the pointer ETag for every nonempty handoff and retries both reads on conflict. Tests restore interrupted discovery by redelivery and pause prune across enqueue without redelivery. Both scans can discover the other party. |
| F7 | `PartyErasureReconciler.cs:279,348` requires a matching durable Completed receipt or idempotent Begin before fresh destruction. Projected Started alone with missing credentials leaves degraded health, retained work and zero deletions. Restoring credentials confirms Begin. |
| F8 | `ErasurePrerequisites.cs:8` and `PartyErasureReconciler.cs:84,192,386` check delivery qualification, enabled protection, the inventory endpoint, required startup credentials even with indexing off and historical reconciliation attestation. `RestartRequiresPrerequisitesAndConfirmedBegin` removes each prerequisite and verifies recovery after restoration. `FailureAfterBeginDefersDeletionUntilRecovery` also drops credentials or protection during Begin and faults the retry actor. A startup check cannot ensure live access. |
| F9 | `PartyDomainProcessor.cs:843` requires scoped verified destruction evidence or committed destruction before redaction. Tests fail closed on missing version one with a readable second version, verify actual shredded histories separately and check the authenticated HTTP replay boundary. Local eviction rejects in-flight refills for both key reads on success and exception. |
| F10 | `PartyAggregate.cs:944,1008` requires creation evidence for Erase and Begin. `RejectedCreationCannotStartErasure` gets PartyNotFound with no lifecycle transition. |
| F11 | `PartiesServiceCollectionExtensions.cs:393,489` suppresses factory URL logs, redirects and transport activities for status and inventory requests. Loopback tests capture logs and HTTP activities with tenant and message sentinels for success, 403 and cancellation. The separate deadline tests exercise timeout. Security-provider diagnostics remain deferred. |
| F13 | `PartyAggregate.cs:1619` applies the write guard to LiftRestriction. `CannotLiftRestrictionDuringErasure` covers pending and started. Restriction-only consent tests remain green. |
| F14 | `PartiesAdminPortal.razor:430` passes the live tenant signature. The panel loads status on open and switch, disables actions while loading and on failed reads and gates retry. The HTTP client rejects failed envelopes, missing status payloads and foreign status or certificate scope. bUnit exercises direct opening, switching parties and tenants, invalid status and refresh. Explicit null payload preserves the existing no-transition convention. |
| F15 | `BoundWorkloadPartyErasureCommandSubmitter.cs:212` rejects conflicting domain, aggregate and message fields. The SDK validates tenant. The transport theory rejects each mismatch without a Completed receipt. The worker gates KMS on Completed. |
| F16 | `BoundWorkloadPartyErasureCommandSubmitter.cs:148` bounds requests and delays using the injected clock. Hung GET and late completion return transient failure. Shutdown propagates cancellation. |
| F17 | `PartyErasureReconciler.cs:128` isolates tenant and discovery errors. A first-tenant outage leaves the second visible and processable. Health reports incomplete scans until a successful rescan. Readiness remains independent. |
| F18 | `PartyErasureReconciler.cs:182` retains credential failures per request across backoff and incomplete scans. Tests deny either tenant, let the other succeed and verify recovery or queue removal clears the warning. |
| F19 | `PendingErasureWorklistStore.cs:312,400` keeps a removal sequence per party. A delayed older pending insert after cancellation cannot recreate the item or a live pointer. The test does not run a worker. Sequence markers persist until a separate safe compaction policy exists. |
| F20 | `LiveEventStoreErasureWorkerProofTests.cs:217–244` holds the failed append on host one, observes PublishFailed, Started, lease and original certificate. Host two sees pending work one tick before expiry. The test moves only the worker clock, verifies the second submission timestamp and fresh ID, one deletion and the original certificate. |
| F21 | `FaultAtIrreversibleBoundaryRetainsCommittedStatusAndRestarts` faults KMS, certificate storage and report storage independently. It checks backoff, committed status, withheld commands, restart, evidence reuse and empty queue. `RetryAfterDeletionWithInterruptedReadbackRequiresPriorKeyInventory` checks recovery of a lost readback without another physical delete. |
| F22 | `GraceDeadlineSerializesBothAggregateTurnsBeforeDestruction` coordinates actual aggregate handlers at the grace deadline. Cancel-first yields readable Active, empty work and zero deletion. Begin-first gives the exact non-cancellable rejection and one deletion. |
| F23 | `docs/data-models.md:38,82,133,188`, `docs/architecture.md:227,333–337,431` and the corrected implementation note cover value 6, repeat Erase, Started, options, hold and legacy behavior. `Handle_BeginPartyErasure_LegacySnapshotWithoutRequestedAt_AppliesOnlyGraceCheck` retains the deadline. |
| F25 | `PartyErasureObservabilityAndHealthTests.cs:144` selects the exact meter scope, asserts the exported name and samples alongside another instance with conflicting gauges. The overdue count and age remain stable. |

### Exact EventStore blocker

The package is EventStore 7.6.0. Matching source revision `7642e92e54ded6f5337a0ab8f86929b34c1ce515` under `src/Hexalith.EventStore.Server/` establishes the following control flow.

* `Actors/AggregateActor.cs:1483–1487,5407–5494` verifies readability before domain invocation. The Parties adapter uses the ordinary provider path. A deleted key fails the check. The logical digest check also prevents replacing protected historical application data with redacted bytes.
* `Projections/ProjectionEventWireBuilder.cs:61–104` refuses the unreadable stream. `Projections/ProjectionUpdateOrchestrator.cs:317,352–364` returns before projection dispatch. Direct cleanup preserves committed lifecycle and cannot manufacture terminal events.
* A supported upstream replay and projection contract, server registration of the Parties protection provider and an independent real-topology run are required. The server default no-op provider cannot establish protected persistence. No EventStore or Platform sources, package pins or grants changed.

## Verification & AC Proof

| ID | Implementation (file:line) | Executed Test / Command | Observed Result |
| --- | --- | --- | --- |
| REQ-01 | PartyAggregate.cs:1005, PartyState.cs:370 | PartyAggregateErasureTests | Pending starts, Active rejects, existing progress is idempotent. Nonexistent parties reject. |
| REQ-02 | PartyAggregate.cs:944,971,1619 | Server aggregate suite | Cancellation, repeat requests, legacy key deletion, consent and restriction guards passed. |
| REQ-03 | PartyDetailSdkProjectionHandler.cs:314,451, PendingErasureWorklistStore.cs:424 | PartyDetailErasureWorklistProjectionTests and PendingErasureWorklistStoreTests | Repair, prune, ordering, two slots and pure rebuild passed. |
| REQ-04 | PartyErasureReconciler.cs:89,300 | GraceDeadlineSerializesBothAggregateTurnsBeforeDestruction and CancelWithinGracePeriod | Both orders tested. Cancel-first and within-grace paths left readable Active with zero deletion. |
| REQ-05 | PartyErasureReconciler.cs:348,394,503 | GracePeriodDeferral and gateway component fixture | Local stages passed. **Blocked** on F2 and F3 for real automatic convergence. |
| REQ-06 | PartyErasureReconciler.cs:432,560, PartySdkQueryService.cs:173 | FailedEventAppends and RetryErasureAppendFailureOrCancellation | No lifecycle advancement on failed appends. Fresh retry IDs observed. Live post-shred appends remain blocked. |
| REQ-07 | PartyErasureReconciler.cs:241,408, PartyErasureRecordStore.cs:29 | FaultAtIrreversibleBoundary, TakeoverDuringEvidenceWrite, PartialOrFailedStoreCleanup and gateway restart | Local recovery and redelivery passed. Real cold convergence remains blocked. |
| REQ-08 | BoundWorkloadPartyErasureCommandSubmitter.cs:148,214 | BoundWorkloadPartyErasureCommandSubmitterTests | Multi-tenant proof, missing credentials, contradictory receipts, HTTP errors, deadline and cancellation passed. Platform grants remain external. |
| REQ-09 | PartyState.cs:370, PartyGdprOperationsPanel.razor:381,537 | Contracts, catalog, server, client, AdminPortal, ConsumerPortal and UI projects | API and snapshot compatibility and opening or switching to a started party passed. |
| REQ-10 | PartyErasureObservability.cs:23, PartiesErasureWorkerHealthCheck.cs:34 | PartyErasureObservabilityAndHealthTests and tenant outage tests | Counts, overdue age, incomplete scan health, credentials and readiness separation passed. |
| REQ-11 | PartiesServiceCollectionExtensions.cs:489, PartyErasureObservability.cs:23 | NamedGatewayClientNeverEmitsTenantStatusPath and MetricsOverdueWarningAndZeroPiiAudit | Worker-owned HTTP, metrics, health and log captures passed. Full privacy signoff remains open for F12 and prior #8. |
| REQ-12 | LiveEventStoreErasureWorkerProofTests.cs:234,346 | Focused gateway class | **Blocked.** Packaged negative checks reproduced both refusals. Success in the bridge is excluded from production proof. |
| FR-Admin-4 | PartyGdprOperationsPanel.razor:381 | AdminPortal component tests | Initial status, switch, malformed reply and action guards passed. |
| FR-Consumer-4 | PartyAggregate.cs:971 | ConsumerPortal and UI projects | Existing consumer state mapping and cancellation behavior preserved. |
| NFR3 | PartiesServiceCollectionExtensions.cs:489 | Worker telemetry captures | Worker-only checks passed. Provider signoff open. |
| NFR4 | PartyGdprOperationsPanel.razor:222 | ErasureVerificationReportPanelTests | Started status and non-cancellable controls passed. No live completion claim. |
| UX-DR13 | PartyGdprOperationsPanel.razor:381 | AdminPortal and UI tests | Component coverage only. Browser topology NOT VERIFIED. |
| UX-DR15 | PartyGdprOperationsPanel.razor:537 | AdminPortal and UI tests | Component coverage only. Browser topology NOT VERIFIED. |
| UX-DR16 | PartyGdprOperationsPanel.razor:700 | AdminPortal and UI tests | Component coverage only. Browser topology NOT VERIFIED. |
| I5 | PartyState.cs:370 | Contracts public API snapshot | Existing numeric values retained. No Contracts changes in this patch. |
| I7 | PartyAggregate.cs:971,1005 | Aggregate, worker race and portal tests | Both front doors preserve the aggregate fence. Live completion blocked. |
| I8 | PartyErasureObservability.cs:23 | Sentinel and HTTP capture tests | Coarse worker diagnostics passed. F12 and prior #8 remain external privacy work. |
| No public HTTP/REST/MCP endpoints | PartiesServiceCollectionExtensions.cs:364 | Source diff and declaration check | Added internal methods on the existing sidecar-only retry actor and outbound registration. No added public route or frozen host edit. |
| 13 inbound DAPR ACL routes | module/hexalith.module-manifest.v2.json | `python3 scripts/render-platform-declaration.py --check` | Exit 0. No ACL or manifest changes. |
| DW-50 | PartyDetailSdkProjectionHandler.cs:278 | Projections tests | Detail and Processing remain the only canonical slots. |
| DW-58 | PartyDetailSdkProjectionHandler.cs:435 | Projection rebuild tests | No worklist or KMS writes from rebuild. Backfill remains external. |
| Platform, EventStore and CiCd ownership | Remediation and launch follow-up | `git diff --stat b4aa4628 -- references module .github` | Only the approved Memories gitlink restoration. No Platform, EventStore, grant, manifest or pipeline change. |
| GATE-KMS | PartyKeyManagementService.cs:177 | Key management tests | Synthetic backends only. Production KMS NOT VERIFIED. |
| audit-key-custody | ErasurePrerequisites.cs:11 | Startup and reload mode tests | Deployment custody NOT VERIFIED. |
| audit-replica-key-revocation | CachedPartyKeyManagementService.cs:37 | InFlightLookupCannotRefillAfterLocalEviction | Local eviction only. Cross-replica revocation expressly excluded. |

## Review

**Hold for independent high-depth re-review.** The developer review and incremental `bmad-code-review high` used session-model reviewers. The six review areas covered enclosing flows, cross-file history, verification gaps, intent, standards and security/concurrency. The review also examined cross-project interactions and ran a fresh gap sweep. Follow-up reviewers checked changes to the actor, manual recovery, mandatory stores and their tests. The eight rejections and the two outstanding patches are recorded in the incremental block above. No new deferred item was added.

Additional fixes from that review include the following.

* `PartyKeyRetryActor.cs:19,70` serializes reminder and direct retry creation with a durable erasure fence. `PartyKeyLifecycleService` delegates the entire retry turn. The authenticated actor route test checks reactivation, delayed scheduling, a reminder and direct retry with the pending state restored from the interrupted fence. It observes zero backend calls on fenced retries. This uses the Dapr actor runtime and an isolated HTTP state fixture. Upgrade every actor host before rollout.
* `PartyErasureReconciler.cs:362,475` and `PartyDomainProcessor.cs:336` fence retry creation and recheck inventory before evidence reuse. `ResumedVerificationFencesRetriesAndRejectsLiveKeys` covers both KeyDestroyed and Verified. `ManualVerificationFencesPendingCreationAndRefusesRecreatedKeys` rejects contradictory manual recovery.
* `ErasureVerificationService.cs:134` checks the three mandatory Cleaned rows before Complete can win or be reused. `CurrentCleanupReplacesIncompleteOrOlderReport` covers each omission independently plus empty and stale reports. Contradictory legacy D15 rows are rejected. `SuccessfulMultiUnitProgressIsNotAVerificationError` protects successful Memories cleanup with progress text.
* The tenant worklist retains a removal sequence per distinct removed party. Verify capacity for the deployment's largest tenant before rollout. No safe compaction horizon has been established.

## Verification runs on the remediation

The initial build and test lanes ran in a disposable `run-with-temp` workspace with `UseHexalithProjectReferences=false` and .NET SDK 11.0.101. Compared the changed source, test and documentation files byte for byte with the working tree. Counts below overlap across the focused runs and lanes. Local logs are in `artifacts/story9/`.

| Command or suite | Result |
| --- | --- |
| `dotnet build Hexalith.Parties.Standalone.slnx --configuration Release` | Exit 0, zero warnings and errors. See `release-final.log`. |
| `pwsh scripts/test.ps1 -Lane unit -Configuration Release -ContinueOnFailure` | 13 projects passed. 3,249 passed and one existing published SDK compatibility case skipped. The rerun includes both corrected pending-key retry tests. See `unit-final.log`. |
| `pwsh scripts/test.ps1 -Lane integration -Configuration Release -ContinueOnFailure` | All 3 projects passed on rerun. 3,285 passed and 18 existing Dapr, Redis or Memories runtime cases skipped. The prior run failed the unrelated 100K exact-search benchmark at 854 ms against 500 ms. Its unchanged threshold passed in the full rerun. See `integration-final.log`. |
| `dotnet test --project tests/Hexalith.Parties.Tests/Hexalith.Parties.Tests.csproj -c Release --no-build --no-restore` with MTP `--filter-class` for `Erasure.*`, `PartyDomainProcessorValidationTests`, `BeginPartyErasureValidatorTests`, `PartiesProcessEndpointTests`, `PartiesDomainServiceSecurityTests` and `PartyMemoryCleanupServiceTests` | 340 passed with no skips. See `mini-final.log`. A separate rerun of the 42 reconciler tests also passed. |
| `dotnet test --project tests/Hexalith.Parties.IntegrationTests/Hexalith.Parties.IntegrationTests.csproj -c Release --no-build --no-restore --filter-class 'Hexalith.Parties.IntegrationTests.Erasure.*'` | 2 passed. See `gateway.log`. The bridge substitutes actor routing and projection. The negative checks use the packaged actor readability method and wire builder. REQ-12 remains blocked. |
| `python3 scripts/render-platform-declaration.py --check` and `bash scripts/check-no-warning-override.sh` | Both exit 0. No declaration or warning-policy drift. |
| `python3 references/Hexalith.Builds/check.py` | Exit 0 on clean commit `945fa47b` after the initial uncommitted-input refusal. Zero build errors or warnings. Across 16 projects, 6,979 passed, one skipped, zero failed. See `committed-guard.log`. |
| `bash scripts/debug-parties-linux.sh --output json` | Exit 0 on retry with Memories `4907d090`. All 22 resources healthy, synthetic tenant setup passed and teardown completed. See launch follow-up below. |
| `git -c core.whitespace=cr-at-eol diff --check` | Exit 0 with repository CRLF files preserved. Checked the unchanged frozen intent, 23 finding rows and all 12 requirement rows. |

## Launch follow-up · 2026-12-27

The shell selected a Dapr home with runtime 1.19.1. The Linux launcher selected the isolated CLI 1.19.1 and runtime 1.19.3 for this process, clearing HXR012 without changing machine defaults. With Memories `410ac28a`, run `c6c636bc186cc0a28faaa13fe5e770b3` then stopped at HXP020. Platform v2.32.0 could not bind `memories/server/Authentication:BoundStreamRead:PrivateKey`.

With user approval, restored the reviewed Memories gitlink `4907d09008bf00454c1607e13d51dae6c450690f` from `86cb1bad`. Its existing `validated-advance` row in `.gitlink-signoff.tsv` covers this exact revision. This excludes the newer Memories hosting changes. No submodule contents, CI-owned files, frozen hosts or ticket source changed. Stories 8.7–8.9 remain parked.

Run `c4422589fa10b661706f50c6b7a59d0d` cleared HXP020. All 22 resources reported healthy before `tenants/create-synthetic-tenant` failed with HXR021. The runner confirmed complete cleanup. See `topology-pinned.json`.

Without further dependency or application changes, a fresh run `5a5faa9970a194e542b63378794b12de` reached `ready` in 269.911 seconds within the 600-second deadline. The runner recorded `tenants/create-synthetic-tenant` as `passed` and eight projects, eight sidecars and six containers as `Healthy`. The first run's task failure remains unexplained. The matching `dotnet tool run hexalith-module -- down --manifest module/hexalith.module-manifest.v2.json --run-id 5a5faa9970a194e542b63378794b12de --output json` exited 0 with HXI001. The run workspace and containers were gone after cleanup. Local evidence includes `topology-retry.json`, `tenant-task.json`, `healthy-resources.json` and `down.json`.

Startup checks do not prove post-shred command processing or projection delivery. F2, F3 and REQ-12 remain open. Keep automatic destruction disabled pending real EventStore proof and independent high-depth re-review.
