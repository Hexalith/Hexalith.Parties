---
id: 11
type: story
title: "Maintain protected current Human bindings without history custody"
okrs: []
invariants: []
context:
  - "_bmad-output/initiative-parties/handoff-current-human-binding-owners.md"
  - "docs/decisions/protected-current-human-bindings.md"
  - "docs/decisions/disabled-actor-revocation.md"
  - "_bmad-output/initiative-parties/EXT-PARTIES-IDENTITY-1-scope-approved-2026-12-27.md"
  - "_bmad-output/initiative-parties/EXT-PARTIES-IDENTITY-1-owner-response-2026-12-27.md"
  - "_bmad-output/initiative-parties/actor-history-retention-policy-v1/actor-history-retention-policy-v1.md"
after: [10]
refined: true
hitl: false
risk: high
---

# Maintain protected current Human bindings without history custody

## Description

Establish, replace and revoke one protected current Human binding. Reuse [Story 10’s two-tenant streams and restart checks](story-preserve-hexa-provisioning-receipt-result.md#review) with protected persistence in place of its plaintext fixture. [Story 12](story-separate-caller-and-approver-resolution.md) uses the authoritative state to verify callers and resolve approvers.

**Ready for development with synthetic data. New binding writes remain disabled in production.** Follow the [single implementation workflow](../initiative-parties/handoff-current-human-binding-owners.md) and report both outcomes [here](#delivery-decision).

## Requirements

- **REQ-01** WHEN a distinct authorized writer supplies verified operator provenance and matching tenant, Party revision, actor revision and binding version, Parties shall establish one current binding for an active, unrestricted, unerased Person and verified active actor.
- **REQ-02** IF authority, provenance, scope, revision, version or establishment eligibility fails, THEN Parties shall refuse the change without granting authority.
- **REQ-03** WHEN a valid rebind occurs at UTC instant T, Parties shall replace the predecessor with one eligible successor at the shared exclusive and inclusive boundary T.
- **REQ-04** WHEN an authorized writer revokes the exact current binding, Parties shall close it at the exclusive UTC boundary even if the actor was disabled first.
- **REQ-05** WHEN a transition commits, Parties shall advance the binding version exactly once.
- **REQ-06** WHEN an authorized delivery repeats the immutable transition intent, Parties shall return its original outcome without changing current state.
- **REQ-07** IF intent diverges or a competing write supersedes its preconditions, THEN Parties shall refuse the stale change without restoring a predecessor.
- **REQ-08** WHEN history custody and the retained reader are absent, Parties shall recover protected current state from the authoritative current stream across restart.
- **REQ-09** IF protection or replay cannot establish the exact state, THEN Parties shall fail closed without skipping legacy data.
- **REQ-10** IF qualified historical custody is absent, THEN `ResolveAtAsync` shall refuse attribution regardless of current state.

## Invariants & Boundaries

Keep the historical event, snapshot, retention, erasure and expired-key safeguards. No plaintext fallback, fabricated custody, historical backfill, new snapshot enablement or history rewrite. Preserve ordinary Party operations and operator verification. Disablement never authorizes a new grant. The next story checks immediate loss of read eligibility.

## Verification

| Requirements | Exercise | Observable result |
| --- | --- | --- |
| 01–05 | Establish A, rebind to B, revoke B. Check immediately before, at and after each boundary. Reverse disable and revoke order. | One active interval at most, with `[ValidFrom, ValidUntil)` semantics. One version step per success. No active successor after revoke. |
| 06 | Save each outcome. Retry with fresh authorization after restart, including an earlier intent after a later transition. | The original outcome matches exactly. No append, version change or restored authority. |
| 02, 07 | Race rebind against revoke. Change the actor, expected revision, binding version or immutable intent. | One race winner. Stale or divergent writes cannot restore a predecessor. |
| 02, 08 | Swap subjects, scopes, targets and proofs across two tenants before and after restart. Inspect both streams and read observations. | Each invalid request fails without a foreign read or mutation. |
| 08–10 | Inspect protected persisted bytes and replay with neither history service. Repeat with a legacy stream, unreadable protection and an unqualified action-time query. | Current-only recovery works. Legacy controls remain enforced. Unreadable state and unqualified history yield no attribution. |

Verify: Compare the last version and intervals before and after fresh service construction. Inspect stored events and any supported snapshots for clear actor material.

## References

- Contract — [_bmad-output/initiative-parties/EXT-PARTIES-IDENTITY-1-scope-approved-2026-12-27.md](../initiative-parties/EXT-PARTIES-IDENTITY-1-scope-approved-2026-12-27.md), Approved compatibility scenarios 3 and 7.
- Owner dependencies — [_bmad-output/initiative-parties/EXT-PARTIES-IDENTITY-1-owner-response-2026-12-27.md](../initiative-parties/EXT-PARTIES-IDENTITY-1-owner-response-2026-12-27.md), Owner inputs and delivery order.
- Historical safeguards — [Actor-history retention policy](../initiative-parties/actor-history-retention-policy-v1/actor-history-retention-policy-v1.md#lifetime-and-profile-erasure), lifetime, cleanup and restore.
- Deferred qualification — [Ordinary replay after retained-history expiry](../initiative-parties/deferred-work.md#dw-130-qualify-ordinary-replay-after-retained-history-expiry), DW-130 and DW-149.

## Notes

- Decision: 2026-12-27 — The project owner approved this story in the [delivery plan](../initiative-parties/EXT-PARTIES-IDENTITY-1-owner-response-2026-12-27.md#decision-record). The [31 December decision](#delivery-decision) covers development.
- Unknown: Parties domain, Security, the key-service owner, EventStore and Parties release must confirm current protection, validity, replay, erasure and rollback.
- Unknown: Platform identity, Parties, Tenants and EventStore must agree on disabled-target revocation, receipt-only authorization and ordering authority changes against commit.
- High risk because replay could revive a revoked actor. Also verify that an interrupted transition cannot expose a half-applied rebind.

### Delivery decision

On 2026-12-31 the project owner directed adoption of the single-maintainer workflow. This supersedes the 27 December requirement for separate owner replies before development. Use the existing v1.4.0 proposals as the engineering baseline. Resolve technical gaps with code and tests in the owning repositories. One decision can cover multiple roles held by the maintainer. Record any material change to the approved behavior here.

| Outcome | Current evidence | Completion criteria |
| --- | --- | --- |
| Implementation complete | **The project owner approved the synthetic development implementation on 2026-12-31.** [Verification and review](story-maintain-current-human-bindings-result.md) cover REQ-01–10, P-1–P-6 and R-1–R-7. The 64-case cross-repository verifier passed with separate keys and a process-local commit fence. Story 12 owns the two reader integrations. | Implement REQ-01–10. Pass the development exercises for [P-1–P-6](../../docs/decisions/protected-current-human-bindings.md#confirmation) and [R-1–R-7](../../docs/decisions/disabled-actor-revocation.md#confirmation) with protected synthetic persistence, including failure and race cases. Review the changes, run regression checks and link the results here. Identify every simulated boundary. |
| Production ready | **Blocked.** Issuance and writes remain disabled. No provider or compatible released reader has qualified. See [simulated boundaries and production hold](story-maintain-current-human-bindings-result.md#simulations-and-production-hold). | Qualify the actual provider, deployed replicas, erasure, persistence, authority ordering and compatible readers against the same cases. Resolve both technical proposals and record the exact release set, dated decisions and separate production authorization here before enabling issuance or writes. |

Use an explicitly injected development-only custody provider with synthetic principals and data. Its state must survive service replacement in the test. Keep it out of deployed registrations. Missing or unqualified custody must fail closed even with profile encryption off. No live run, external commitment or production activation follows from this decision.

### Local approvals

The project owner approved only the choices listed here on 2026-12-27. The review used the [protection proposal](../../docs/decisions/protected-current-human-bindings.md) and [revocation proposal](../../docs/decisions/disabled-actor-revocation.md), both v1.4.0. Their review bases identify the original story and source revisions. Both records remain proposed pending owner agreements. The replacement stays **Uncommitted**. The [delivery decision](#delivery-decision) supersedes the original start conditions.

- Decision: 2026-12-27 — **Term.** Each current grant lasts 90 × 24 hours from its UTC start, independently of the 365-day historical retention period.
- Decision: 2026-12-27 — **Renewal and gaps.** Explicitly authorize a rebind even for the same actor. Commit before expiry and start the new term at the approved UTC boundary. After expiry or revocation require a fresh establishment against the latest Party head and binding version. Preserve gaps and version continuity. No automatic renewal.
- Decision: 2026-12-27 — **Protection.** Append a single versioned event on the existing Party stream per transition. Separate each grant’s key from the key for minimal actor-free receipts retained until irreversible erasure. Protect both even with profile encryption off. Require independent retirement of the closed grant’s key. After restart the successor and original receipt must survive without recovering the former actor.
- Decision: 2026-12-27 — **Erasure.** Deny use and receipt recovery from the request onward. Permit cancellation before destruction only with fresh checks and no extension. Require proof of destruction of all current actor, receipt and comparison keys and derived copies before completion. Uncertain deletion stays pending. Preserve profile and historical safeguards.
- Decision: 2026-12-27 — **Compatibility.** Allow new-format writes only after complete replay on streams without legacy bindings. Preserve the legacy path without the new cleanup exception. Refuse mixed-stream binding writes and incomplete replay. Qualify readers first. After a new event, stop writes and retain a compatible reader for recovery if rollback is needed. No migration or new snapshots.
- Decision: 2026-12-27 — **Disabled-target revocation.** Extend the existing protected revoke. Require a distinct authorized writer with cleanup permission and an independently verified active operator. Close only the exact live binding at a freshly verified disabled revision newer than the grant. Preserve the original grant revision and Party restrictions. Deny use immediately, even while operator-driven cleanup waits. No reactivation or worker.
- Decision: 2026-12-27 — **Registry revisions.** Both caller and approver eligibility require an active actor at exactly the grant revision. Reactivation and alias-only changes require a fresh grant before use. An authorized active revoke may close the same live binding at the grant revision or a later verified active revision.
- Decision: 2026-12-27 — **Lost replies.** Use a signed receipt-only purpose on the same operation. Reauthorize the original writer and operator for the original permissions. Compare the logical ID and all original business fields separately from today’s status. Return only the original actor-free result, even after a registry change. A miss cannot write. Loss of authority denies recovery.
- Decision: 2026-12-27 — **Timing.** Require an operator-approved UTC boundary within the request no later than proof issuance. Commit before the earliest proof expires. Rebind and revoke strictly inside the predecessor interval while it remains live at commit. Refuse backdating, future boundaries and clock rollback. Preserve the original instant on receipt recovery.
- Decision: 2026-12-27 — **Commit ordering.** Keep writes off until the owners demonstrate ordering with a paused write. An earlier authority change invalidates the write. A prior commit stands and later disablement bars use immediately. A final remote read alone is insufficient. The owners choose the mechanism.
- Decision: 2026-12-27 — **Acceptance cases.** Use [P-1 through P-6](../../docs/decisions/protected-current-human-bindings.md#confirmation) and [R-1 through R-7](../../docs/decisions/disabled-actor-revocation.md#confirmation) as local review criteria. Reuse Story 10’s two tenants with protected persistence. Story 12 verifies the caller and approver reads. Development results are linked above. Owner agreement and installed qualification remain outstanding.

### Engineering scope

Resolve these two questions in one implementation and verification pass. Keep unresolved deployed guarantees visible in the production row above.

**1. Current protection and validity (REQ-01, 03, 06, 08–10).** Today, all three binding writes require historical custody. Its expiry sets the end of each new binding. Define and test a versioned current format and key lifecycle with EventStore for events, retry outcomes and any supported snapshots. Require protection even when ordinary profile encryption is off. Specify erasure, key loss and restore behavior. Confirm the locally approved term and renewal rule. Preserve the original exclusive expiry and destruction rules for retained history.

Agree on replay and rollback for each stream type. Prove a current-only stream recovers without either history service. For legacy and mixed streams, require complete authorized replay or refuse the transition. Exercise ordinary Party and erasure commands, missing or expired keys and restart. Identify the last compatible reader. If an older release cannot read a new event, stop writes and retain a compatible reader for recovery. Never skip or rewrite earlier events. Keep historical attribution closed without qualified custody.

**2. Revocation after disablement (REQ-02, 04–07).** Platform and Parties currently require an active target even for revocation. In Platform, admit a verified disabled target only for the existing protected revoke operation. Retain the distinct authorized writer, independent verification of the active operator through Tenants and existing Party restrictions. Bind fresh registry status and revision to the exact stable actor, tenant, Party ID, Party revision, binding version, operation, UTC boundary, immutable intent and payload. Recheck admission after asynchronous work. Missing or stale evidence cannot establish disablement. Establish and rebind still require an active target.

Use a grant at registry revision `r` followed by disablement at `r+1`. Revoke against the verified disabled revision while preserving the original grant revision. Reverse the order, lose the acknowledgement and retry after restart with fresh authorization. Confirm the signed receipt-only purpose across a registry change without permitting a new write. Check one version advance, no successor, no foreign access and refusal of stale proof after reactivation or a competing rebind. Eligibility ends immediately on disablement even while cleanup waits. Story 12 verifies both reads.

### Cross-repository checks

Use these checks to locate the relevant code and tests. The observations below describe the December review baseline. Recheck the selected revisions during implementation. Record results once under [Delivery decision](#delivery-decision).

The review compared the drafts’ pinned sources with the [Builds versions](../../references/Hexalith.Builds/Props/Directory.Packages.props). Cached package metadata identifies EventStore 8.0.0 (`2ecaf16c`, while the direct reference is 7.3.0) and Tenants.Server 8.2.6 (`f7c7b7e6`). The Platform identity checks at `504e7ebf` also match `0765fc3d`. These are comparison inputs only.

#### Platform identity

The [registry](../../references/Hexalith.Platform/src/Hexalith.Platform.Identity/PlatformActorRegistry.cs) returns disabled entries by stable ID. [Gateway admission](../../references/Hexalith.Platform/src/Hexalith.Platform.Identity/PlatformIdentityGatewayAdmission.cs) already checks the writer, tenant, roles, payload and separate operator proof, but rejects inactive targets for every write. Allow a disabled mutation target only for the exact resolved revoke type. A false active flag without a matching registry entry proves nothing. Confirm cleanup permission, authenticated subject mapping to the active operator, explicit target status and positive revision. Bind the purpose and fresh evidence with EventStore. Reuse the command’s existing revisions, version, time and intent.

**Acceptance** · R-1, R-5 through R-7. Close A at the verified disabled revision once. Refuse missing targets, a different actor, stale revision, wrong purpose, missing permission and disabled grants. Swapped proofs in two tenants produce no foreign Party access.

#### Tenants

Reuse `system/tenants/{tenantId}` and `system/global-administrators/global-administrators` and their contiguous replay checks. Existing [owner](../../references/Hexalith.Tenants/src/Hexalith.Tenants/Queries/Handlers/TenantOwnerAuthorityQueryHandler.cs) and [read](../../references/Hexalith.Tenants/src/Hexalith.Tenants/Queries/Handlers/TenantReadAuthorityQueryHandler.cs) queries restrict callers and purposes. The [administrator check](../../references/Hexalith.Tenants/src/Hexalith.Tenants/Authorization/TenantsGlobalAdministratorAuthority.cs) returns a Boolean and caches the verified set within a request. Identify a supported internal path, extending it only if needed, to recheck the writer’s current tenant access and role and the mapped operator’s global authority independently. Bind each decision to its source, positive head, in-request UTC observation and expiry.

**Acceptance** · R-3, R-4, R-6 and R-7. Allow a Party-free administrator with a distinct permitted writer. Deny missing, gapped, regressed, expired or unavailable evidence. Deactivate the tenant or remove a role, membership or administrator after a cached success. A stale check cannot authorize a write or receipt release.

#### EventStore gateway

Keep the six protected operations and existing signed scope for tenant, domain, Party, operation, delivery ID, logical ID and payload digest. The reviewed evidence lacks a distinct receipt purpose. `AggregateActor` and `CommandsController` can return `ResultPayload` for writes and no-op retries. Internal `ReceiptOnly` reconciles command status and `WorkloadRetry` permits a successor. Agree a versioned signed purpose that enforces lookup without mutation before dispatch and cache access. Parties must consume and validate the original result its [Human client](../../src/Hexalith.Parties.Client/HttpPartiesIdentityClient.cs) currently discards.

**Acceptance** · R-2, R-3, R-6. Lose a reply, change registry status, restart and retry with fresh authority. Return only the original receipt. No append on lookup, miss or conflict. An acknowledgement without a result proves neither success nor absence. Reject old or substituted proofs.

#### EventStore persistence and Parties release

Reuse the Party stream and atomic save. Confirm exact positions, complete replay and sealed distribution. Operator attribution can travel in `UserId`, archives copy payload and extensions, and publication may unwrap storage protection. Keep identifying metadata protected or use opaque references. Exclude reusable proofs from durable copies. Name the last tested compatible reader before enabling writes.

**Acceptance** · P-1, P-3 through P-6. Inspect storage, archives, results, logs, dead letters and delivery with profile encryption on and off. No clear actor or operator IDs, reusable proofs or replayable intent. Restart without history services. Refuse incomplete replay, unsupported snapshots and an incompatible downgrade.

#### Parties domain, Security and key-service owner

Confirm the term, transition boundaries, receipt retention, replay and erasure rules. Confirm that replay can verify closed intervals without decrypting a retired actor. The [key backend](../../src/Hexalith.Parties.Contracts/Security/IKeyStorageBackend.cs) can delete one path, but the profile service can reuse keys or delete all versions. Platform’s reviewed [custody actor](../../references/Hexalith.Platform/src/Hexalith.Platform.Custody/CustodyKeyLifecycleActor.cs) accepts only export and interaction keys. Identify a supported way to retire a single grant and prove destruction across copies and restores.

**Acceptance** · P-1 through P-6. Retire A, restart, recover B and A’s original receipt without opening A. A losing attempt cannot retire the winner. Uncertain destruction remains pending. Reject an old backup and preserve ordinary profile and historical safeguards.

#### Joint ordering check (R-4)

Platform, Tenants and EventStore should identify where current authority and the conditional Party append are ordered. EventStore 8’s `CompareCompleteCommandSourceAsync` covers an enrolled stream and its authorization epoch. It does not demonstrate ordering against independent registry or membership changes. Pause immediately before save. If reactivation, disablement of a grant target or removal of authority wins first, no binding transition commits. If the write wins first, its receipt stands and later disablement bars use immediately. Race two writes at the same head and require one winner. Repeat authority changes before receipt release. Agree the observable guarantee before prescribing infrastructure.
