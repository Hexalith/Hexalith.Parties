---
title: "Protect current Human bindings independently of retained history"
template: decision-record
version: 1.4.0
status: draft
decision_status: proposed
created: "2026-12-27"
updated: "2026-12-31"
review_basis:
  parties: 7519b32909df2a9a9a5ad1281139d0866008f888
  story_worktree_sha256: 4282f4f39799943371f7aaf6168c72f36c2ac9a27de1dd0b5710e8862ccd32eb
  platform: 504e7ebf429db1c8c3ef6599db01f528dcb1c13d
  eventstore: 1885c4e842523c390e8601175673470e316ffc6f
  tenants: bb8d3feccfb4086af5202a77cd744b0f7edb2065
sources:
  - _bmad-output/backlog/story-maintain-current-human-bindings.md
  - _bmad-output/backlog/story-preserve-hexa-provisioning-receipt-result.md
  - _bmad-output/initiative-parties/EXT-PARTIES-IDENTITY-1-scope-approved-2026-12-27.md
  - _bmad-output/initiative-parties/EXT-PARTIES-IDENTITY-1-owner-response-2026-12-27.md
  - _bmad-output/initiative-parties/actor-history-retention-policy-v1/actor-history-retention-policy-v1.md
  - _bmad-output/initiative-parties/deferred-work.md
  - src/Hexalith.Parties/Domain/PartyAggregate.Identity.cs
  - src/Hexalith.Parties/Domain/PartyDomainProcessor.cs
  - src/Hexalith.Parties.Contracts/State/PartyState.cs
  - src/Hexalith.Parties/Queries/PartyIdentityQueryService.cs
  - src/Hexalith.Parties.Security/PartyPayloadProtectionService.cs
  - src/Hexalith.Parties.Security/PartyKeyManagementService.cs
  - src/Hexalith.Parties.Contracts/Security/IKeyStorageBackend.cs
  - src/Hexalith.Parties.Security/EventStorePartyPayloadProtectionAdapter.cs
  - src/Hexalith.Parties/Queries/PartyIdentitySourceFold.cs
  - references/Hexalith.EventStore/src/Hexalith.EventStore.Server/Security/RetainedIdentityHistorySourceReader.cs
---

# Protect current Human bindings independently of retained history

## Status

