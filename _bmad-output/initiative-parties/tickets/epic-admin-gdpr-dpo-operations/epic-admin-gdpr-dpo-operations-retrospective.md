---
epic: 3
---

# Epic 3 Retrospective: Admin - GDPR / DPO Operations

Project: parties<br>
Facilitator: Amelia (Developer)<br>
Project Lead: Administrator<br>
Mode: YOLO autonomous retrospective, synthesized from sprint status, story records, dev notes, reviews, architecture, brownfield docs, and implementation code.

## Epic Summary

Epic 3 delivered the Admin GDPR/DPO workflow inside the existing `Hexalith.Parties.AdminPortal` RCL:

- Direct `/admin/parties/{id}/gdpr` route and safe detail-to-GDPR navigation.
- Typed-name erasure confirmation with in-memory comparison and neutral accepted-processing copy.
- Restrict/lift processing and record/revoke consent with single in-app confirmations.
- Art.20 JSON export and Art.30 bounded processing-record display, including erased/gone terminal route support.
- D7 erasure-certificate and verification-retry backend contract.
- Bounded erasure-verification report UI consuming the D7 contract.

Sprint status showed all six Epic 3 stories as `done`. The epic aggregate status and retrospective status were updated to `done`.

## Participants

- Amelia (Developer): facilitation and implementation synthesis.
- Alice (Product Owner): product and acceptance perspective.
- Winston (Architect): architecture and boundary review.
- Murat (Test Architect): quality, automation evidence, and residual risk.
- Paige (Technical Writer): documentation verification.
- Administrator (Project Lead): represented through autonomous decisions based on artifacts.

## What Went Well

- The team kept the GDPR work in the existing AdminPortal route and `PartyGdprOperationsPanel`, avoiding duplicate page state and lower-level Razor client calls.
- Privacy constraints became stronger across the epic: typed-confirm values stayed in component memory, raw problem details and correlations were bounded, export filenames ignored server names, and processing records rendered stable metadata only.
- The D7 backend story found a simpler approved route than the original assumption: `GetErasureCertificate` uses the existing projection-query actor seam and retry uses the EventStore command path, so no EventStore submodule route or DAPR ACL expansion was needed.
- Review fixes were high-value and specific: stale dialog cleanup, pending-erasure mutation guards, bounded consent ledger rendering, stale export/correlation cleanup, capability fallback, 501 mapping, and certificate fallback behavior.
- Focused validation was consistent: AdminPortal, Client, Parties, DeployValidation, UI builds or direct xUnit assemblies passed where applicable; Playwright typecheck and discovery passed.

## Challenges

- Several planning docs still described D7 as pending stubs after implementation completed it, which would mislead future Epic 4/5 work unless corrected.
- Local `dotnet test` and Playwright runtime execution remained blocked by local IPC/socket permissions. The team worked around this with focused builds, direct xUnit v3 assemblies, TypeScript typecheck, and Playwright discovery, but browser runtime proof remains environment-bound.
- Full solution validation continued to hit unrelated sibling/submodule packaging warnings in `Hexalith.PolymorphicSerializations`, so story evidence had to stay focused and explicit.
- GDPR state is broad and easy to regress. Multiple review fixes involved stale operation state after party, tenant, capability, or erasure-status changes.
- The shared `StatusKind`/freshness primitive ownership question remains relevant for ConsumerPortal; AdminPortal stayed host-agnostic with local tested behavior.

## Previous Retrospective Follow-Through

| Epic 2 action | Epic 3 evidence | Status |
|---|---|---|
| Decide shared state/freshness primitive ownership. | AdminPortal continued using local tested mappings and avoided referencing `Hexalith.Parties.UI`. Neutral shared ownership is still a forward decision for ConsumerPortal. | In progress |
| Strengthen story-record hygiene. | Story file lists and review records were updated after review fixes, but drift recurred around automation artifacts. | In progress |
| Keep Playwright evidence explicit. | Every story separated typecheck/spec discovery from blocked browser runtime execution. | Completed |
| Confirm D7 approval before implementation. | Story 3.5 recorded approval and then chose the projection-query actor route. | Completed |
| Keep durable docs synchronized. | This retro verified docs against code and updated only confirmed mismatches. | Completed |
| Verify live OIDC role claims. | No Epic 3 story evidence found for live OIDC role-claim verification. | Not addressed |

## Key Lessons

1. Existing seams were enough for D7. The approved implementation used `PartyDetailProjectionQueryActor` plus the command domain service path instead of broadening EventStore or DAPR routing.
2. GDPR UI correctness depends on stale-state hygiene. Party, tenant, capability, erasure-status, and cancellation guards need regression tests around every operation that can outlive its initiating context.
3. Bounded display rules need to be tested at the component and fixture levels. Consent ids, channel ids, operator ids, server filenames, and certificate details can leak unless tests pin the intended surface.
4. Environment-blocked browser execution must be recorded precisely. Typecheck and spec discovery are useful evidence, but they are not browser runtime proof.
5. Planning assumptions need a cleanup pass after implementation. The D7 contract changed from "pending stubs" to implemented projection-query/command behavior.

## Next Epic Preview: Epic 4 Consumer - Identity Binding & My Profile

