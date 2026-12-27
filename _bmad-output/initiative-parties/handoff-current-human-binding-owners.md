# Story #11 · Maintain protected current Human bindings without history custody

**27 December 2026 · Blocked · Owner requests unsent · Decision review only**

The Parties maintainer approved Branch B and the seven compatibility scenarios. The project owner approved the four-story order, the local lifecycle choices and all six protection cases and seven revocation cases. Both v1.4.0 records remain proposed. Review [protection](../../docs/decisions/protected-current-human-bindings.md#confirmation) and [revocation](../../docs/decisions/disabled-actor-revocation.md#confirmation) against the [local approvals](../backlog/story-maintain-current-human-bindings.md#local-approvals). No Story #11 owner agreement was located in the reviewed local sources. No case execution or installed qualification is claimed.

## Routing

Use each prompt in a fresh chat rooted in the named repository. Give it the Parties review sources and the replies listed below. Steps in the same row can proceed in parallel. This order organizes the reviews and leaves the approved backlog unchanged. A missing reply allows review of independent questions but leaves dependent decisions pending.

| Round | Owner and prompt | Input | Return for the next round |
| --- | --- | --- | --- |
| 1 | **1A** Parties domain and Security · **1B** Tenants | Story and two decision records | Transition and key requirements · fresh writer and operator evidence |
| 2 | **2A** Platform identity · **2B** Platform deployment and key operations | 2A uses 1A + 1B · 2B uses 1A | Signed admission requirements · provider nomination or documented absence |
| 2 follow-up | **2C** Nominated provider maintainer with Parties Security | 1A + explicit 2B nomination | Supported key lifecycle and evidence gaps. If no nomination exists, leave 2C pending with 2B’s owner |
| 3 | **3A** EventStore gateway · **3B** EventStore persistence | 3A uses 1A + 1B + 2A · 3B uses 1A + 2B + 2C | Lookup-only proof and client result · atomic event, copies and reader compatibility |
| 4 | **4** EventStore, Platform, Tenants and Parties, each independently | All available replies, outstanding gaps and reconciled receipt fields | Common paused-write schedule and each owner’s guarantee or gap |
| 5 | **5** Parties release and product owner | All replies and explicit decision sources | Two decision records for review, evidence gaps and readiness assessment |

## Who owns grant-key retirement

**Start in Hexalith.Parties and route provider nomination to the deployment/platform owner in Hexalith.Platform.** No production provider for individual current Human grants was identified in the reviewed sources. The next decision has an accountable owner even while the provider remains unnamed. Gateway and authority reviews can proceed independently.

| Responsibility | Owner | Evidence and limit |
| --- | --- | --- |
| Define retirement, authorize the exact grant and verify completion | Parties Security and domain maintainers in Hexalith.Parties | The accepted Epic 7 key-management decision retains key semantics and erasure in Parties. The existing profile service may reuse a key and delete all Party versions. It cannot establish independent grant retirement. |
| Identify a durable backend and its operator | Deployment/platform owner together with the Parties maintainer | The Parties deployment gate assigns production provisioning here. Use prompt 2B to obtain an explicit nomination or a documented gap. Platform is the coordination repository. |
| Execute physical retirement and prove every copy is covered | Maintainer of the specifically nominated service, after explicit acceptance | Use prompt 2C in the named repository or with the named service operator. Require revision, purpose, restore protection and independent evidence. No provider acceptance is recorded. |
| Verify replica revocation and release safety | Parties Security, Platform key provider owner and Parties release | Preserve the open replica and production custody gates. EventStore owns sealed persistence and replay. |

The Parties host registers only the development backend by default. Platform’s `CustodyKeyLifecycleActor` admits export and interaction keys. Its Dapr destruction path and `ErasureRootCustody` require an interaction root. Neither path establishes a current Human grant purpose. Keep profile, current grant, receipt, comparison and retained-history purposes separate. Do not repurpose the withdrawn Agents interaction work.

### Ownership evidence

- The [accepted key-management split](adr-epic-7-crypto-key-management-split-2026-06-29/adr-epic-7-crypto-key-management-split-2026-06-29.md#decision), [custody and replica actions](initiative-parties.md#L86-L87) and [production deployment gate](parties-ui-prd/parties-ui-prd.md#deployment-gates) establish the responsibilities above.
- Compare [provider registration](../../src/Hexalith.Parties/Extensions/PartiesServiceCollectionExtensions.cs#L164-L176), [profile key reuse](../../src/Hexalith.Parties.Security/PartyKeyManagementService.cs#L32-L36), [deletion of all versions](../../src/Hexalith.Parties.Security/PartyKeyManagementService.cs#L212), the [storage contract](../../src/Hexalith.Parties.Contracts/Security/IKeyStorageBackend.cs) and [deployment evidence requirements](../../docs/architecture.md#L325-L331).
- Check the Platform [lifecycle actor](https://github.com/Hexalith/Hexalith.Platform/blob/699e58078831535134ff8c99ce4693928df799fd/src/Hexalith.Platform.Custody/CustodyKeyLifecycleActor.cs#L242), [provider contract](https://github.com/Hexalith/Hexalith.Platform/blob/699e58078831535134ff8c99ce4693928df799fd/src/Hexalith.Platform.Custody/ICustodyKeyLifecycleProvider.cs), [runtime registration](https://github.com/Hexalith/Hexalith.Platform/blob/699e58078831535134ff8c99ce4693928df799fd/src/Hexalith.Platform.Secrets.Runtime/InstalledCustodyLifecycle.cs#L25-L26), [Dapr provider](https://github.com/Hexalith/Hexalith.Platform/blob/699e58078831535134ff8c99ce4693928df799fd/src/Hexalith.Platform.Secrets.Runtime/DaprCustodyKeyLifecycleProvider.cs#L32) and [erasure root](https://github.com/Hexalith/Hexalith.Platform/blob/699e58078831535134ff8c99ce4693928df799fd/src/Hexalith.Platform.Protection/ErasureRootCustody.cs#L915) at the reviewed revision.

**Compare like revisions.** The Parties review used `7909053b515169277a04acdfb2dba6a200e85788`. The drafts retain their original review basis at `7519b329`. The Parties EventStore source pin is 7.3.0 and the catalog selects 8.0.0. Platform’s host response also compares 8.1.0 graphs. The local sibling heads reviewed were Platform `699e5807`, Tenants `20f8c20a` and EventStore `bc45a64fe`. These comparisons supply no target nomination, installed evidence or reader qualification.

## What clears each question

| Question | Story requirements | Required owner returns |
| --- | --- | --- |
| Current protection and validity | REQ-01, REQ-03, REQ-06, REQ-08, REQ-09, REQ-10 | Parties domain, Security, key service, EventStore and Parties release agree on the versioned lifecycle, custody-independent current replay, erasure, downgrade and P-1 to P-6 |
| Revocation after disablement | REQ-02, REQ-04, REQ-05, REQ-06, REQ-07 | Platform identity, Tenants, EventStore and Parties agree on disabled closure, signed result recovery, authority ordering and R-1 to R-7 |

**Shared check for REQ-06.** After A is replaced, retire A’s key and restart. An authorized exact retry must return A’s original result without recovering A, changing B or appending. The gateway and storage owners must describe the same receipt. An acknowledgment alone is inconclusive.

For **each** answer collect owner and role, date, exact repository and contract revision, explicit disposition and scope, source link, agreed cases, missing behavior and next owner. Track actual evidence separately by revision. A reviewer’s recommendation cannot stand in for the owner. The [binding story](../backlog/story-maintain-current-human-bindings.md#decisions-before-development) is the eventual record for dated decisions. Retain both unknowns until their respective agreements exist. Starting development requires separate project-owner authorization. Writes stay off until ordering is demonstrated and reader and protection gates pass.

## Boundaries to carry forward

- Story #10 covers offline provisioning only. Reuse its two-tenant restart pattern. The plaintext fixture cannot qualify protected persistence. No work needs pausing, rolling back, dropping or re-slicing.
- Story #12 owns separate caller and approver reads. Story #13 owns the verifier for all seven scenarios using source and released clients. Agents retains consumer policy and action records. Preserve the frozen bundled contract, fixtures and refusal paths.
- Keep Story #9 erasure, production key custody, replica revocation, Epic 8 deferrals and ordinary replay after retained-history expiry (DW-130 and DW-149) open. Retain the original exclusive 365-day cutoff, independent cleanup and restore protections. Historical custody remains deferred to RQ-R2. No current grant or receipt qualifies past attribution.
- Keep the replacement `EXT-PARTIES-IDENTITY-1` **Uncommitted**. The target, integration date and executable installed command with pinned inputs remain open. Explicit nine-field maintainer acceptance, authorized installed Level 4 evidence for availability and consumer Level 5 qualification remain separate. Keep existing registers, dependencies, authorizations and readiness gates unchanged.

## Copy-ready prompts

### 1A · Parties domain and Security

```text
Read-only decision review for Hexalith.Parties Story #11, protected current Human bindings. Follow your repository guidance. No implementation, edits, external contact, live runs, approvals by proxy or gate changes.

Use the supplied Parties review sources or local sibling parties at 7909053b515169277a04acdfb2dba6a200e85788. Read _bmad-output/backlog/story-maintain-current-human-bindings.md and both v1.4.0 drafts under docs/decisions/ (protected-current-human-bindings.md and disabled-actor-revocation.md), including Confirmation. Preserve the local approvals, Branch B scenarios 3 and 7, and all existing safeguards. Treat missing inputs as open.

Work in Hexalith.Parties. Prepare separate domain and Security answers for P-1 through P-6 and the Parties side of R-1 through R-7. Compare PartyDomainProcessor, PartyAggregate.Identity, PartyState, PartyIdentitySourceFold, PartyIdentityAuthority, PartyIdentityQueryService, PartyPayloadProtectionService and the key backend. Use the accepted Epic 7 crypto and key-management split. Parties Security owns the lifecycle requirements and the Parties maintainer coordinates the production key decision with the deployment/platform owner. Give 2B a precise statement of the capabilities required of that owner’s nominated backend. Keep the existing key-management interface, its default development implementation and any production nomination distinct.

Return a transition table for an active, unrestricted, unerased Person with no pending erasure. Require exact tenant, Party head, binding version, stable actor revision, verified operator intent and a distinct authorized writer. Grants require active targets. Require one live predecessor for rebind or revoke. Keep its grant revision when closing. Use UTC [start,end), 90 × 24 hours, first version 0 → 1 and one increment per successful transition. Rebind closes and opens at the same T. Renewal requires explicit authorization and a fresh logical ID even for the same actor. Expiry appends nothing. After expiry or revoke establish afresh at the latest head and version, preserving gaps.

Specify request start ≤ operator-approved T ≤ proof issue ≤ commit < earliest proof expiry. Keep T at or after creation and the last transition. For rebind and revoke T must be strictly inside the predecessor interval and it must still be live at commit. Cover ±1 tick, late commit, backdating, future time, rollback and overflow.

Return the minimum authenticated actor-free replay facts, separately sealed grant and receipt fields, protected intent comparison and erasure conditions for one versioned event on the existing Party stream. Require protection even with profile encryption off. Preserve the profile prerequisite and certificate, the cancellation cutoff at committed BeginPartyErasure and the independent historical policy. Identify what the key owner and EventStore must guarantee. No weakening to fit a provider.

Return a decision request for the accountable owner. Give the repository, exact reviewed revision and contract version, source links, supported behavior, gaps, affected cases with expected observations, and who must respond next. Distinguish proposed tests from executed evidence. Cite any explicit owner decision with name, date, scope, revision, cases and source. Otherwise mark it pending. Use sanitized references only.
```

### 1B · Tenants authority

```text
Read-only decision review for Hexalith.Parties Story #11, protected current Human bindings. Follow your repository guidance. No implementation, edits, external contact, live runs, approvals by proxy or gate changes.

Use the supplied Parties review sources or local sibling parties at 7909053b515169277a04acdfb2dba6a200e85788. Read _bmad-output/backlog/story-maintain-current-human-bindings.md and both v1.4.0 drafts under docs/decisions/ (protected-current-human-bindings.md and disabled-actor-revocation.md), including Confirmation. Preserve the local approvals, Branch B scenarios 3 and 7, and all existing safeguards. Treat missing inputs as open.

Work in Hexalith.Tenants. For R-3, R-4, R-6 and R-7, examine TenantOwnerAuthorityQueryHandler, TenantReadAuthorityQueryHandler, TenantOwnerSourceGateway and TenantsGlobalAdministratorAuthority. Identify a supported internal caller and purpose, or the smallest unresolved contract gap. Preserve existing caller restrictions.

Specify independently refreshable decisions for the writer’s current tenant membership, tenant status and operation role from system/tenants/{tenantId}, and the mapped active operator’s Platform Operator authority from system/global-administrators/global-administrators. A verified administrator need not have a Party. A role alone cannot become writer permission.

Return an evidence table for Platform and EventStore. Include subject and scope, source identity, contiguous replay, positive nonregressing head, in-request UTC observation, exclusive expiry, revocation and how each change can participate in commit ordering. Explain how to obtain a fresh observation after waits and before result release despite the request-local administrator cache.

Define one permitted two-principal case and refusals for gaps in either stream, ambiguous, stale, expired or unavailable evidence, tenant deactivation, role, membership or administrator removal after cached success, and swapped tenants. Require no stale write, receipt release or foreign Party access. Name the source changes the joint race test must pause.

Return a decision request for the accountable owner. Give the repository, exact reviewed revision and contract version, source links, supported behavior, gaps, affected cases with expected observations, and who must respond next. Distinguish proposed tests from executed evidence. Cite any explicit owner decision with name, date, scope, revision, cases and source. Otherwise mark it pending. Use sanitized references only.
```

### 2A · Platform identity

```text
Read-only decision review for Hexalith.Parties Story #11, protected current Human bindings. Follow your repository guidance. No implementation, edits, external contact, live runs, approvals by proxy or gate changes.

Use the supplied Parties review sources or local sibling parties at 7909053b515169277a04acdfb2dba6a200e85788. Read _bmad-output/backlog/story-maintain-current-human-bindings.md and both v1.4.0 drafts under docs/decisions/ (protected-current-human-bindings.md and disabled-actor-revocation.md), including Confirmation. Preserve the local approvals, Branch B scenarios 3 and 7, and all existing safeguards. Treat missing inputs as open.

Work in Hexalith.Platform with the Parties transition table (1A) and Tenants evidence table (1B). Review PlatformIdentityGatewayAdmission, PlatformOperatorProvenanceVerifier and PlatformActorRegistry. Return the admission and refusal matrix for R-1 and R-5 through R-7 and the issuer inputs to R-2 through R-4. Keep provisioning, writes, reads and receipt recovery distinct.

Specify a scoped, allowlisted writer and independently verified active human operator. Bind authenticated subject to the stable operator, exact current revision, separate identity-operator issuer/key, operation and canonical intent excluding only operatorProof. Bind the logical ID as proof message ID and verify both Tenants authorities. Require an authenticated stable-ID registry observation with explicit status and positive current revision. Absence, ActorActive=false alone, alias lookup and revision increase alone cannot establish disablement.

For writes require the requested revision to equal the fresh revision. Only the exact resolved RevokeHumanActorBinding operation may close a disabled target, with revoke plus cleanup permission, disabled revision newer than the grant observed before approving T, exact live predecessor and no successor. Active revoke permits a verified revision at or above the grant. Grants and renewals stay active-only. Preserve Party restrictions and both grant and closure revisions.

Show grant at r, disable at r+1, cleanup delayed, then reactivation at r+2 or alias-only change. Reject stale yet unexpired proof, wrong actor B for A, missing permission, substituted purpose or foreign proof before Party access where scope fails. For both Story #12 reads require active and exact grant revision, including after waits. Deny immediately while cleanup waits. Supply signed mutation versus receipt-only inputs and registry change ordering requirements to EventStore. No reactivation for cleanup, worker or new route.

Return a decision request for the accountable owner. Give the repository, exact reviewed revision and contract version, source links, supported behavior, gaps, affected cases with expected observations, and who must respond next. Distinguish proposed tests from executed evidence. Cite any explicit owner decision with name, date, scope, revision, cases and source. Otherwise mark it pending. Use sanitized references only.
```

### 2B · Platform deployment and key operations

```text
Read-only decision review for Hexalith.Parties Story #11, protected current Human bindings. Follow your repository guidance. No implementation, edits, external contact, live runs, approvals by proxy or gate changes.

Use the supplied Parties review sources or local sibling parties at 7909053b515169277a04acdfb2dba6a200e85788. Read _bmad-output/backlog/story-maintain-current-human-bindings.md and both v1.4.0 drafts under docs/decisions/ (protected-current-human-bindings.md and disabled-actor-revocation.md), including Confirmation. Preserve the local approvals, Branch B scenarios 3 and 7, and all existing safeguards. Treat missing inputs as open.

Work in Hexalith.Platform for the deployment/platform owner and Platform key provider owner, with the Hexalith.Parties maintainer and Security requirements from 1A. Review the Parties initiative actions audit-key-custody and audit-replica-key-revocation, the production provisioning gate GATE-KMS and the accepted Epic 7 crypto and key-management split. See Ownership evidence in _bmad-output/initiative-parties/handoff-current-human-binding-owners.md in Parties. Parties retains grant semantics and erasure orchestration. Identify the owner of the actual physical operation.

Trace supported provisioning and binding records from PartiesServiceCollectionExtensions, IKeyStorageBackend and PartyKeyManagementService to the deployment’s durable backend or a proposed dedicated grant service. Check PlatformKeyPurpose, CustodyKeyLifecycleActor, InstalledCustodyLifecycle, DaprCustodyKeyLifecycleProvider and ErasureRootCustody. The default local backend is development-only. The reviewed Platform destruction paths require interaction roots. Do not infer grant support from OpenBao availability, operational HMAC keys, a path-delete API, profile deletion, history cleanup or generic Dapr registration. Do not reopen withdrawn interaction custody.

Return one disposition with its evidence.
1. If a service has been nominated, identify the accountable operator, repository or service record, exact contract and adapter versions, grant purpose, sanitized deployment binding reference, copies and restore authority. Distinguish proposed, accepted and deployed status. Pass the nomination to 2C for independent P-1 through P-6 review.
2. If the records supply no nomination, state “No provider nominated in the reviewed records”. Keep the decision with the deployment/platform owner and Parties maintainer. Specify the missing capability and request their dated nomination of a durable provider or explicit deferral with writes disabled. Keep 2C pending. Do not assign an unconfirmed vendor or service.

For either outcome retain the separate production custody and replica checks. Require evidence of deployed refusal of ephemeral storage, host replacement, second-replica replay and concurrent cached-read invalidation. Identify any missing storage disposition and consistency evidence before adoption. Keep provider qualification and the Story #11 start gate open.

Return a decision request for the accountable owner. Give the repository, exact reviewed revision and contract version, source links, supported behavior, gaps, affected cases with expected observations, and who must respond next. Distinguish proposed tests from executed evidence. Cite any explicit owner decision with name, date, scope, revision, cases and source. Otherwise mark it pending. Use sanitized references only.
```

### 2C · Nominated provider maintainer and Parties Security

```text
Read-only decision review for Hexalith.Parties Story #11, protected current Human bindings. Follow your repository guidance. No implementation, edits, external contact, live runs, approvals by proxy or gate changes.

Use the supplied Parties review sources or local sibling parties at 7909053b515169277a04acdfb2dba6a200e85788. Read _bmad-output/backlog/story-maintain-current-human-bindings.md and both v1.4.0 drafts under docs/decisions/ (protected-current-human-bindings.md and disabled-actor-revocation.md), including Confirmation. Preserve the local approvals, Branch B scenarios 3 and 7, and all existing safeguards. Treat missing inputs as open.

Use this prompt only with a documented nomination from 2B. Review in the nominated service’s repository or with its operator, alongside Parties Security’s requirements (1A). Verify the named service, operator, backend and adapter revisions, supported grant purpose and scope against that nomination. Report any mismatch back to the deployment/platform owner. Keep provider acceptance separate from nomination. Neither profile key deletion nor an interaction-root receipt establishes this capability.

For P-1 through P-6 return a key lifecycle and failure table. Require distinct per-attempt staged grant keys, protected tenant/Party receipt and comparison keys until irreversible erasure, independent profile and history keys, and verifiable actor-free replay facts. Enforce protection even with profile encryption off. No local development backend in production or shared-key fallback.

Stage only after admission. Before commit preserve A. A loser retires only its own unused key. For an unknown outcome reconcile logical ID, receipt and exact key reference against the authoritative stream before deletion. On close or expiry deny immediately and retry exact retirement until confirmed. After replacing A with B, destroy A’s key and restart before revoking B. Recover B and A’s original receipt without decrypting A. Verify rotation and rewrap, race losers, missing live key, compromised or stale lifecycle, old backup and concurrent replica reads. Never regenerate a missing replay key.

Specify durable authenticated evidence for each version, cache, replica, archive, derivative, backup and export. Deny use and receipts from erasure request. Cancellation must beat committed BeginPartyErasure and requires fresh checks without extending the grant. Require proven destruction of every current actor, receipt and comparison key and derived copy for completion. Missing keys or uncertain acknowledgements leave destruction pending. Preserve profile and historical controls. Return supported guarantees and unsupported cases to Parties Security and EventStore persistence.

Return a decision request for the accountable owner. Give the repository, exact reviewed revision and contract version, source links, supported behavior, gaps, affected cases with expected observations, and who must respond next. Distinguish proposed tests from executed evidence. Cite any explicit owner decision with name, date, scope, revision, cases and source. Otherwise mark it pending. Use sanitized references only.
```

### 3A · EventStore gateway and Parties client

```text
Read-only decision review for Hexalith.Parties Story #11, protected current Human bindings. Follow your repository guidance. No implementation, edits, external contact, live runs, approvals by proxy or gate changes.

Use the supplied Parties review sources or local sibling parties at 7909053b515169277a04acdfb2dba6a200e85788. Read _bmad-output/backlog/story-maintain-current-human-bindings.md and both v1.4.0 drafts under docs/decisions/ (protected-current-human-bindings.md and disabled-actor-revocation.md), including Confirmation. Preserve the local approvals, Branch B scenarios 3 and 7, and all existing safeguards. Treat missing inputs as open.

Work in Hexalith.EventStore with Platform’s admission matrix (2A), Tenants evidence (1B) and the original-result fields from Parties (1A). Review IdentityOperationCatalog, IdentityAdmissionScope, IdentityAdmissionEvidence, AggregateActor, CommandsController and the receiving HttpPartiesIdentityClient contract. For R-2, R-3 and R-6 return a versioned signed proof and result exchange, including the Parties client validation handoff. Preserve all six protected operations. Explain how lookup alone is enforced before dispatch and cache access. Existing internal ReceiptOnly, WorkloadRetry and a transport acknowledgement are insufficient.

Bind exact operation type and purpose, contract, policy and trust revision, tenant, domain, Party, writer, operator, target, status and revisions, expected head and binding version, boundary T, logical and delivery IDs, exact payload digest, observation, issue and exclusive expiry. Reject old, ambiguous, substituted or cross-tenant proof. Require fresh delivery ID, proof and times. Compare the original tenant/Party logical ID, writer, operator, operation, policy, stable target, original revision, head, version, T and all business fields independently of today’s observation. Keep the original T.

Lose the reply, restart and recover on the same operation with signed receipt-only purpose. Reauthorize the original writer and operator for the original permissions. Active revoke followed by disablement needs revoke permission. Disabled revoke followed by reactivation still needs cleanup permission too. Reconfirm current authority, target observation, Party head and erasure before release. Cover later transitions, deactivation, authority withdrawal, erasure during lookup, stale cache and changed intent.

Return only the original outcome, position, version, operation, boundaries and logical ID. No actor, revisions, digest or proof. Require client verification of that result, currently discarded. No append, successor or fallback mutation on lookup, miss, outage or conflict. No automatic lookup on denied mutation. A missing reply proves neither success nor absence.

Return a decision request for the accountable owner. Give the repository, exact reviewed revision and contract version, source links, supported behavior, gaps, affected cases with expected observations, and who must respond next. Distinguish proposed tests from executed evidence. Cite any explicit owner decision with name, date, scope, revision, cases and source. Otherwise mark it pending. Use sanitized references only.
```

### 3B · EventStore persistence and Parties release

```text
Read-only decision review for Hexalith.Parties Story #11, protected current Human bindings. Follow your repository guidance. No implementation, edits, external contact, live runs, approvals by proxy or gate changes.

Use the supplied Parties review sources or local sibling parties at 7909053b515169277a04acdfb2dba6a200e85788. Read _bmad-output/backlog/story-maintain-current-human-bindings.md and both v1.4.0 drafts under docs/decisions/ (protected-current-human-bindings.md and disabled-actor-revocation.md), including Confirmation. Preserve the local approvals, Branch B scenarios 3 and 7, and all existing safeguards. Treat missing inputs as open.

Work in Hexalith.EventStore with the Parties event and retry fields (1A) and provider nomination (2B) and key lifecycle (2C). If 2C is pending, review persistence independently and leave every provider-dependent guarantee open. For P-1 and P-3 through P-6 review the conditional save, EventPersister, ArchivedCommandExtensions, EventPublisher, RetainedIdentityHistorySourceReader and snapshot paths. Return a format, persistence and compatibility matrix for Parties Security and release. Cross-check the receipt fields with the gateway review (3A) before joint agreement.

Require one indivisible sealed transition plus receipt on the existing Party stream at expected head + 1. Distinguish the binding version from stream position. Verify complete contiguous replay to the fresh head, authenticated boundaries, positions, versions, policy and sealed parts before opening the sole live grant. Verify retired intervals without opening earlier actors. Check UserId, metadata, extensions, rejections, archived commands, retries, results, publication after unwrap, dead letters, snapshots, caches and logs with profile encryption on and off. No clear actor or operator, reusable proofs or replayable intent. Reject tampered or swapped scope, position, key or ciphertext without foreign access.

Require restart without either history service on current-only streams. Allow new-format writes only after full replay with no legacy binding. Preserve readable legacy operations, custody, json+identity-history-v1, typed snapshot guards and original exclusive 365-day cutoff. No new cleanup exception for legacy. Mixed streams require full validation or refusal and no binding writes. Refuse gaps, expired or missing authority, invalid protection and unsupported snapshot authority. Preserve bytes. No new snapshots, history rewrite, migration or skipped events. ResolveAtAsync returns no attribution without qualified history.

Name the last tested compatible reader and evidence or state unknown. Cover ordinary profile and erasure commands, restart, restore and both sides of first append. Specify how to observe persisted copies, exact heads and access independently. Keep ordinary post-expiry replay qualification open.

Return a decision request for the accountable owner. Give the repository, exact reviewed revision and contract version, source links, supported behavior, gaps, affected cases with expected observations, and who must respond next. Distinguish proposed tests from executed evidence. Cite any explicit owner decision with name, date, scope, revision, cases and source. Otherwise mark it pending. Use sanitized references only.
```

### 4 · Joint authority and commit ordering

```text
Read-only decision review for Hexalith.Parties Story #11, protected current Human bindings. Follow your repository guidance. No implementation, edits, external contact, live runs, approvals by proxy or gate changes.

Use the supplied Parties review sources or local sibling parties at 7909053b515169277a04acdfb2dba6a200e85788. Read _bmad-output/backlog/story-maintain-current-human-bindings.md and both v1.4.0 drafts under docs/decisions/ (protected-current-human-bindings.md and disabled-actor-revocation.md), including Confirmation. Preserve the local approvals, Branch B scenarios 3 and 7, and all existing safeguards. Treat missing inputs as open.

Use this same R-4 review in Hexalith.EventStore, Hexalith.Platform, Hexalith.Tenants and Hexalith.Parties. Each repository answers only for its own guarantees. Bring the proposed authority, purpose, persistence and key contracts from 1A through 3B. Identify one common revision set, who owns each ordering boundary, and any incompatible assumptions.

Specify where the independent registry, operator mapping, tenant membership and role, global administrator, trust and Party conditions are ordered against conditional append. Inspect the scope of CompareCompleteCommandSourceAsync. A Party head check, enrolled authorization epoch, valid signature, single-use token or final remote read alone does not demonstrate this guarantee. Owners choose the mechanism. Do not prescribe a Parties lock or token registry.

Return a deterministic schedule with pauses after validation, during key work and immediately before save. At each pause vary reactivation, grant-target disablement, operator or writer removal, tenant deactivation, head or policy change, cancellation and deadline. Earlier invalidation means zero binding transition or success receipt. Commit first means exactly one transition with its original receipt and immediate denial on later disablement. Race rebind against revoke at the same head. Require one winner, no half-rebind, no loser retiring the winner’s key, no stale revoke affecting a successor and no retry restoring a predecessor.

Repeat authority and erasure changes before receipt release and before each Story #12 read returns. Discard changed observations, even cached ones. Define observable ordering evidence, both tenants’ pre/post heads, versions, intervals, receipt, key state and foreign-read counters across restart. Separate agreed test design from demonstrated ordering. If the owners cannot demonstrate it, keep writes off and eligibility fail-closed.

Return a decision request for the accountable owner. Give the repository, exact reviewed revision and contract version, source links, supported behavior, gaps, affected cases with expected observations, and who must respond next. Distinguish proposed tests from executed evidence. Cite any explicit owner decision with name, date, scope, revision, cases and source. Otherwise mark it pending. Use sanitized references only.
```

### 5 · Parties release and product owner reconciliation

```text
Read-only decision review for Hexalith.Parties Story #11, protected current Human bindings. Follow your repository guidance. No implementation, edits, external contact, live runs, approvals by proxy or gate changes.

Use the supplied Parties review sources or local sibling parties at 7909053b515169277a04acdfb2dba6a200e85788. Read _bmad-output/backlog/story-maintain-current-human-bindings.md and both v1.4.0 drafts under docs/decisions/ (protected-current-human-bindings.md and disabled-actor-revocation.md), including Confirmation. Preserve the local approvals, Branch B scenarios 3 and 7, and all existing safeguards. Treat missing inputs as open.

In Hexalith.Parties, prepare the release review and a read-only $bmad-agent-po REPLAN of Story #11 using the separate replies from 1A through 4. Compare the exact revisions across owners. Keep the two v1.4.0 drafts proposed wherever agreement is outstanding. Return the evidence that belongs in the story’s two open decisions. Leave all tickets and records untouched.

For protection and validity (REQ-01, 03, 06, 08–10), reconcile Parties domain, Security, nominated key-service owner, EventStore persistence and Parties release against P-1 through P-6. For disabled-target revocation (REQ-02, 04–07), reconcile Parties, Platform identity, Tenants and EventStore against R-1 through R-7, including the joint ordering proof. Map every case to an owner, exact contract revision, decision, test design, separate execution evidence and remaining gap. Flag conflicting or partial answers. Keep both gates open unless all responsible owners explicitly agree to their respective scope. If 2B has no documented nomination, keep provider selection assigned to the deployment/platform owner with the Parties maintainer. If nominated, require separate 2C owner agreement. No automatic start.

Use Story #10’s two synthetic tenants and restart pattern with protected persistence, independent stream and access inspection, a controlled clock and deterministic pauses. Require A → B → revoked, versions 1 → 2 → 3, identical receipts and intervals after reconstruction, one or zero live grants, zero retry appends and no foreign reads or mutations. Check both disable orders and retirement of A before revoking B. Require P-2 timing and every negative case from both drafts.

Require verifying readers before issuance and writes. Name the last tested compatible reader or record the gap. Reject unknown or mixed proofs. Before the first append verify absence of new records before downgrade. Afterwards stop issuance and writes, drain or invalidate attempts, retain compatible readers and key access and recover forward. Never restore an older head. Keep Human decisions off on readers accepting later active revisions.

Preserve Story #9’s erasure fence, deferred replay and deployment gates. Keep Story #12’s caller and PartyId-only candidate checks and Story #13’s installed qualification separate. Keep EXT-PARTIES-IDENTITY-1 Uncommitted. Report whether a separate project-owner start decision can be requested. Do not initiate it.

Return a decision request for the accountable owner. Give the repository, exact reviewed revision and contract version, source links, supported behavior, gaps, affected cases with expected observations, and who must respond next. Distinguish proposed tests from executed evidence. Cite any explicit owner decision with name, date, scope, revision, cases and source. Otherwise mark it pending. Use sanitized references only.
```
