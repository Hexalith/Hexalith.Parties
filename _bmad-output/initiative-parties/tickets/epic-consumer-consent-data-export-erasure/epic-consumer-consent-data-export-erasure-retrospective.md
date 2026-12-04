---
epic: 5
---

# Epic 5 Retrospective: Consumer - Consent, Data Export & Erasure

Date: 2026-06-10
Project: parties
Facilitator: Amelia (Developer)
Project Lead: Administrator
Mode: YOLO autonomous retrospective

## Epic Summary

Epic 5 delivered the Consumer GDPR self-service surface:

- `/me/consent` now supports honest consent grant and withdrawal with default-Off consent, lawful-basis separation, optimistic save, bounded failure handling, and no caller-supplied party id.
- `/me/privacy` now supports self-scoped data export with machine-readable JSON, async-ready preparing/ready states, safe download behavior, and no browser-visible EventStore calls.
- `/me/privacy` now supports Consumer erasure request and cancellation with in-app confirmation, cancellable-until-start status, permanent-once-done copy, and bounded rejection handling.
- `/me/privacy` now shows a processing-transparency summary from self-scoped processing records with bounded audit metadata only and a `Manage all consent` link to `/me/consent`.

Sprint status shows 4 of 4 Epic 5 stories done:

| Story | Status |
|---|---|
| 5.1 My consent - grant / withdraw | done |
| 5.2 My data & privacy - export my data | done |
| 5.3 My data & privacy - request / cancel erasure | done |
| 5.4 My data & privacy - see what's processed about me | done |

## Participants

- Amelia (Developer): retrospective facilitator and implementation evidence review
- Alice (Product Owner): regulated-copy and user outcome lens
- Winston (Architect): boundaries, gateway, and contract review
- Murat (Test Architect): quality evidence and residual risk review
- Paige (Technical Writer): documentation impact review
- Administrator (Project Lead): autonomous approval authority for this YOLO run

## What Went Well

- The Epic 4 ConsumerPortal port/adapter rule held across all four stories. ConsumerPortal owns narrow caller-id-free ports; the UI host adapts them to `ISelfScopedPartiesClient`.
- Boundary tests scaled with each feature. Packaging and surface tests continued to forbid UI-host references, direct gateway clients, list/search, `PagedResult<>`, and party-id shaped ConsumerPortal APIs.
- Resource-backed regulated copy became the default implementation habit for consent, export, erasure, and processing transparency.
- Focused validation stayed reliable despite the local `dotnet test`/MTP wrapper issue. Story records consistently captured direct Release builds and compiled xUnit v3 executable runs.
- Senior reviews found high-value issues before completion: active consent withdrawal without a current channel, incomplete export fixture payloads, erasure authoritative-status reconciliation, terminal erasure status persistence, and unsafe processing-summary pass-through.

## Challenges

- Story 5.3 revealed a real backend contract gap. The planned request/status path could not support Consumer cancellation honestly; the implementation needed additive `CancelPartyErasure` and `PartyErasureCancelled` contracts plus authoritative `GetErasureStatus`.
- The same story showed that erasure status cannot be inferred only from `PartyDetail.IsErased`. Cancellable, in-progress, verified, and erased states need the erasure record store or equivalent lifecycle status source.
- The test wrapper remained noisy and misleading: it returned exit code 0 while printing repeated build-failure messages, and direct `dotnet test` still hit local handoff/socket limitations.
- Browser runtime proof for Playwright remained blocked by sandbox socket permissions. Typecheck and spec discovery passed, but runtime route proof could not bind Kestrel locally.
- File-list hygiene improved but did not become perfect. Story 5.3 review still had to add a touched validation test and story-automation artifact to the story File List.

## Previous Retrospective Follow-Through

