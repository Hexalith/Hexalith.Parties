---
epic: 4
---

# Epic 4 Retrospective: Consumer - Identity Binding & My Profile

Project: parties<br>
Facilitator: Amelia (Developer)<br>
Project Lead: Administrator<br>
Mode: YOLO autonomous retrospective, synthesized from sprint status, story records, dev notes, reviews, architecture, brownfield docs, and implementation code.

## Epic Summary

Epic 4 delivered the Consumer identity-binding and profile foundation:

- Accepted ADR for Consumer identity to `party_id` binding.
- Admin-link identity-binding provisioning service, IdP party-attribute adapter seam, operator audit model, version checks, rollback on IdP update failure, and drift detection.
- `Hexalith.Parties.ConsumerPortal` RCL mounted under `/me*` with Consumer-policy route protection.
- Consumer My Profile view with self-scoped data access, freshness states, stale/degraded rendering, and erased-profile PII suppression.
- Consumer Edit My Profile with no-caller-id edit port, self-scoped write adapter, validation, optimistic accepted state, and view/edit prefill parity.

Sprint status showed all five Epic 4 stories as `done`. The epic aggregate status and retrospective status were updated to `done`.

## Participants

- Amelia (Developer): facilitation and implementation synthesis.
- Alice (Product Owner): product and acceptance perspective.
- Winston (Architect): architecture and boundary review.
- Murat (Test Architect): quality, automation evidence, and residual risk.
- Paige (Technical Writer): documentation verification.
- Administrator (Project Lead): represented through autonomous decisions based on artifacts.

## What Went Well

- The team closed the binding design before implementation. Story 4.1 converted an open AR-Gap-Binding risk into an accepted admin-link ADR and concrete Story 4.2 criteria.
- Runtime Consumer access stayed fail-closed. `PartyIdClaimResolver`, `RoleLandingRedirect`, `NoPartyBinding`, and `ISelfScopedPartiesClient` remained the core seams, and runtime access still depends on exactly one IdP-emitted `party_id` claim.
- ConsumerPortal avoided a dependency inversion. The RCL owns `IConsumerProfileDataClient` and `IConsumerProfileEditClient`; the UI host registers scoped adapters to the self-scoped accessor.
- Story 4.2 review found and fixed important consistency issues: reconciliation authorization, rollback when IdP writes fail, and retained audit history after relinking suspended or removed records.
- Profile UI implementation stayed privacy-conscious: erased self profiles short-circuit PII fields, error copy is generic, profile values are not logged, and edit values match the stored/viewed values until the user types.
- Focused validation evidence was strong: ConsumerPortal/UI builds and compiled xUnit v3 test executables passed across the profile and binding surfaces.

## Challenges

- The original Epic 4 planning text used `ISelfScopedPartiesClient.GetPartyAsync(myPartyId)`, but the implemented safer contract is `GetMyPartyAsync()` with no caller-supplied party id. Story 4.4 corrected implementation guidance; durable docs needed the same cleanup.
- The shared status/freshness primitive question remains only partially resolved. Epic 4 avoided crossing dependencies by using ConsumerPortal-local display components, but no neutral shared UI package was introduced.
- The identity-binding store and IdP adapter are MVP in-memory host services. That fits the current implementation surface, but production audit durability and real IdP mutation need a later hardening path before real users depend on it.
- The local test harness remains unreliable for `dotnet test`/MTP and Playwright browser runtime in this sandbox. The team used focused builds, compiled xUnit runs, Playwright typecheck, and spec updates, but browser execution was blocked by socket permission errors.
- Story file hygiene improved but still required review fixes for File List completeness and source scans that must exclude generated/build output.

## Previous Retrospective Follow-Through

