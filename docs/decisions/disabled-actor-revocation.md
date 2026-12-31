---
title: "Revoke an exact Human binding after actor disablement"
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
  - _bmad-output/backlog/story-separate-caller-and-approver-resolution.md
  - src/Hexalith.Parties/Authorization/PartyIdentityAuthority.cs
  - references/Hexalith.Platform/src/Hexalith.Platform.Identity/PlatformIdentityGatewayAdmission.cs
  - references/Hexalith.Platform/src/Hexalith.Platform.Identity/PlatformOperatorProvenanceVerifier.cs
  - references/Hexalith.Tenants/src/Hexalith.Tenants/Authorization/TenantsGlobalAdministratorAuthority.cs
  - references/Hexalith.EventStore/src/Hexalith.EventStore.Contracts/Security/IdentityOperationCatalog.cs
  - references/Hexalith.EventStore/src/Hexalith.EventStore.Server/Identity/ActorRegistryTransitions.cs
---

# Revoke an exact Human binding after actor disablement

## Status

**Proposed · 27 December 2026 · Joint acceptance pending.** The [local approvals](../../_bmad-output/backlog/story-maintain-current-human-bindings.md#local-approvals) include operator-driven cleanup through the existing revoke command, exact registry revision for use, receipt-only recovery and commit ordering. Keep writes off until the owners can order authority changes and Party commits reliably.

**Development may proceed with synthetic data.** The [31 December delivery decision](../../_bmad-output/backlog/story-maintain-current-human-bindings.md#delivery-decision) supersedes the earlier start conditions. The technical proposal and cases are unchanged. Production issuance and writes remain disabled pending qualification and separate authorization. The replacement remains **Uncommitted**.

## Context

**Approved.** Branch B scenario 3 requires a distinct authorized writer and independently verified operator. A disabled actor immediately loses eligibility, even before cleanup. An authorized writer must be able to revoke the binding before or after the actor is disabled. Only an eligible Person and verified active actor can receive a grant. Scenarios 4, 5 and 7 also require fresh, isolated reads. Story 11 covers REQ-01 through REQ-07. Story 12 verifies caller and approver reads separately.

**Today.** The [Platform gateway](../../references/Hexalith.Platform/src/Hexalith.Platform.Identity/PlatformIdentityGatewayAdmission.cs) checks workload, tenant, roles and operator proof but requires an active target for every binding write. Parties [uses the same grant predicate for revoke](../../src/Hexalith.Parties/Domain/PartyAggregate.Identity.cs). [Proof verification](../../src/Hexalith.Parties/Authorization/PartyIdentityAuthority.cs) rechecks signed input without rereading the registry. A one-minute Platform proof can still be within its lifetime after disablement.

The [registry](../../references/Hexalith.EventStore/src/Hexalith.EventStore.Server/Identity/ActorRegistryTransitions.cs) increments revisions for alias changes too. A revision increase alone cannot establish disablement. The [current query](../../src/Hexalith.Parties/Queries/PartyIdentityQueryService.cs) accepts an active revision at least as new as the grant. After disablement and reactivation that comparison could qualify an old binding.

## Decision drivers

Separate permission to remove a binding from eligibility to use it. Keep authorization current through commit. Recover an acknowledged or lost result without reopening the write.

## Options considered

Suppose the registry disables A while Parties still holds a live binding. Every option must deny access immediately. The difference is who may close the interval and how the system prevents a delayed request from affecting a later binding.

| Option | How it works | Advantages | Disadvantages and verdict |
| --- | --- | --- | --- |
| Always revoke first | The operator closes the binding while the target is active, then disables the actor. | Works with the current active-target rule. Simple for planned departures. | Fails if disablement happens first or the revoke times out. Requiring reactivation for cleanup could restore access. Keep the sequence available, never require it. |
| Extend the existing protected revoke **(recommended)** | The writer submits the exact binding and current target revision. Platform verifies the operator independently and admits a disabled target only for closure. Parties checks the predecessor and appends once. | One command, one stream, one set of retry rules. Cleanup can wait safely while reads deny. | Requires fresh target evidence and a distinction between recovering a result and authorizing a write. Operators must resubmit stale requests after review. |
| Dedicated cleanup command and worker | A disable notification schedules work. The worker obtains separate writer authority and verified operator intent before issuing a narrowly scoped cleanup command. | Useful for large offboarding queues, repeated outages and tracking unfinished work. | Adds a protected operation, queue, retry ownership and handling for delayed or duplicate notifications. It still needs the same proof at commit. Revisit only if manual cleanup becomes a demonstrated bottleneck. |

## Decision

**The project owner approved requesting a disabled-target exception only for the existing protected `RevokeHumanActorBinding` command.** Parties would close exactly one matching live interval. The admission contract below awaits joint agreement.

### Worked example

In this independent example, actor A holds binding version 5 at Party stream position 40. Platform verified A at registry revision 17 when Parties granted the binding. The operator is a different, active person.

| Event | Decision | Party position / binding version |
| --- | --- | --- |
| Platform disables A at revision 18 | Caller and approver checks deny immediately. A registry change does not append a Party event. | 40 / 5 |
| Writer presents a revoke prepared at revision 17 | The gateway refuses before Party dispatch, even if its signature and expiry still check out. | 40 / 5 |
| Writer obtains fresh authority for A at 18, position 40, version 5 | Verify the operator and the exact predecessor. Close at T, retain 17 as the grant revision and 18 as the revoke observation. | 41 / 6 |
| Reply is lost. A reactivates at 19 and the service restarts | A fresh receipt-only request compares the original intent at 18 and returns the position 41 receipt. No new write. A has no live binding. | 41 / 6 |

**Change the order.** If reactivation at 19 wins before the append, the revision 18 request must fail. A receipt-only retry finds no committed result and cannot close anything. The old grant at 17 remains ineligible. An operator can authorize a fresh active revoke at 19 or a new grant under separate permissions.

**Change the binding.** If a rebind to B wins first, the delayed revoke of A must fail even if A is still disabled. Never refresh the Party version automatically and revoke whoever is current.

### Authority for every delivery

1. **Writer.** Authenticate one allowlisted workload for the exact tenant, Party and operation. Check the permission for the requested operation. For revoke, require explicit revoke permission and additional authority for disabled-target cleanup. Check tenant access and operation-specific role authorization against current Tenants authority for `system/tenants/{tenantId}`. Provisioning, reading, a caller token, a role alone or a registry event confers no write permission.
2. **Operator.** Independently verify the [operator intent](../../references/Hexalith.Platform/src/Hexalith.Platform.Identity/PlatformOperatorProvenanceVerifier.cs) with its separate issuer, key and `identity-operator` purpose. Verify the exact operation and canonical intent with only `operatorProof` removed. Use the logical ID as the operator proof message ID. Bind the authenticated human subject to the proven stable operator and verify the operator is active at the exact current revision. Require Tenants to verify Platform Operator status from `system/global-administrators/global-administrators`. Keep administrators independent of Party membership. Neither the writer nor a disabled target can stand in for the active operator.
3. **Target.** Read the exact stable actor ID from the [authoritative registry](../../references/Hexalith.Platform/src/Hexalith.Platform.Identity/PlatformActorRegistry.cs) without alias resolution or enrollment. Require an authenticated observation of that ID, explicit active or disabled status and positive current revision. Reject absence, ambiguity, timeout, rollback or a missing status. The existing [evidence](../../references/Hexalith.EventStore/src/Hexalith.EventStore.Contracts/Security/IdentityAdmissionEvidence.cs) can carry `ActorActive=false` without a target. That bit alone proves nothing.
4. **Scope.** Verify the [catalogued operation](../../references/Hexalith.EventStore/src/Hexalith.EventStore.Contracts/Security/IdentityOperationCatalog.cs) by exact resolved type. Bind the gateway proof to tenant, domain, Party, operation and purpose, contract and policy, writer, operator, target, status, revisions, expected Party head and binding version, UTC boundary, logical ID, delivery ID and exact payload digest. Include trust revision, observation, issue and exclusive expiry. Reject duplicate or ambiguous fields and foreign scopes before Party access.

Require [Tenants source](../../references/Hexalith.Tenants/src/Hexalith.Tenants/Authorization/TenantOwnerSourceGateway.cs) observations within the request, contiguous events and positive heads that never regress. Reconfirm current membership, roles, operator mapping, global authority and revocation. The [Tenants verifier](../../references/Hexalith.Tenants/src/Hexalith.Tenants/Authorization/TenantsGlobalAdministratorAuthority.cs) caches a successful set within a request. Calling it twice cannot by itself prove freshness. Parties must verify scoped evidence again after replay and protection work.

### Revision and eligibility rules

A **live interval** contains the current instant and has no committed closure. Its actor can already be ineligible.

Let g be the immutable grant revision, q the target revision in the [original command](../../src/Hexalith.Parties.Contracts/Commands/RevokeHumanActorBinding.cs), and s the latest verified registry revision. For new writes require q = s. For a disabled revoke, the operator must observe that disabled revision through Platform before approving T. Reconfirm it at admission. Require the exact complete Party head, binding version and an active, unrestricted, unerased Person with no pending erasure. Keep the [existing restrictions](../../tests/Hexalith.Parties.Server.Tests/Aggregates/HumanActorBindingTests.cs) on revoke.

| Operation | Additional rule and outcome |
| --- | --- |
| Establish, replace or renew | Target must be active. A fresh grant records s. A disabled observation or cleanup permission can never create a successor |
| Both revokes | Require exactly one live predecessor matching tenant, Party, stable actor ID and expected binding version. Apply the [locally approved time rules](protected-current-human-bindings.md#validity-and-renewal) with a strictly interior T. Close at exclusive T, increment once, leave no successor. Refuse an expired, superseded or closed interval |
| Active revoke | Require an active target and s ≥ g. Allow a fresh revoke at a later active revision because it can only remove authority |
| Disabled revoke | Require explicit disabled status, s > g and the additional cleanup permission. Preserve g and record s as the revocation observation under protection. Never rewrite the grant |
| Caller and candidate eligibility | For both purposes require the actor to be active **and s = g** at admission, plus the same current binding, validity, Party and authority. Reconfirm after waits. On change discard the observation and return no usable binding. Never wait for cleanup or rely on cached success |

Apply these writes only to the new current format. For [legacy and mixed streams](protected-current-human-bindings.md#replay-erasure-and-rollback), keep the existing safeguards and refuse this cleanup path. Deny eligibility on disablement regardless of cleanup support.

**Why exact equality for eligibility?** Accepting any newer active revision lets a reactivated actor use an old grant. Requiring an exact match also suspends eligibility after a harmless alias change. Accept that inconvenience initially. Revisit only if Platform can prove uninterrupted activity without Parties reconstructing registry history.

### Retries and commit ordering

Keep two questions separate within the same protected operation.

| Request | What to check | Allowed outcome |
| --- | --- | --- |
| New write | Verify current authority and target evidence. Check for an existing logical ID. Only a new intent proceeds to the Party head and binding version checks. | Return an exact authorized prior result or conditionally append once. A conflicting intent fails. |
| Recover a result after a registry change | Require a signed **receipt-only** purpose, fresh authority and a new observation. Compare the original revision in the intent independently of today’s revision. | Return only the matching [protected receipt](protected-current-human-bindings.md#what-the-stream-and-keys-must-preserve). A miss, conflict or unavailable proof cannot dispatch a write. After a confirmed miss, only a separately admitted write can proceed. |

**What stays fixed.** Scope the logical ID to tenant and Party. Compare a versioned canonical intent covering operation, policy, stable target, original target revision, expected Party head and binding version, T and all business fields. Bind the original writer and operator identities. Today’s [digest](../../src/Hexalith.Parties/Domain/PartyAggregate.Identity.cs) removes `operatorProof`. Include the operation explicitly because command fields overlap. Use a new logical ID for changed intent.

**What changes per delivery.** Refresh the delivery ID, proof bytes and authorization timestamps. Recheck the original permissions and independently verify the operator. A writer recovering an active revoke still needs revoke permission after disablement. A revoke committed against a disabled actor also requires cleanup permission. Comparing a previous grant receipt gives no authority to grant again.

**When delivery is uncertain.** After a timeout, request the original result. A transport acknowledgement alone proves no transition. Never convert a denied mutation into an automatic lookup. Check purpose and authority before any cached result. A missing reply or an unavailable stream cannot establish a receipt miss. Reconfirm target observation, Party head, authority and erasure state immediately before release. If they change during lookup, discard the attempt. A later Party deactivation may still permit [authorized exact retries](../../tests/Hexalith.Parties.Server.Tests/Aggregates/HumanActorBindingTests.cs). Pending or completed erasure blocks every result.

### What must hold at commit

Use the Party stream’s expected head to settle competing Party writes. A successful append stores the transition and receipt together. A rejection may advance the stream head but never the binding version. Recheck admission after asynchronous work. Refuse on cancellation, deadline, changed policy or changed evidence before commit.

The harder case is a registry or Tenants change. Neither moves the Party head. A final remote read can succeed just before the actor reactivates or the operator loses authority.

| Approach | Benefit | Limitation |
| --- | --- | --- |
| Recheck the signed proof and Party position | Cheap and catches stale Party writes | Cannot see an independent registry change while the proof remains valid |
| Read the authorities again just before append | Catches changes during replay or key access | Leaves a gap between the last read and commit. Useful but insufficient alone |
| Have the owners enforce the authority conditions at append **(recommended)** | A change ordered first invalidates the write. A write ordered first stands, and any later disablement bars use immediately. | Needs an agreed way to order changes across independent sources. The reviewed contracts do not establish it. |

Ask EventStore, Platform and Tenants to demonstrate this ordering with a paused write. A single-use authorization is one option only if the owners can invalidate it when the source changes and check it at commit. A token consumed once can still be stale. Leave the mechanism to those owners. Do not build a distributed lock or token registry in Parties.

## Consequences

### Final recommendation

**Extend the existing revoke and keep cleanup operator-driven.** Reuse the gateway, separate operator proof, Party stream and protected result. Put the disabled-target exception only in the revoke check. Keep establish, rebind and renewal active-only. No new public route, background worker or automatic reactivation.

The deciding test is whether a delayed authorization can still change state after an authority change wins. If the owners cannot demonstrate safe ordering, keep that write path disabled. Eligibility must still fail closed while cleanup is unavailable.

### Owner agreements and rollback

| Owner | Approval or agreement still needed |
| --- | --- |
| Parties domain and Security | Confirm the exact-match rules, restriction checks, revision behavior, intent comparison and test vectors. Preserve the [protected current lifecycle](protected-current-human-bindings.md) |
| Platform identity | Specify workload permissions, trusted operator mapping, registry status and revision semantics, confirmation through admission, and distinct mutation and receipt evidence |
| Tenants | Specify authoritative tenant and global-administrator checks, freshness, source revisions, revocation and participation in commit ordering |
| EventStore | Agree the protected proof version and purpose dispatch, conditional append ordering, receipt protection and original-result transport. Protect any new purpose before dispatch. Preserve the six existing operation protections |
| Parties with Platform, Tenants and EventStore | Agree the exact contract revision and race tests. Coordinate the two read paths with Story 12. Agents retains consumer policy and action records |

Roll out verifying readers before enabling issuance. Reject unknown proofs, mixed incompatible versions and disabled-target proofs on old nodes. On rollback stop issuance and writes, invalidate outstanding attempts and keep fresh eligibility denial and compatible receipt readers. Keep Human decisions disabled on readers accepting any later active revision.

## Confirmation

The project owner approved R-1 through R-7 locally on 2026-12-27. Use synthetic principals, a controllable clock, deterministic pauses and independent stream and access inspection. Link test results and outstanding production evidence in the [story](../../_bmad-output/backlog/story-maintain-current-human-bindings.md#delivery-decision). No execution or installed qualification is claimed here.

| Case | Exercise and pass condition |
| --- | --- |
| **R-1 · Disable first** | Grant A at r, version 1. Disable at r+1 and pause cleanup. Both reads deny. Reject q = r and any new grant to A. Authorized revoke at r+1 preserves r, closes at T, advances to 2 once and leaves no successor. Check T−1 tick, T and T+1 tick separately from eligibility |
| **R-2 · Revoke first** | Revoke while active at r, lose the reply, disable at r+1 and restart. Reauthorize the unchanged intent with a writer authorized only for active revokes. Return the original result without appending. Repeat disable-first with reactivation after commit. Require cleanup permission to recover that result. Reject a receipt-only miss without dispatch |
| **R-3 · Retry and conflict** | Repeat establish, rebind and revoke with fresh proofs and delivery IDs after later changes. Compare original results exactly. Change one immutable field, operation, writer or operator under the same ID. Refuse without restoring a predecessor. Recheck after deactivation. Expired authorization or erasure starting during lookup blocks even a cached result |
| **R-4 · Races** | Race rebind against revoke at the same head. Exactly one wins. If rebind wins, the original revoke and its receipt-only retry cannot affect the successor. Pause after validation, during key access and immediately before append. Reactivate, disable a grant target, remove a writer role or operator, or advance the Party head. An earlier authority change prevents the write. A later disable blocks both reads. Pause each read before release and disable the actor. Discard both observations |
| **R-5 · Reactivation** | Reactivate at r+2 while cleanup waits. Stale r+1 proof fails even when the Party head is unchanged and the proof is unexpired. Both reads still deny until explicit new grant. Repeat with alias-only increment, wrong stable ID, missing registry entry, regressed revision, inactive operator and expired proof. Present a verified disabled B for A’s live version and exact head. No closure or receipt |
| **R-6 · Isolation** | Across two tenants before and after restart, exchange subjects, targets, operator proofs, payloads and purposes. Try disabled-target mutation as provisioner, reader, role-only caller and writer without cleanup rights. No foreign Party read or mutation. A verified Party-free administrator can authorize with a distinct permitted writer. Repeat with a gap in each Tenants stream and require refusal |
| **R-7 · Refusal** | Try Organization, inactive or restricted Party, pending or completed erasure, expired interval, duplicate predecessor, stale binding version, canceled wait and unavailable authority. No transition or usable evidence. A permitted write cannot expose a half-applied rebind |

## Links

The [admission tests](../../tests/Hexalith.Parties.Tests/Domain/PartyIdentityAdmissionTests.cs) cover changes during provider waits. The [two-tenant tests](../../tests/Hexalith.Parties.IntegrationTests/Identity/AgentProvisioningReceiptTests.cs) provide the restart pattern. [OWASP transaction authorization guidance](https://cheatsheetseries.owasp.org/cheatsheets/Transaction_Authorization_Cheat_Sheet.html) informs the proposed final authorization check. These tests do not establish installed cross-module ordering.
