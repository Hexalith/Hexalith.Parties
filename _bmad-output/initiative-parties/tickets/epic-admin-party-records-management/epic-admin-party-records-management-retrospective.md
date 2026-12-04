---
epic: 2
---

# Epic 2 Retrospective: Admin - Party Records Management

Project: parties<br>
Facilitator: Amelia (Developer)<br>
Project Lead: Administrator<br>
Mode: YOLO autonomous retrospective, synthesized from sprint status, story records, dev notes, reviews, architecture, and brownfield docs.

## Epic Summary

Epic 2 delivered the Admin records-management workflow inside the existing `Hexalith.Parties.AdminPortal` RCL and embedded it through `parties-ui`:

- AdminPortal route discovery, Admin policy protection, and Admin-only navigation.
- Debounced server-driven list search with type/active filters, paging, last-known stale/degraded rendering, and recoverable empty state.
- Full party detail with responsive phone sheet behavior, privacy-preserving erased/gone states, state badge/freshness semantics, and focus restore.
- Protected create/edit routes with route-id-authoritative update commands, safe validation mapping, optimistic accepted-processing status, and related-party picker binding.
- Picker Fluent 2 token migration and input-owned WAI-ARIA combobox behavior with bounded `party-selected` event details.

Sprint status showed all five Epic 2 stories as `done`. The `epic-2` aggregate status was still `in-progress`; this retrospective treats the story set as complete and updates the aggregate status to `done`.

## Participants

- Amelia (Developer): facilitation and implementation synthesis.
- Alice (Product Owner): product and acceptance perspective.
- Winston (Architect): architecture consistency and forward dependency review.
- Murat (Test Architect): quality, gates, and residual risk.
- Paige (Technical Writer): documentation verification.
- Administrator (Project Lead): represented through autonomous decisions based on artifacts.

## Delivery Metrics

- Stories completed: 5/5.
- Retrospective status before this run: `optional`.
- Prior retrospective: Epic 1 retrospective found and cross-checked.
- Production incidents in story records: none recorded.
- Quality outcome: each story reached `done` after implementation and review; stories 2.2, 2.3, 2.4, and 2.5 included review-time fixes before approval.

## What Went Well

- The team followed the readiness correction to reuse and enhance `PartiesAdminPortal.razor` instead of creating parallel list/detail/GDPR pages. This avoided duplicated Admin state and kept route/auth behavior concentrated.
- Route-level security stayed layered: `AuthorizeRouteView`, `[Authorize(Policy = "Admin")]`, AdminPortal internal authorization, safe route-id validation, and no-data-call guards were preserved across browse, detail, create, edit, and GDPR routes.
- The Admin list moved from a partial browse surface to a real operator workflow: debounced search, combined type/active filters, stable server paging, stale last-known rows, keyboard row activation, and recoverable empty states.
- The create/edit story added the only genuinely net-new Admin records surface while respecting the typed client/EventStore gateway boundary and route-id authority.
- The picker work completed the D11/UX-DR7 debt in the right package. AdminPortal kept embedding the picker instead of forking picker internals.
- Test coverage grew in the right places: bUnit for component contracts, direct xUnit executable fallback for sandbox/MTP limits, Playwright typecheck and specs for browser behavior, and guardrail tests for transport/privacy boundaries.

## Challenges

- Planning architecture still sketched separate `PartiesListPage.razor`, `PartyDetailPage.razor`, and `PartyGdprPage.razor` files while live code and readiness analysis required reuse of `PartiesAdminPortal.razor`. Story files had to repeatedly restate this correction.
- Shared `PartyStateBadge` and `DataFreshnessIndicator` primitives still live in the UI host. AdminPortal avoided an RCL -> host reference by implementing local equivalent semantics with drift tests, but this is not a clean long-term sharing model.
- Local browser verification remains environment-blocked. Playwright specs and typecheck were added, but Kestrel socket binding failed in this sandbox, so actual browser runs remain CI/environment verification items.
- Package-fixture and full solution checks were partly blocked by NuGet audit/network or pre-existing package warnings outside the Epic 2 surface. Focused builds and direct test executables passed where the environment allowed.
- Story File Lists drifted more than once, especially around E2E fixtures, UI specimen routes, and automation artifacts. Reviews caught and corrected the records, but this was a repeated process issue.