Epic 4 depends more on identity binding and self-scope than on Epic 3's Admin DPO work:

- Story 4.1 must decide the consumer identity to `party_id` binding mechanism and record it in an ADR.
- Story 4.2 implements the chosen provisioning mechanism.
- Story 4.3 stands up `Hexalith.Parties.ConsumerPortal`.
- Stories 4.4 and 4.5 use only `ISelfScopedPartiesClient` for own-profile view/edit.

Epic 3 leaves the Admin GDPR foundation solid for future Consumer privacy work, especially export/records/erasure semantics, but it does not resolve the Consumer binding decision.

## Action Items

| Category | Action | Owner | Success Criteria |
|---|---|---|---|
| Architecture | Record the Epic 4 binding decision before implementing ConsumerPortal flows. | Winston (Architect) | Story 4.2 criteria reference a concrete ADR and no binding mechanism remains open. |
| Architecture | Decide whether shared status/freshness UI primitives move to a neutral package or stay duplicated with drift tests. | Winston (Architect) + Amelia (Developer) | ConsumerPortal can reuse or mirror the behavior without referencing `Hexalith.Parties.UI` from an RCL. |
| QA | Keep the evidence split explicit for browser automation. | Murat (Test Architect) | Story records distinguish focused builds, direct xUnit runs, Playwright discovery, and browser runtime execution. |
| Process | Add a pre-review artifact check for File List, Debug Log, and automation files. | Amelia (Developer) | Story review no longer needs repeated File List reconciliation. |
| Operations | Verify live Admin/Consumer OIDC role and `party_id` claim shapes in an environment that supports interactive login. | Amelia (Developer) + Winston (Architect) | Role landing, Admin authorization, Consumer fail-closed binding, and self-scope are proven against actual claims. |
| Documentation | Keep D7 and GDPR Admin docs aligned with the completed implementation. | Paige (Technical Writer) | Durable docs describe certificate query, retry command, and bounded report behavior accurately. |

## Readiness Assessment

Testing and quality: Focused builds and direct xUnit evidence passed for the changed surfaces recorded in the story files. Local `dotnet test` and Playwright runtime remain blocked by environment IPC/socket permissions, while Playwright typecheck and discovery passed.

Deployment: No new public Parties endpoint, EventStore submodule route, or DAPR ACL expansion was introduced for D7. Existing deployment and access-control docs remain valid.

Stakeholder acceptance: No separate stakeholder acceptance record was found. Acceptance is inferred from all Epic 3 stories reaching `done` after implementation and review.

Technical health: Epic 3 is complete from a story perspective. Main carry-forward risks are Consumer identity binding, shared UI primitive ownership, live OIDC claim verification, and browser runtime evidence in a suitable environment.

## Documentation Verification

Documents proposed for review based on Epic 3 implementation learnings:

- `docs/api-contracts.md`
- `docs/architecture.md`
- `docs/component-inventory.md`
- `docs/data-models.md`
- `docs/project-overview.md`
- `_bmad-output/initiative-parties/architecture/architecture.md`
- `_bmad-output/initiative-parties/archive-v6/epics.md`
- `README.md`
- `docs/gdpr-portability-export.md`
- `docs/gdpr-processing-activity-records.md`
- `docs/gdpr-erased-party-status.md`
- `docs/deployment-guide.md`
- `docs/kubernetes-deployment-architecture.md`

Verified updates applied:

- `docs/api-contracts.md`: replaced stale D7 stub language with the implemented certificate query and retry command paths.
- `docs/architecture.md`: updated the read-side query inventory and removed the obsolete AdminPortal GDPR stub discrepancy.
- `docs/component-inventory.md`: updated AdminPortal and query-actor descriptions to include erasure certificate/report support.
- `docs/data-models.md`: corrected `ProcessingActivityRecord` fields and documented `ErasureCertificate`.
- `docs/project-overview.md`: updated the Admin portal feature summary now that erasure verification is implemented.
- `_bmad-output/initiative-parties/architecture/architecture.md`: corrected D7 decision/status text to match the projection-query actor and command implementation.
- `_bmad-output/initiative-parties/archive-v6/epics.md`: corrected current-state D7 and `IAdminPortalGdprClient` notes while leaving the completed story acceptance text intact.

Discarded proposed updates:

- `README.md`: already matched the current high-level UI/BFF and AdminPortal structure; no verified D7-specific promise was present.
- `docs/gdpr-portability-export.md`, `docs/gdpr-processing-activity-records.md`, and `docs/gdpr-erased-party-status.md`: already matched the implemented export, records, and erased-party behavior.
- `docs/deployment-guide.md` and `docs/kubernetes-deployment-architecture.md`: already matched the deployment reality because D7 did not add `/query`, a public Parties route, or a DAPR ACL expansion.

## Commitments

- Do not add browser-visible EventStore or actor-host calls for GDPR operations.
- Do not make AdminPortal or ConsumerPortal reference `Hexalith.Parties.UI` just to reuse host-owned primitives.
- Do not treat Playwright discovery as browser runtime evidence.
- Do not store real personal data until a production KMS or equivalent key store is provisioned.
- Do not start ConsumerPortal implementation before the identity binding ADR is recorded.