| Epic 4 action | Epic 5 evidence | Status |
|---|---|---|
| Keep the ConsumerPortal port/adapter pattern for Epic 5 consent/privacy surfaces. | Stories 5.1-5.4 all added ConsumerPortal-owned ports and UI-host adapters; ConsumerPortal remained independent from `Hexalith.Parties.UI`. | Completed |
| Define the production hardening path for identity-binding persistence and IdP mutation. | Epic 5 did not add a production binding-store or real IdP mutation hardening story. | Not addressed |
| Add Epic 5 boundary tests before feature code expands. | Packaging, self-scope, adapter registration, and e2e route/spec-discovery tests expanded with each story. | Completed |
| Tighten File List and generated-output scan checks before review. | `bin`/`obj` scan exclusions held, but Story 5.3 still needed File List correction during review. | In progress |
| Verify live OIDC role and `party_id` claim shapes. | Static topology and route tests exist; no live interactive OIDC verification record was found. | Not addressed |
| Keep durable docs aligned with the implemented ConsumerPortal/self-scope boundary. | This retrospective triggered a post-implementation documentation audit. | In progress |

## Key Lessons

1. ConsumerPortal ports are the right long-term pattern. They kept the RCL independent while allowing self-scoped BFF enforcement and focused UI tests.
2. Privacy UX often exposes missing backend semantics. Cancellation needed a real command and status source; pretending request/status was enough would have produced misleading copy.
3. "Bounded metadata only" needs adapter enforcement, not just UI restraint. Story 5.4 fixed unsafe processing-summary pass-through by dropping unsafe backend summaries before they reached the RCL.
4. Fixture fidelity matters. The export fixture needed a complete portability package to prove the browser path would map to ready instead of transient failure.
5. Authoritative reconciliation must win over optimistic assumptions. Story 5.3 fixed cancellation mapping so the UI preserves refreshed pending status unless the backend proves the request is active/cancelled.

## Action Items

| Category | Action | Owner | Success criteria |
|---|---|---|---|
| Architecture | Document `CancelPartyErasure`, `PartyErasureCancelled`, and authoritative `GetErasureStatus` as implemented GDPR contracts. | Winston (Architect) + Paige (Technical Writer) | Durable API/architecture docs match the implemented client, query actor, contract snapshot, and erasure lifecycle code. |
| Product/Architecture | Create a follow-up story or ADR for production identity-binding persistence and real IdP mutation hardening. | Alice (Product Owner) + Winston (Architect) | Production Consumer onboarding has an explicit persistence and reconciliation design before real-user rollout. |
| QA | Keep using compiled xUnit v3 executables for focused evidence while investigating the local `dotnet test`/MTP wrapper behavior separately. | Murat (Test Architect) | Future story records distinguish reliable focused executable evidence from wrapper limitations. |
| QA | Add an environment-capability note for Playwright runtime proof when sandbox socket binding is unavailable. | Murat (Test Architect) + Amelia (Developer) | E2E evidence clearly separates typecheck/spec discovery from browser runtime proof. |
| Process | Add a pre-review File List check that compares touched files to the story File List before status moves to review. | Amelia (Developer) | Review no longer finds omitted source/test/artifact files in story records. |
| Documentation | Audit README, architecture, API, component inventory, and configuration docs against Epic 5 implementation. | Paige (Technical Writer) | Only verified discrepancies are updated; matching docs are left unchanged. |

## Technical Debt And Residual Risk

- Production identity-binding persistence and IdP mutation remain a production-hardening gap carried forward from Epic 4.
- Runtime Playwright proof is environment-blocked in this sandbox; route/spec coverage exists, but browser execution still needs a socket-capable environment.
- Full-solution build still has unrelated submodule/package warning-as-error issues noted in Story 5.2; Epic 5 focused builds were green.
- The local `dotnet test`/MTP path remains unreliable for this environment, so story evidence depends on direct builds and compiled xUnit v3 executables.

## Next Epic Preparation

No Epic 6 definition was found in the planning artifacts or sprint-status file. Before the next epic starts:

- Close or explicitly schedule production identity-binding hardening.
- Carry forward the ConsumerPortal port/adapter rule for any new Consumer surface.
- Treat new GDPR user promises as backend-contract checks first, not only UI copy changes.
- Keep resource-backed copy and one-status-source tests as entry criteria for privacy features.

