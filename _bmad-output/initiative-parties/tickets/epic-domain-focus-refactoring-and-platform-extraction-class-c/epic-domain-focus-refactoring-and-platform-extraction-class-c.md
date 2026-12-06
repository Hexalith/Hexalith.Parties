---
type: "epic"
title: "Domain-Focus Refactoring and Platform Extraction (Class C)"
parent: "initiative-parties"
status: "done"
covers: []
sources: ["_bmad-output/initiative-parties/archive-v6/epics.md"]
companions: ["_bmad-output/initiative-parties/architecture/epic-8-domain-focus-2026-07-06/epic-8-domain-focus-2026-07-06.md", "_bmad-output/initiative-parties/tickets/epic-domain-focus-refactoring-and-platform-extraction-class-c/evidence/story-8-3-platform-api-prerequisite-matrix.md"]
after: ["epic-platform-alignment-adopt-commons-eventstore-class-b"]
---

# Domain-Focus Refactoring and Platform Extraction (Class C)

## Description

Epic 8 is approved post-MVP maintenance from `sprint-change-proposal-2026-07-06.md`. It removes remaining generic platform infrastructure from Hexalith.Parties only after platform ownership, compatibility, rollback, and validation evidence exist.

## Outcome

Verify exact owner APIs, consumer compatibility, rollback and readiness evidence before any local retirement. Preserve approval-only deferrals.

## Requirements

- R1 (v6 Story 8.1): Baseline and release-blocker stabilization.
- R2 (v6 Story 8.2): Identifier correctness and zero-risk hygiene.
- R3 (v6 Story 8.3): Platform API prerequisites.
- R4 (v6 Story 8.4): Leaf-project retirement.
- R5 (v6 Story 8.5): EventStore domain-service SDK host cutover.
- R6 (v6 Story 8.6): Projection and query SDK migration.
- R7 (v6 Story 8.7): Data-protection extraction.
- R8 (v6 Story 8.8): Client, MCP, AppHost, build, and runtime-boundary cleanup.
- R9 (v6 Story 8.9): UI FrontComposer and Fluent consolidation.
- R10 (v6 Story 8.10): Final readiness, documentation, and retirement gate.
- R11 (v6 Story 8.11): Validation fallback ladder runner and guidance.
- R12 (v6 Story 8.12): Parties-only Zot container publish CI.
- R13 (v6 Story 8.13): Retire legacy in-repo deployment artifacts.

- R14 (CAP-1): Closure durability
  - **intent:** Preserve the committed baseline and the evidence for the
    original closure so a future migration can identify the behavior it must protect.
  - **success:** Commit `2b63ab9` froze the I18 baseline and recorded
    `PlatformApiPrerequisitesTests` and `EpicEightClosureFitnessTests` with
    their dependency identities. Commit `c7dd607b` recorded the six passing
    Round 10 lanes and closure of Story 8.10 and Epic 8. Both records can be
    retrieved from Git. Commit `0f261ccd` subsequently retired the two test
    classes. For a new deletion, apply the I16/I18/I20 gate below.
    [Closure receipts](../../tests/test-summary.md)