## Previous Retrospective Follow-Through

| Epic 1 action | Epic 2 evidence | Status |
|---|---|---|
| Decide how AdminPortal consumes status/freshness primitives without referencing the UI host. | AdminPortal kept host-agnostic and added local badge/freshness semantics plus tests preventing drift. A shared package decision remains useful later. | Completed for Epic 2, architecture follow-up remains |
| Remove or supersede the temporary host `/admin` stub. | Story 2.1 redirected `/admin` to `/admin/parties` and removed the "coming soon" placeholder. | Completed |
| Treat `ProjectionFreshnessMetadata` as the primary degraded signal. | Stories 2.2 and 2.3 rendered stale/degraded last-known list/detail content through freshness semantics. | Completed |
| Keep bUnit local contracts and CI Playwright browser gate. | bUnit/direct xUnit coverage expanded; Playwright specs and typecheck added. Runtime browser execution is still environment-bound. | Completed with environment caveat |
| Add review checklist for File List, Debug Log, and git status agreement. | Reviews caught File List drift in multiple stories and fixed it before approval. The recurrence shows the checklist needs stronger pre-review enforcement. | In progress |
| Verify live OIDC role claims in a suitable environment. | No Epic 2 story evidence found for live OIDC role-claim verification. | Not addressed |
| Update durable docs after implementation. | Epic 2 retrospective ran a doc/code audit and updated verified stale docs. | Completed |

## Key Lessons

1. Readiness corrections need to be promoted into durable planning docs when implementation proves them, not repeated manually in every story.
2. RCL boundaries matter. Avoiding AdminPortal -> UI host references preserved package direction, but shared UI primitives need a neutral ownership decision before more RCLs reuse them.
3. Server-driven search must carry filters into the query/client contract. Client-side filtering would have broken paging/count semantics and privacy expectations.
4. Browser behavior should be covered with Playwright specs even when local execution is blocked, but story records must clearly separate typecheck/spec discovery from actual browser runtime evidence.
5. Route-id authority, bounded event details, and safe validation mapping are reusable patterns for future regulated forms.

## Next Epic Preview: Epic 3 Admin - GDPR / DPO Operations

Epic 3 builds directly on Epic 2 Admin records management:

- Story 3.1 uses the existing `/admin/parties/{id}/gdpr` route and `PartyGdprOperationsPanel`.
- Stories 3.2-3.4 rely on the Admin detail/GDPR route, state badge/freshness semantics, typed-name/destructive-action patterns, safe validation/status mapping, and `IAdminPortalGdprClient`.
- Story 3.5 remains an approval-gated EventStore contract story for erasure certificate and retry verification.
- Story 3.6 consumes the D7 contract when available and must degrade cleanly while it is unavailable.

Dependencies from Epic 2 are solid: Admin route embedding, browse/detail, create/edit, and picker integration are complete. The major Epic 3 dependency that is not solved by Epic 2 is the D7 backend contract.

## Significant Discoveries Affecting Epic 3

1. The architecture document's file-level AdminPortal tree was stale for Epic 2 implementation reality.
   Impact: Epic 3 should continue reusing the existing AdminPortal route/component structure unless a dedicated refactor story deliberately changes it.

2. AdminPortal command/query adapters now include create/edit command methods and filtered search.
   Impact: API docs and generated inventory needed updates so future stories use the actual adapter surface instead of injecting lower-level clients directly into Razor components.

3. The picker public contract has changed from "basic custom element selector" to a full active-descendant combobox.
   Impact: Future forms should rely on the picker package contract and bounded `party-selected` event rather than adding local keyboard or DOM-event workarounds.

4. Erasure verification is still blocked by the EventStore D7 contract.
   Impact: Epic 3 can implement most DPO operations, but verification report completion requires explicit cross-submodule approval and backend work.

## Action Items