**Proposed · 27 December 2026 · Joint acceptance pending.** The [local approvals](../../_bmad-output/backlog/story-maintain-current-human-bindings.md#local-approvals) cover 90-day grants, explicit renewal, separate actor and receipt keys in one event, erasure and compatibility limits.

**Development may proceed with synthetic data.** The [31 December delivery decision](../../_bmad-output/backlog/story-maintain-current-human-bindings.md#delivery-decision) supersedes the earlier start conditions. The technical proposal and cases are unchanged. Production issuance and writes remain disabled pending qualification and separate authorization. The replacement remains **Uncommitted**.

## Context

**Approved.** Branch B scenarios 3 and 7 require one protected current Human binding per tenant and Party, exact authorized retries and recovery without history custody or a retained reader. Story 11 requires complete replay or refusal. Unqualified action-time lookup must never return attribution. These rules cover REQ-01, REQ-03 and REQ-05 through REQ-10.

**Today.** The [processor](../../src/Hexalith.Parties/Domain/PartyDomainProcessor.cs) requires history policy and custody before Human writes. The [aggregate](../../src/Hexalith.Parties/Domain/PartyAggregate.Identity.cs) uses custody expiry for validity. [State](../../src/Hexalith.Parties.Contracts/State/PartyState.cs) keeps prior bindings and original results. The [source fold](../../src/Hexalith.Parties/Queries/PartyIdentitySourceFold.cs) requires custody evidence. The [protection service](../../src/Hexalith.Parties.Security/PartyPayloadProtectionService.cs) handles history before the profile encryption switch. Making custody optional on those types would break their protection contract.

**Existing historical policy.** Keep `party-actor-retention-v1`, purpose `party-actor-history-v1`, and the [configured](../../src/Hexalith.Parties/appsettings.json) exclusive expiry of each retained unit at its original effective instant plus 365 fixed days. No close, successor, erasure, restore, retry or configuration change extends it. Deny release at expiry even during cleanup. Require independent, irreversible destruction across events, snapshots, derivatives, caches, replicas and covered backups or exports. Unknown acknowledgements stay pending. Restore checks fresh lifecycle evidence before decryption. Production history remains unqualified and deferred to RQ-R2.

## Decision drivers

Recover the exact current version without retaining a second actor directory. Preserve ordinary Party replay and erasure. Prevent an old backup, retry or reader from restoring authority.

## Options considered

The deciding case is a lost reply. Parties replaces A with B, restarts, then receives the original authorized request to establish A. Can it confirm what happened without making A current or disclosing A through historical lookup?

| Option | How it works | Advantages | Disadvantages and verdict |
| --- | --- | --- | --- |
| Keep historical custody | Continue writing retained events. Replay the original actors and outcomes through custody. | Preserves readers, policy and attribution on qualified legacy installations. | The first Human write fails without custody. Expiry can also block replay. Keep this only for legacy data. |
| One current key per Party | Encrypt all new binding events and results under one dedicated Party key. Replay every transition and select the last live version. Destroy the key at erasure. | Fewest key operations. Straightforward retries and rotation. Independent of profile encryption. | While B is current the same key can still open A, potentially for years. Losing it also loses every receipt. Consider only if Security explicitly accepts that retention. |
| Separate actor and receipt in one event **(recommended)** | Give each grant its own data key. Keep a protected receipt under a separate Party key. Replay authenticated versions and boundaries first, then open the live grant only when needed. | One conditional append replaces A with B. A’s key can retire while its receipt remains usable. No second source of truth. | Adds one key per grant, cleanup after closure, and a reader that can verify closed events without opening them. Requires independent key retirement. |
| Separate binding stream | Keep a second EventStore stream for each tenant and Party. Check the Party stream for restrictions and erasure before changing the binding stream. | Profile replay stays independent of binding keys. The binding reader can evolve separately. | The Party can enter erasure between that check and the binding append. Both heads would have to participate in the write. It also leaves the key and receipt problem unsolved. Defer. |

## Decision

**The project owner approved one versioned, sealed event per transition on the existing Party stream.** The technical details below await joint agreement.

### Worked example

Suppose an eligible Person starts at Party stream position 40 and binding version 0. All times are UTC. Each action requires fresh authority.

| Action | Party position / binding version | What a fresh process must recover |
| --- | --- | --- |
| Establish A on day 0 | 41 / 1 | A has a planned end on day 90. The original receipt reports version 1 and that planned end. |
| Ordinary profile edit on day 10 | 42 / 1 | Same grant. A writer expecting Party position 41 must refresh its view. |
| Replace A with B on day 30 at noon | 43 / 2 | One event closes A and starts B at noon. B expires on day 120 at noon. Retire A’s key once commit is known. |
| Lose the reply, restart and retry the replacement | 43 / 2 | Return the position 43 receipt. No new key, event or extension. |
| Revoke B on day 50 | 44 / 3 | No live actor. Retire B’s key. A’s key stays retired. |
| Retry the original establishment of A | 44 / 3 | Return the unchanged position 41 receipt, including its original planned end. A remains closed. A current lookup finds nobody and an unqualified historical lookup refuses. |

A retry answers “Did my write commit?” Only a fresh eligibility check answers “Can this actor act now?” Keeping those answers separate makes key retirement possible.

### Validity and renewal

Use a distinct current policy and purpose, provisionally `party-actor-current-v1`. Give current events a distinct type and explicit format version. Never emit `IIdentityHistoryEvent` or synthesize custody for them. Record the policy and exact UTC endpoints in the event. For a grant, set `ValidUntil = ValidFrom + 90 × 24 hours` and use the half-open UTC interval `[ValidFrom, ValidUntil)`.

**Why 90 days?** At steady state, 100 continuously bound people would need roughly 400 explicit renewals per year. A 30-day term roughly triples that workload. A 180-day term roughly halves it but leaves an overlooked grant valid twice as long. Choose the term based on the review workload the owner can sustain. Every option still requires immediate disablement checks. The historical 365-day period sets no current lifetime.

1. For a new write, require an operator-approved UTC boundary T at or after Party creation. Enforce `trusted operator request start ≤ T ≤ gateway proof issue ≤ commit < earliest proof expiry`. The change becomes visible only at commit. Refuse T before the last transition, future T or arithmetic overflow. For receipt recovery, reauthorize the delivery without moving or retesting the original T against the new window. Use checked version arithmetic and a trusted clock. Refuse on clock rollback or a changed policy during admission.
2. The first establish command expects version 0 and produces version 1. For a live interval, require `ValidFrom < T < ValidUntil` and a still-live predecessor at commit. A rebind closes the predecessor at T and opens the successor at T in one event. Renewal is an explicit rebind, even for the same actor. Require fresh grant authorization and a new opaque logical ID. [Revocation](disabled-actor-revocation.md) closes at T without a successor.
3. At expiry, deny immediately. Expiry itself appends nothing. After expiry or revoke, require a fresh establishment against the last version and head, with T at or after the last end. Never reset the version or fill the gap. This locally approved change extends today’s first-establish rule and still needs domain agreement. Each successful command advances the binding version once. A retry or key rotation never renews a grant.

### What the stream and keys must preserve

Keep the logical event sealed even when EventStore removes transport or storage protection. Use the existing SDK and an approved key management service through platform abstractions. Require authenticated encryption with fresh nonces and purpose-separated keys, even when profile encryption is off. No local development key backend in production.

| Part of the same event | Protected contents and lifetime |
| --- | --- |
| Replay facts | Authenticate the exact tenant, domain, Party, event kind and format, policy, expected head and resulting position, old and new versions, boundaries, and digests of the sealed parts. Keep this actor-free record verifiable for the stream lifetime. It cannot grant access. |
| Current actor | Encrypt the stable actor ID, grant revision and minimal opaque provenance under a fresh per-grant data key. Bind the ciphertext to the replay facts and opaque key reference. Open only the sole live version after full replay, including for authorized cleanup. Deny access at close or expiry. Retire the key and all actor-bearing copies, including archived commands and backups. Retry until destruction is confirmed. A revoke stores no successor or second copy of the actor. |
| Retry record | Separately encrypt a system-issued opaque logical ID, a purpose-bound keyed digest of intent, operation, committed position, resulting version, boundaries and outcome. Preserve grant revision and any revocation status and revision here for verification after actor-key retirement. Keep the comparison key and receipt key scoped to tenant and Party until irreversible erasure. Return only the original outcome, position, version, operation, boundaries and logical ID. Never expose the digest, revisions, proofs or actor. Treat comparison material as sensitive. |

Authenticate the common fields as associated data, then authenticate the completed record including both ciphertext digests. Check the actual position against expected head plus one. For retries, compute the same keyed digest over the resubmitted intent and compare it with the protected value. This verifies the supplied actor without storing a readable previous actor in the receipt. The new receipt is the original write result from the first success. It provides no current or historical evidence. Keep legacy result semantics separate. The [client](../../src/Hexalith.Parties.Client/HttpPartiesIdentityClient.cs) currently discards Human command results. Parties and EventStore must agree how to deliver and verify the original result.

### What happens if a write fails

The [Party key service](../../src/Hexalith.Parties.Security/PartyKeyManagementService.cs) can return an existing Party key on creation and delete all Party versions on erasure. Neither operation safely retires just A while preserving B, receipts and the profile. Reuse the [key backend](../../src/Hexalith.Parties.Contracts/Security/IKeyStorageBackend.cs) where its owner can guarantee separate purposes and retirement by exact key reference.

| Point of failure | Safe action |
| --- | --- |
| Before the append | Stage B’s key durably only after admission. If protection fails, leave A and its key intact. A staged key gives no authority. |
| Conditional append loses | Read the winning head. Retire only the losing attempt’s unused key. Concurrent attempts must never share a staged key merely because they expect the same next version. |
| Commit outcome unknown | Reconcile the logical ID, receipt and exact key reference with the authoritative stream before deleting anything. If the head is unavailable, deny access and retry reconciliation. |
| Commit wins, cleanup fails | The committed version immediately excludes A. Keep destruction pending and retry it against the exact former key. On restart never open A while waiting for cleanup. |

Rotate wrapping keys by rewrapping live keys under versioned references outside immutable events. Verify readback before retirement. Preserve verification material for replay and invalidate cached keys across replicas on retirement. Never create a missing replay key. On compromise, revoke use, isolate affected streams and require verified recovery or a fresh authorized grant where exact replay permits it. Never reactivate a destroyed key.

### Replay, erasure and rollback

| Stream or failure | Required treatment |
| --- | --- |
| Existing Party without bindings | Preserve profile, Organization and provisioning behavior. Allow the first protected transition after complete replay. No history dependency |
| Current-only | Verify a contiguous authoritative stream through the fresh head and every sealed record before opening the one live actor. Check versions, bounds, uniqueness, policy and original receipts. Require authenticated closure or expiry and fresh lifecycle evidence before treating an actor part as retired. For ordinary commands verify structure without releasing actor data. Current expiry never authorizes skipping an event |
| Legacy history | Keep original event types, `json+identity-history-v1`, policy, custody, positions and typed snapshot checks. Require complete authorized replay. Keep the existing custody path and refuse new-format writes, including disabled-target cleanup. Deny eligibility immediately on disablement. Migrating these bindings needs a separate owner decision |
| Mixed | Never create a mixture, relabel history or backfill. For an encountered mixture require full validation of both formats and one consistent timeline or refuse. Keep binding writes disabled. The [retained reader](../../references/Hexalith.EventStore/src/Hexalith.EventStore.Server/Security/RetainedIdentityHistorySourceReader.cs) checks formats before exclusions. Do not silently exclude new events or truncate a historical interval |
| Missing key, invalid tag, gap, stale head, unknown format or unavailable lifecycle | Refuse the affected transition, evidence and any replay that cannot prove exact state. Preserve bytes. Never manufacture an empty stream or use a projection. Restore only against independently durable head, key and destruction records |
| Snapshots | Enable none. Reject capture of new binding state unless independently qualified. Reject unsupported snapshots as authority. Recover from the complete stream only if independently available. Keep [existing snapshot guards](../../src/Hexalith.Parties.Security/EventStorePartyPayloadProtectionAdapter.cs) and never use a prefix to hide history |

At erasure request, deny eligibility and receipt release immediately. While pending, preserve cancellation and profile safeguards. Cancellation before destruction requires fresh eligibility checks and cannot extend validity. At irreversible erasure destroy all current actor, receipt and comparison keys and derived copies. Do not destroy separately governed retained history early. Require exact, independently durable destruction evidence for every version before declaring completion. Retry uncertain cleanup idempotently. Keep only authenticated actor-free replay facts and opaque destruction evidence for ordinary erasure progress. Missing keys alone never prove destruction. Preserve the existing protected-profile prerequisite for `BeginPartyErasure` and its separate [profile certificate rules](../gdpr-key-rotation-and-shredding.md). Current protection cannot satisfy a missing profile guard.

Keep `ResolveAtAsync` closed without qualified historical policy, admission, custody, reader and complete historical evidence. Never derive attribution from current events or receipts. The [expired-history certificate](../../references/Hexalith.EventStore/src/Hexalith.EventStore.Contracts/Security/IExpiredIdentityHistoryCustody.cs) serves the retained reader only. Whether ordinary replay can proceed after historical expiry remains unresolved under DW-130 and DW-149. Preserve refusal where replay fails, including for profile and erasure commands.

## Consequences

### Final recommendation

**Keep the Party stream and separate the two key lifetimes.** Use the existing three operations, one event per successful transition and the receipt in that event. Rebuild receipt lookup from the stream on restart. Start without a receipt database, second aggregate, renewal scheduler or new snapshots. The cost is replay work proportional to the number of transitions and durable cleanup for retired keys.

The deciding test comes immediately after replacement, before revoking B. Destroy A’s key and restart. B must still work, A’s exact retry must return its original result, and neither operation may recover A’s identity from storage. If the key service cannot do this, keep writes disabled and return the retention trade-off to Security. Do not silently switch to a shared key.

### Release and owner agreements

**Deployment order.** Qualify readers first across command, query, ordinary replay, erasure and distribution. Pin the last tested reader that understands every encountered format and key version before enabling writes. The source revisions are comparison inputs only. The direct EventStore source is v7.3.0 while the [Builds catalog](../../references/Hexalith.Builds/Props/Directory.Packages.props) selects 8.0.0. Neither qualifies a rollback reader. Before the first new append, roll back only after verifying no new records exist. Afterwards stop new writes, drain attempts, retain that reader and key access, and recover forward. Never deploy a legacy-only reader over new records or restore an older head.

| Approval needed | Decision to record |
| --- | --- |
| Parties domain | Confirm the locally approved term, renewal, gaps, receipt semantics, compatibility limits and protection cases |
| Parties Security and key-service owner | Key separation, receipt retention, protection of provenance, retirement, restore and erasure evidence. Confirm actor-free facts suffice for ordinary replay |
| EventStore and Parties release owners | Exact format and position checks, conditional append, protected results, all persisted and distributed copies, snapshot refusal and tested rollback reader |

The [gateway](../../references/Hexalith.EventStore/src/Hexalith.EventStore/Controllers/CommandsController.cs) can place the operator in `UserId`. The [persister](../../references/Hexalith.EventStore/src/Hexalith.EventStore.Server/Events/EventPersister.cs) copies it outside the payload. [Archives](../../references/Hexalith.EventStore/src/Hexalith.EventStore.Server/Commands/ArchivedCommandExtensions.cs) can copy commands and proofs. The [publisher](../../references/Hexalith.EventStore/src/Hexalith.EventStore.Server/Events/EventPublisher.cs) can publish unprotected logical bytes. Require protected attribution or an opaque reference and remove reusable proofs from durable copies. Exclude actor and operator IDs, intent and payloads from telemetry. If any path cannot comply, keep writes off.

## Confirmation

The project owner approved P-1 through P-6 locally on 2026-12-27. Use synthetic principals, a controllable clock, deterministic pauses and independent stream and access inspection. Link test results and outstanding production evidence in the [story](../../_bmad-output/backlog/story-maintain-current-human-bindings.md#delivery-decision). No execution or installed qualification is claimed here.

| Case | Exercise and pass condition |
| --- | --- |
| **P-1 · Restart** | Reuse the [two-tenant fixture](../../tests/Hexalith.Parties.IntegrationTests/Identity/SyntheticPartyStreams.cs) with protected persistence and neither history service. Establish A, rebind B, revoke B. Reconstruct services after each. Assert versions 1, 2, 3, identical intervals and receipts, at most one live actor and final absence. Retry each with fresh authority and zero appends |
| **P-2 · Time** | Probe one tick before, at and after each boundary. Renew just before day 90, then let a grant lapse. Prove there is no overlap or automatic extension. Establish again after a gap and check the next version and unchanged gap. Reject a renewal admitted before expiry but committed at or after expiry. Reject backdating, overflow, clock rollback and stale renewal |
| **P-3 · Copies** | Toggle profile encryption. Inspect raw records, decoded extensions, rejections, archives, results, publication, dead letters, snapshots, caches and logs. Find no clear actor, operator, proof or replayable intent. Swap tenants, positions, keys and ciphertext. Refuse without foreign reads or changes |
| **P-4 · Faults** | A failed append leaves the prior version intact. Race two replacements. Retire only the losing staged key and the closed predecessor’s key. Restart and verify the winning actor and both committed receipts. Lost acknowledgement or successful rotation must recover the exact committed outcome. After actor-key retirement verify grant and revoke revisions without actor access. Refuse a missing live key, corrupt receipt or pre-revoke restore. No partial rebind, regenerated key or resurrected predecessor |
| **P-5 · Erasure** | Run ordinary profile and erasure commands before and after renewal, expiry, cancellation and restart. Test profile protection off, unknown deletion acknowledgement and confirmed destruction. Preserve profile guards, deny pending access, require exact proof for terminal replay and reject old key restores |
| **P-6 · Compatibility** | Replay legacy and mixed streams with readable, missing and expired custody, including [snapshot cases](../../tests/Hexalith.Parties.Security.Tests/IdentityHistoryProtectionTests.cs). Require ordinary replay for a readable legacy stream. Refuse new-format conversion, disabled-target cleanup and incomplete replay. Check the original 365-day cutoff, cleanup retries and [ordinary replay refusal](../../tests/Hexalith.Parties.IntegrationTests/Identity/PartyIdentityPersistedVerifierTests.cs). Unqualified historical lookup returns no evidence. Verify downgrade before the first append and block the legacy reader afterwards |

## Links

The [architecture guide](../architecture.md) describes the ownership boundary. [OWASP key management guidance](https://cheatsheetseries.owasp.org/cheatsheets/Cryptographic_Storage_Cheat_Sheet.html) informs the proposed key separation. The internal scope approval covers behavior only. Neither this proposal nor a local test changes external commitments or authorizes a live run.