- R15 (CAP-2): Residual review-debt discharge (`8.6-residual-review-debt`)
  - **intent:** The 8.6 umbrella debt is discharged: deny-default
    EventStore-only ACL enforced in a runnable topology, authenticated
    end-to-end handler discovery, erasure-certificate identity/status
    validation, Memories cleanup races closed, Art.30/search inputs bounded.
  - **success:** The deferral's exit proof passes and every `[Review][Defer]`
    item in the 8.6 story file is checked. For erasure cleanup, acknowledge
    delivery after durable completion, confirmed duplicate completion, or an
    acknowledged handoff to a durable retry owner. A transient failure before any
    of those outcomes must return a retryable failure or explicit retry result.
    [Delivery and retry policy](../../../../docs/event-publishing.md#dead-letter-topic-setup)

- R16 (CAP-3): Data-protection extraction (`8.7-data-protection-extraction`)
  - **intent:** Parties consumes the shared EventStore data-protection and
    key-management engine while GDPR policy and legal semantics stay local.
  - **success:** The full I8 compatibility packet is green at the recorded
    consumption identity, with an exercised switch-back.

- R17 (CAP-4): Runtime boundary cleanup (`8.8-runtime-boundary-cleanup`)
  - **intent:** Client envelopes/freshness, MCP plumbing, identifier helpers,
    and the integrated topology move to their platform owners; the Parties
    AppHost retires.
  - **success:** Topology, security, publish, and rollback parity are proven
    and every I1a condition holds (all AppHost-naming deferrals passed or
    owner-re-approved) before the retirement merges. On the successor, exercise
    loss of Dapr sidecar or state-store readiness, enabled Tenants probe failure,
    and healthy readiness with Tenants disabled when the other ready checks
    pass. Pub/sub, Memories and projection degradation alone must leave the
    ready endpoint healthy. Prove that the
    receiver accepts authenticated Dapr callbacks and refuses an invalid
    application channel. Gateway operations also require a valid workload
    assertion for the intended service and operation. Exercise both acceptance
    and refusal at the receiver.
    [Readiness checks](../../../../src/Hexalith.Parties/HealthChecks/PartiesHealthCheckExtensions.cs) · [Domain host](../../../../src/Hexalith.Parties/Program.cs)

- R18 (CAP-5): UI consolidation (`8.9-frontcomposer-ui-consolidation`)
  - **intent:** Adopt the remaining G4 FrontComposer picker, freshness/status,
    safe download and typed confirmation primitives. Parties retains ownership
    of GDPR wording. The shell slice was delivered on 2026-08-18.
  - **success:** Producer bUnit plus Parties bUnit/Playwright parity per
    slice, per the deferral's exit proof. For admin list and search, clear prior
    rows, counts, paging and detail on denial. For an admitted empty page,
    render its counts and paging and clear superseded detail, including when
    degraded. Prior rows and counts may remain only when the server
    validates that the same authorized representation is unchanged (same
    caller, tenant, operation, filters, search, sort, page and validator). The grid currently
    can preserve previous names on a changed search with degradation metadata.
    Resolve this component mismatch and exercise all three outcomes before
    accepting Story 8.9 UI parity.
    [Grid behavior](../../../../src/Hexalith.Parties.AdminPortal/Components/PartiesAdminPortal.razor) · [Component expectations](../../../../tests/Hexalith.Parties.AdminPortal.Tests/Components/PartiesAdminPortalComponentTests.cs)

- R19 (CAP-6): External runtime deployment (`external-runtime-deployment`)
  - **intent:** An external platform-ops owner runs Parties from immutable
    image tags with environment-specific DAPR configuration and promotion
    evidence.
  - **success:** Owner-repository consumption evidence plus a proven rollback
    to the prior immutable image set. For every service-invocation grant, compare
    caller app ID, namespace, trust domain, operation path, HTTP verb, action
    and both deny defaults with the canonical ACL at the selected revision.
    Record the canonical and exercised identities for isolated tests. Record
    any deployment change to the grants through I1/I20.
    [Canonical ACL](../../../../src/Hexalith.Parties.AppHost/DaprComponents/accesscontrol.parties.yaml)

## Constraints

- Requires explicit owner approvals, exact dependency identities, producer and consumer evidence, and rollback parity.

- Spine invariants I1–I20, including I1a and I19a, bind every slice. Record a conflict for its owner to resolve.
- I17: activating any deferral — or any deletion-heavy spec, whatever its
  label — requires a spec declaring all six §4 gate clauses first; the spine's
  §5 order binds the deferrals (R15 → R16 → R17 → R18).
  For an item without a declared parent, map all touched surfaces to their
  accepted rollback, exit-proof and §7 obligations. Assign the latest
  applicable slot across those boundaries and wait for its predecessors.
  Schedule the item after 8.9 if none applies. The affected deferral owners
  resolve ambiguous mappings before the work starts.
- **I16/I18/I20.** Before deleting a rollback surface, name the affected
  behavior and its §7 baseline check. If a baseline check was retired, map its
  behavior to a supported product test and obtain the accountable owner's
  approval for that successor in the Story 8.3 I20 table. Run the applicable
  checks at the selected source and package identities and record the results.
  The successor-test row is pending. Deletions relying on a retired check
  remain blocked until the approval and passing evidence are recorded.
  [Approval table and prerequisites](evidence/story-8-3-platform-api-prerequisite-matrix.md) · [Product checks](../../../../docs/ci.md#product-boundary)
- **I15.** Every slice remains maintenance work with zero new PRD functional requirements.
- Run focused xUnit v3 checks against the built test assembly. A reopened
  closure requires fresh receipts at the qualifying identities under I16. Before
  recording closure as done again, the Release build and Playwright accessibility
  receipts must both report Pass.
  [Verification procedure](../../../../docs/ci.md#local-verification)

## Done when

- Verify exact owner APIs, consumer compatibility, rollback and readiness evidence before any local retirement. Preserve approval-only deferrals.

**Historical closure and remaining work**

The six Round 10 receipts establish historical closure at `c7dd607b`.
To complete remaining work, the owning story must satisfy its deferral’s
exit proof or obtain the recorded owner’s re-approval under the spine.
Each proposed retirement must independently satisfy I16/I18/I20 for its
affected behavior and exercise its rollback.

## Boundaries

- No new PRD functional requirements.

- No re-derivation or rollback of the ratified stories 8.1–8.10.
- No in-repo runtime deployment orchestration — the assets Story 8.13 retired
  stay retired.
- No deletion of `Hexalith.Parties.Authentication` outside R17's gated
  supersession.
- No domain-feature expansion; maintenance only.

## References

- Parent — _bmad-output/initiative-parties/initiative-parties.md
- Source — _bmad-output/initiative-parties/archive-v6/epics.md, Epic 8
- Companion — _bmad-output/initiative-parties/architecture/epic-8-domain-focus-2026-07-06/epic-8-domain-focus-2026-07-06.md

- [Original contract (historical, unchanged)](../../archive-v6/spec-epic-8-domain-focus/spec-epic-8-domain-focus.md)
- [Deferred work and owner exit proofs](../../deferred-work.md)
- [Story 8.3 platform prerequisites and I20 approval matrix](evidence/story-8-3-platform-api-prerequisite-matrix.md)

## Notes

- Retrospective: [Domain-Focus Refactoring and Platform Extraction (Class C)](epic-domain-focus-refactoring-and-platform-extraction-class-c-retrospective.md)
- Closed as done in the v6 tracker with explicit 8.7–8.9 deferrals. The retrospective acceptance verdict remains separate.

- Decision: 2026-12-05 REPLAN — Story 8.7 (Data-protection extraction) stays
  blocked and [DW-97 (data-protection extraction)](../../deferred-work.md#dw-97-complete-story-87-data-protection-extraction)
  stays open. EventStore Story 8.11 (G5 evidence and approval closure) is in
  backlog at the Parties root gitlink `591819cf312415f84c20e8bde169fffafb67054c`
  and at [upstream main as checked](https://github.com/Hexalith/Hexalith.EventStore/blob/67c5bb9bd1e503534ae31835d255b519c7de4c90/_bmad-output/implementation-artifacts/sprint-status.yaml#L322-L333).
  No approved closure packet was found. The Parties package selection
  `5.8.0` and [upstream release `v6.0.0`](https://github.com/Hexalith/Hexalith.EventStore/blob/v6.0.0/tools/release-packages.json)
  do not ship the shared engine.
  The [Story 8.3 prerequisite matrix](evidence/story-8-3-platform-api-prerequisite-matrix.md)
  still records G5 as `needs-additive-api` and I2/I19a as pending. The
  separate available DataProtection row is not G5 approval.
  - **Owner and next action.** Jérôme Piquot (`jpiquot`), the EventStore
    payload-protection owner, leads the upstream handoff. He must complete the
    remaining producer gates and deliver the exact approved release or root
    gitlink with the immutable Story 8.11 packet, including qualified backend,
    persisted Server proof and package provenance. Record G5 approval through
    the [current EventStore PR/CI approval process](https://github.com/Hexalith/Hexalith.EventStore/blob/67c5bb9bd1e503534ae31835d255b519c7de4c90/_bmad-output/planning-artifacts/prd.md#L231-L232).
    Amelia (Parties Developer) and Murat (Test Architect) own the Parties-side
    handoff. Recheck the approved identity and record the I2/I19a policy-hook
    and applicable custody decisions through I20, plus the dual-provider I8
    proofs, in the matrix before changing readiness.
  - **Exit proof and retention.** Require protected/redacted/legacy and snapshot
    compatibility, typed-unreadable and retry/circuit behavior, no-leak
    diagnostics, Art.20 export, Art.30 processing records, truthful erasure
    certificates/reports, and an exercised switch-back after real v2 writes.
    Local-only passes do not qualify. Retain the local provider, all 18 MOVE and
    5 KEEP files, the adapter, local DI selection, and compatibility harness.
    Production KMS qualification remains a separate release gate.
  - **Downstream.** Story 8.8 (Runtime-boundary cleanup) waits on 8.7 and
    its own replacement, topology/publish, switch-back, and AppHost/legacy MCP
    retirement gates.
    Story 8.9 (UI consolidation) waits on 8.8 and its own FrontComposer G4
    owner evidence, UI parity, and rollback gates. Keep their local fallbacks.
    No implementation, re-slice, status transition, or Epic 8 reopening.

**Remaining-work context**

Epic 8 is post-MVP maintenance (Class C). Parties keeps domain behavior and
moves shared mechanics to their platform owners. Story 8.10 and Epic 8 closed
with five accepted deferrals. Stories 8.7–8.9 remain blocked on their owners’
prerequisites. The architecture spine binds each subsequent migration to
evidence that it preserves GDPR, projection and contract behavior before a
rollback surface can be removed. [Sprint status](../../archive-v6/sprint-status.yaml)

**Assumptions**

- The G-row platform APIs (G4/G5/G6) land under their EventStore/FrontComposer
  owners as recorded in the 8.3 matrix; capability order follows spine §5.

**Decision status and open questions**

- **OQ-1 · Freshness.** I10 assigns the versioned freshness grammar, including
  `ProjectionVersion`, to EventStore.Contracts when G6 becomes available.
  Consumers use the existing Parties compatibility mapping until then.
- **OQ-2 · Memories cleanup.** I19 classifies the party-memory mapping inventory
  as an operational ledger that survives projection rebuilds. DW-81 records the
  shipped conditional operations on `IReadModelStore`. The owner decision on
  this storage interface and the I20-approved consistency tests are still due
  before a migration relies on them.
  [DW-81 evidence](../../deferred-work-archive.md) · [Approval table](evidence/story-8-3-platform-api-prerequisite-matrix.md)
- **OQ-3 · Production custody.** GATE-KMS remains unverified. Before processing
  real regulated EU personal data, the deployment owner must prove rejection
  of ephemeral storage outside Development and replay with durable keys after
  host replacement and on a second replica. I7/I8 also require verified erasure
  through committed terminal state and refusal of retired key versions across
  replicas. I19 classifies projection and operational records. The per-party
  key provider holds authoritative secrets and wrapping metadata. Before a
  provider migration, the custody and storage owners must record the applicable
  I19 disposition and consistency tests through I20 alongside I8/GATE-KMS.
  That disposition is pending. Story 8.7 retains its G5 prerequisite and rollback.
  [Deployment gate](../../parties-ui-prd/parties-ui-prd.md#deployment-gates) · [Erasure qualification](../../sprint-change-proposal-2026-11-20/sprint-change-proposal-2026-11-20.md)
- **OQ-4 · AppHost cutover.** The first R16 or R17 activation must record
  one I20 decision for both. Demonstrate that the successor can read
  predecessor payloads and cursors, or specify the invalidation window and
  observable failure. The second activation inherits that decision.
- **OQ-5 · Approvals.** I20 defines the mechanism for I1a, I2, I5 and I18.
  The Story 8.3 row must give the decision, artifact, named accountable human
  and date, recorded by that human or the reviewer gate. Each pending row
  gates its corresponding action.

**Evidence crosswalk**

These links preserve existing acceptance and rollback gates. A story reference does not discharge a deferral or reopen Epic 8.

| Requirement | Existing story or owner | Evidence |
| --- | --- | --- |
| R14 | [Story 8.10](tickets/story-final-readiness-documentation-and-retirement-gate-plan.md) | [Closure receipts](../../tests/test-summary.md) |
| R15 | [Story 8.6](tickets/story-projection-and-query-sdk-migration-plan.md) | [DW-96](../../deferred-work.md#dw-96-resolve-or-supersede-story-86-residual-review-debt) |
| R16 | [Story 8.7](tickets/story-data-protection-extraction-plan.md) | [DW-97](../../deferred-work.md#dw-97-complete-story-87-data-protection-extraction) |
| R17 | [Story 8.8](tickets/story-client-mcp-apphost-build-and-deploy-cleanup-plan.md) | [DW-98](../../deferred-work.md#dw-98-complete-story-88-runtime-boundary-cleanup) |
| R18 | [Story 8.9](tickets/story-ui-frontcomposer-and-fluent-consolidation-plan.md) | [DW-99](../../deferred-work.md#dw-99-complete-story-89-frontcomposer-ui-consolidation) |
| R19 | External platform operations | [Owner handoff DW-11](../../deferred-work.md#dw-11-deliver-the-external-runtime-deployment-handoff) |

- Parked: R19 — no Parties ticket. The external owner retains its independent deployment and rollback acceptance gates.