| Category | Action | Owner | Success Criteria |
|---|---|---|---|
| Architecture | Decide whether shared state/freshness UI primitives move to a neutral package or remain duplicated with drift tests. | Winston (Architect) | ConsumerPortal/Epic 4 stories have a clear reuse path without referencing `Hexalith.Parties.UI` from RCLs. |
| Process | Add a pre-review story-record check that compares File List and Debug Log against `git status` and touched files. | Amelia (Developer) | Future story reviews do not need File List reconciliation fixes. |
| QA | Keep Playwright specs for Admin and picker behavior, and make CI/browser runtime evidence explicit when local socket binding blocks execution. | Murat (Test Architect) | Story records distinguish typecheck/spec discovery from executed browser tests. |
| Product/Architecture | Confirm D7 EventStore contract approval before starting Story 3.5 or treating Story 3.6 as fully implementable. | Alice (Product Owner) + Winston (Architect) | Epic 3 plan clearly marks D7 approval state and fallback behavior. |
| Documentation | Keep generated docs synchronized with proven Epic 2 implementation reality. | Paige (Technical Writer) | Durable docs describe actual AdminPortal routes, API signatures, project counts, and picker behavior. |
| Operations | Verify live OIDC Admin/Consumer role claims in the first environment that supports interactive login. | Amelia (Developer) + Winston (Architect) | Role landing and Admin route authorization are proven against real claim shape or config is adjusted. |

## Readiness Assessment

Testing and quality: Focused AdminPortal, Picker, UI, Client, and related tests passed where executable in the sandbox. Playwright runtime execution remains blocked locally by socket permissions, but specs and typecheck were added.

Deployment: No Epic 2 deployment topology change was required. `parties-ui` remains a non-Dapr Blazor Server UI/BFF workload.

Stakeholder acceptance: No separate stakeholder acceptance notes were found. Acceptance is inferred from story status, review approval, and sprint-status completion.

Technical health: Epic 2 is ready for Epic 3 with clear carry-forward decisions: D7 approval, shared primitive ownership, stronger story-record hygiene, and environment-specific browser verification.

## Documentation Verification

Documents proposed for review based on Epic 2 implementation learnings:

- `README.md`
- `docs/api-contracts.md`
- `docs/component-inventory.md`
- `docs/source-tree-analysis.md`
- `docs/architecture.md`
- `docs/index.md`
- `docs/project-overview.md`
- `docs/frontend/party-picker.md`
- `docs/kubernetes-deployment-architecture.md`
- `docs/deployment-guide.md`
- `docs/getting-started.md`

Verified updates applied:

- `README.md`: added AdminPortal RCL to key features and project structure.
- `docs/api-contracts.md`: updated `SearchPartiesAsync` for optional type/active filters and documented AdminPortal's filtered search usage.
- `docs/component-inventory.md`: updated source/test project counts, added `Hexalith.Parties.UI`, added `CreateEditPartyPage.razor`, documented AdminPortal create/edit and D7 verification status, and updated picker combobox behavior.
- `docs/source-tree-analysis.md`: updated source/test project counts, added `Hexalith.Parties.UI`, and updated AdminPortal component/service notes.
- `docs/architecture.md`: updated integration surfaces and project counts to include `parties-ui`.
- `docs/index.md`: updated project/test/file counts.
- `docs/project-overview.md`: clarified that AdminPortal GDPR verification remains gated by the pending D7 EventStore contract.

Discarded proposed updates:

- `docs/frontend/party-picker.md`: already matched the Fluent 2 token mapping, active-descendant combobox behavior, bounded `party-selected` detail, and host responsibilities.
- `docs/kubernetes-deployment-architecture.md`, `docs/deployment-guide.md`, and `docs/getting-started.md`: already matched the `parties-ui` deployment topology, OIDC secret handling, no-Dapr UI status, and production KMS prerequisite.

## Commitments

- Do not start Story 3.5 without explicit cross-submodule approval for the EventStore D7 contract.
- Do not create duplicate Admin list/detail/GDPR pages unless a refactor story deliberately replaces the current `PartiesAdminPortal.razor` behavior.
- Do not make AdminPortal or future ConsumerPortal RCLs reference `Hexalith.Parties.UI` just to consume host-owned primitives.
- Do not treat Playwright typecheck/spec discovery as browser execution evidence.
- Do not process real EU personal data until the production KMS prerequisite is satisfied.