| Epic 3 action | Epic 4 evidence | Status |
|---|---|---|
| Record the Epic 4 binding decision before implementing ConsumerPortal flows. | Story 4.1 created the accepted admin-link ADR and Story 4.2 derived implementation criteria from it. | Completed |
| Decide shared status/freshness primitive ownership. | ConsumerPortal did not reference the UI host; it used RCL-local display components and ports. A neutral shared package was not created. | In progress |
| Keep the evidence split explicit for browser automation. | Story records separated focused builds, compiled xUnit runs, Playwright typecheck, and blocked browser runtime. | Completed |
| Add a pre-review artifact check for File List, Debug Log, and automation files. | Review still found File List omissions in Stories 4.2 and 4.5, though they were fixed before done. | In progress |
| Verify live Admin/Consumer OIDC role and `party_id` claim shapes. | Static topology and route tests passed; no live interactive OIDC verification record was found. | Not addressed |
| Keep D7 and GDPR Admin docs aligned. | No Epic 4 regression found in D7/GDPR docs during this verification pass. | Completed |

## Key Lessons

1. For Consumer self-scope, API shape matters as much as policy. No-caller-id methods (`GetMyPartyAsync`, `UpdateMyProfileAsync`) make the safe path harder to misuse than a method that accepts `partyId`.
2. RCL independence can coexist with host-owned security. ConsumerPortal ports plus UI-host adapters kept package boundaries clean while preserving the BFF self-scope choke point.
3. Provisioning state must stay consistent with the IdP claim. Store-only records are audit/reconciliation evidence, not runtime access grants; rollback and drift tests are necessary.
4. Review is most valuable when it checks failure ordering and artifact hygiene. The highest-impact Epic 4 fixes were around IdP failure rollback, reconciliation authorization, alert semantics, and file lists.
5. Environment-limited tests need precise labels. Compiled xUnit success is useful evidence; Playwright typecheck is not browser runtime proof.

## Next Epic Preview: Epic 5 Consumer - Consent, Data Export & Erasure

Epic 5 builds directly on Epic 4:

- `/me/consent` and `/me/privacy` already exist as protected ConsumerPortal routes.
- `ISelfScopedPartiesClient` already exposes no-caller-id GDPR self-service methods for consent, erasure, export, restriction, and processing records.
- The same ConsumerPortal port/adapter pattern should be used for Epic 5 instead of exposing host or gateway clients directly to the RCL.
- Existing Admin GDPR clients and backend contracts are available, but Consumer copy and UI state must remain distinct from Admin/DPO behavior.

Main dependencies and risks:

- Live OIDC `party_id` claim verification remains unproven outside static topology tests.
- Identity-binding audit persistence and real IdP mutation are still MVP/in-memory.
- Browser runtime proof remains blocked in this sandbox.
- Consumer privacy copy must preserve Epic 4's one-status-source and PII-free error/tombstone discipline.

## Action Items

| Category | Action | Owner | Success Criteria |
|---|---|---|---|
| Architecture | Keep the ConsumerPortal port/adapter pattern for Epic 5 consent/privacy surfaces. | Winston (Architect) + Amelia (Developer) | Epic 5 ConsumerPortal code has no `Hexalith.Parties.UI` reference and no direct gateway client/list/search use. |
| Technical | Define the production hardening path for identity-binding persistence and IdP mutation. | Winston (Architect) | A follow-up story or ADR states the durable store and real Keycloak/tache adapter approach before production Consumer onboarding. |
| QA | Keep Playwright evidence labels precise. | Murat (Test Architect) | Story records distinguish typecheck/spec updates from browser runtime execution. |
| QA | Add Epic 5 boundary tests before feature code expands. | Murat (Test Architect) + Amelia (Developer) | Consent/privacy ports remain no-caller-id; ConsumerPortal cannot call list/search, direct query clients, or host services. |
| Process | Tighten File List and generated-output scan checks before review. | Amelia (Developer) | Review no longer finds missing source/test files or `bin`/`obj` scan drift. |
| Operations | Verify live OIDC role and `party_id` claim shape for bound and unbound Consumers. | Amelia (Developer) + Winston (Architect) | Bound Consumer reaches `/me`; unbound/empty/ambiguous binding reaches `NoPartyBinding`; Admin and Consumer nav never cross-render. |
| Documentation | Keep durable docs aligned with the implemented ConsumerPortal/self-scope boundary. | Paige (Technical Writer) | Published docs describe ConsumerPortal, profile ports, and no-caller-id self-scope accurately. |

## Preparation For Epic 5

Critical preparation:

- Use ConsumerPortal-owned ports for consent, export, erasure, and processing-record surfaces.
- Preserve `ISelfScopedPartiesClient` as the only Consumer gateway path.
- Keep Consumer GDPR copy resource-backed and separate from AdminPortal wording.
- Carry the one-status-source rule from Story 4.5 into consent, export, and erasure interactions.
- Keep erased/tombstone and error states PII-free.

Parallel preparation:

- Extend static guards to allow only the approved Epic 5 ConsumerPortal ports.
- Add e2e specs for `/me/consent` and `/me/privacy` while clearly marking browser runtime limits if the sandbox blocks web-server startup.
- Review production identity-binding persistence before any real user onboarding.

## Readiness Assessment

Testing and quality: Focused Release builds and compiled xUnit v3 executables passed for the changed ConsumerPortal and UI host surfaces. `dotnet test`/MTP remained unreliable in this sandbox, and Playwright browser runtime could not start Kestrel because of socket permission errors.

Deployment: Epic 4 did not add public actor-host endpoints, DAPR ACL expansion, browser bearer-token flow, or a `parties-ui` DAPR sidecar. Existing deployment shape remains valid.

Stakeholder acceptance: No separate stakeholder acceptance record was found. Acceptance is inferred from all Epic 4 stories reaching `done` after implementation and review.

Technical health: Epic 4 is complete from a story perspective. Carry-forward risks are live OIDC claim verification, production identity-binding persistence/IdP mutation, Playwright browser runtime proof, and continued artifact hygiene.

## Documentation Verification

Documents proposed for review based on Epic 4 implementation learnings:

- `_bmad-output/initiative-parties/architecture/architecture.md`
- `_bmad-output/initiative-parties/archive-v6/epics.md`
- `docs/architecture.md`
- `docs/component-inventory.md`
- `docs/project-overview.md`
- `docs/development-guide.md`
- `docs/index.md`
- `docs/source-tree-analysis.md`
- `docs/project-scan-report.json`
- `docs/api-contracts.md`
- `docs/deployment-guide.md`
- `docs/kubernetes-deployment-architecture.md`
- `README.md`

Verified updates applied:

- `_bmad-output/initiative-parties/architecture/architecture.md`: added the implemented ConsumerPortal port/adapter boundary and self-scope note.
- `_bmad-output/initiative-parties/archive-v6/epics.md`: corrected Story 4.4 and 4.5 wording from caller-supplied party-id/profile update wording to the implemented no-caller-id data/edit ports.
- `docs/architecture.md`: updated source/test project counts, added ConsumerPortal to integration surfaces/source tree, and documented Consumer own-data scope plus MVP identity-binding provisioning.
- `docs/component-inventory.md`: added ConsumerPortal source project, ConsumerPortal component inventory, and ConsumerPortal/e2e test coverage.
- `docs/project-overview.md`: added ConsumerPortal to integration/features and adopter-facing package list.
- `docs/development-guide.md`: added ConsumerPortal to the unit lane scope.
- `docs/index.md`: corrected project/test/e2e and source-file counts.
- `docs/source-tree-analysis.md`: added ConsumerPortal source/test/e2e layout and corrected solution/test/deploy tree summaries.
- `docs/project-scan-report.json`: minimally corrected stale project/test count fields while preserving the historical scan report.
- `README.md`: added ConsumerPortal to key features and project structure.

Discarded proposed updates:

- `docs/api-contracts.md`: no public API divergence found. Epic 4 added no public endpoint; Consumer profile reads/writes remain behind the existing EventStore gateway typed clients through the UI BFF.
- `docs/deployment-guide.md` and `docs/kubernetes-deployment-architecture.md`: no Epic 4 deployment topology change found. `parties-ui` remains a no-Dapr Blazor BFF behind ingress with OIDC secret wiring; no DAPR ACL or public backend route was added.

## Commitments

- Do not let ConsumerPortal reference `Hexalith.Parties.UI` to reach host services.
- Do not add caller-supplied party ids to Consumer self-service ports.
- Do not grant runtime Consumer access from the identity-binding store alone.
- Do not treat Playwright typecheck or spec generation as browser runtime proof.
- Do not start Epic 5 feature implementation by bypassing the ConsumerPortal port/adapter boundary.