## Readiness Assessment

Testing and quality: Focused Release builds and compiled xUnit v3 executable runs passed across the changed ConsumerPortal, UI, Contracts, Client, Server, gateway, and story-specific tests recorded in the story files. `dotnet test`/MTP and Playwright browser runtime remained environment-limited.

Deployment: No Epic 5 deployment evidence was found in story records. This retrospective treats Epic 5 as story-complete and implementation-validated, not independently production-deployed.

Stakeholder acceptance: No external stakeholder acceptance record was found. Product acceptance is inferred from completed story reviews and regulated-copy acceptance criteria.

Technical health: The most significant discovered gap, cancelable erasure, was fixed with additive contracts and status-store backed reads. No remaining critical implementation blocker was identified in story reviews.

## Significant Discoveries

Epic 5 changed the durable architecture in one important way:

- Consumer erasure cancellation required a real additive backend contract (`CancelPartyErasure` command and `PartyErasureCancelled` event) rather than reusing `LiftRestriction` or relying only on request/status reads.
- `GetErasureStatus` needed to return authoritative pending and lifecycle status, not just derive terminal erased state from `PartyDetail`.

These are documentation-impacting implementation learnings and were added to the post-retrospective documentation audit.

## Documentation Candidates For Verification

The following docs may need updates based on Epic 5 learnings:

- `README.md`
- `docs/project-overview.md`
- `docs/architecture.md`
- `docs/api-contracts.md`
- `docs/component-inventory.md`
- `_bmad-output/initiative-parties/architecture/architecture.md`
- Configuration/deployment docs

Each candidate must be checked against the actual implementation before editing. Proposed updates are discarded where code and docs already match.

## Documentation Verification Results

| Document | Verification against implementation | Result |
|---|---|---|
| `README.md` | The source now includes implemented `/me/consent` and `/me/privacy` consent, export, erasure, and processing surfaces, while README described ConsumerPortal as profile/edit only. | Updated ConsumerPortal feature and source-tree wording. |
| `docs/project-overview.md` | Same discrepancy: ConsumerPortal implementation now covers consent/privacy beyond profile/edit. | Updated overview timestamp note and ConsumerPortal feature description. |
| `docs/architecture.md` | Code shows `PartyDetailProjectionQueryActor` supports `GetErasureStatus`; `IConsumerPrivacy*` ports and `IConsumerConsentClient` exist; docs described only profile/edit own-data scope and omitted `GetErasureStatus`. | Updated query path, Consumer own-data scope, and source-tree wording. |
| `docs/api-contracts.md` | `IAdminPortalGdprClient` includes `CancelErasureAsync`; `HttpAdminPortalGdprClient` posts `CancelPartyErasure` and `GetErasureStatus`; docs omitted the command/query and described status as derived from `PartyDetail`. | Updated command list, query table, and GDPR client description. |
| `docs/component-inventory.md` | Component and port inventory omitted implemented consent/privacy ports and pages. | Updated project role, query actor role, ConsumerPortal ports/components, and ConsumerPortal test coverage. |
| `_bmad-output/initiative-parties/architecture/architecture.md` | Planning architecture needed the Epic 5 implementation note and the new erasure cancellation/status contract. | Updated D5 GDPR operation list, added Epic 5 implementation note, and corrected ConsumerPortal test inventory. |
| Configuration/deployment docs | Epic 5 did not add package versions, DAPR ACLs, public endpoints, deployment manifests, KMS settings, or environment variables. Code changes stayed within existing EventStore gateway and UI-host adapter paths. | No update needed; proposed config/deployment updates discarded. |

## Commitments

- Keep ConsumerPortal independent from the UI host and direct gateway clients.
- Keep Consumer self-service methods no-caller-id at the RCL boundary.
- Do not describe erasure cancellation or status as implemented unless the docs mention the additive command/event and authoritative status query.
- Do not claim Playwright runtime proof when the environment only allowed typecheck/spec discovery.
- Do not start a new Consumer privacy surface without boundary, copy, and PII-filtering tests.
