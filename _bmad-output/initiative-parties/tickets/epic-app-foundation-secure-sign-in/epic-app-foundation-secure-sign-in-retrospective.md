---
epic: 1
---

# Epic 1 Retrospective: App Foundation & Secure Sign-In

Project: parties<br>
Facilitator: Amelia (Developer)<br>
Project Lead: Administrator<br>
Mode: YOLO autonomous retrospective, synthesized from sprint status, story records, architecture, and implementation notes.

## Epic Summary

Epic 1 delivered the `parties-ui` foundation for the Parties UI initiative:

- `Hexalith.Parties.UI` Blazor Server host on FrontComposer + FluentUI.
- Host-owned OIDC sign-in with server-side tokens.
- Role-based landing and policy-gated Admin/Consumer navigation.
- Fail-closed `party_id` claim resolution and consumer self-scope access.
- Canonical `StatusKind` mapping, live-region split, freshness/reconcile primitives, shared domain components, accessibility guardrails, and Kubernetes deployment wiring.
- `parties-ui` production deployment manifests, ingress, OIDC secret handling, and production KMS prerequisite documentation.

Sprint status showed all ten Epic 1 stories as `done`. The `epic-1` aggregate status was still `in-progress`; this retrospective treats the story set as complete and updates the aggregate status to `done`.

## Participants

- Amelia (Developer): facilitation and implementation synthesis.
- Alice (Product Owner): product and acceptance perspective.
- Winston (Architect): architecture consistency and follow-up decisions.
- Murat (Test Architect): quality, gates, and residual risk.
- Paige (Technical Writer): documentation verification.
- Administrator (Project Lead): represented through autonomous decisions based on artifacts.

## Delivery Metrics

- Stories completed: 10/10.
- Retrospective status before this run: `optional`.
- Prior retrospective: none; Epic 1 is the first epic.
- Production incidents in story records: none recorded.
- Quality outcome: all stories reached `done` after review; several required review-time fixes or documentation corrections before approval.

## What Went Well

- The team consistently used architecture and project-context constraints as guardrails. Examples include Central Package Management, `TreatWarningsAsErrors`, no public API on the actor host, root-repository submodule under `references/` discipline, no browser tokens, and no Dapr sidecar on `parties-ui`.
- Security posture improved incrementally and defensibly: host-owned OIDC, server-side cookie session, role-policy routing, fail-closed `party_id` resolution, self-scoped consumer accessor, and host-side consumer policy building blocks.
- Testing evolved with the epic. The final stories had strong bUnit coverage, direct xUnit executable fallbacks for sandbox limitations, deploy validation tests, Playwright discovery/typecheck, and static secret/manifest validators.
- Reviews caught meaningful defects before completion: missing file-list entries, stale test counts, route authorization enforcement, skip-link target correctness, CI build ordering, destructive action empty-confirmation behavior, and secret-validation leakage risk.
- Deployment documentation and manifests were brought into alignment with the new `parties-ui` workload, including the 12-pod topology, non-Dapr UI workload, public UI ingress, OIDC secret reference, and production KMS gate.

## Challenges

- Several story records required post-implementation cleanup of File Lists and Debug Log test counts. This did not indicate behavioral defects in most cases, but it made review harder and increased reliance on git/story cross-checking.
- Local sandbox limits affected verification. `dotnet test` named-pipe creation, Kestrel socket binding, NuGet audit access, and full interactive Playwright execution were blocked in some runs, so agents had to use direct test executables, typecheck/discovery, static validation, and CI deferral.
- Scope boundaries had to be defended repeatedly. Examples: no live OIDC browser verification in sandbox, no profile write before later Consumer stories, no per-screen status remaps, no gateway request-path own-data enforcement before the gateway can carry an end-user principal, and no EventStore D7 contract without cross-submodule approval.
- Some implementation decisions exposed follow-up architecture work rather than code defects. The host-owned `StatusKind` map is not directly consumable by independent RCLs, and the degraded-header handler writes in an `IHttpClientFactory` handler scope rather than the Blazor circuit scope.

## Key Lessons

1. Review workflows should always reconcile git changes, story File Lists, and test-count claims before approval.
2. The UI host can safely provide cross-area foundations, but RCL consumption boundaries need explicit design before Epic 2 and later Consumer work.
3. Projection freshness metadata is the reliable degraded-state signal today; header relay into circuit state is only a building block until a per-circuit bridge exists.
4. Accessibility gates need both component-level tests and browser-level CI. Local sandbox failures should be recorded precisely without weakening the gate.
5. Production deployment security needs source-level validators, not just operator instructions; the OIDC secret and raw credential scanner fixes proved that.

## Previous Retrospective Follow-Through

No previous retrospective exists for Epic 0. This retrospective establishes the baseline action tracking habit.

## Next Epic Preview: Epic 2 Admin - Party Records Management

Epic 2 embeds and extends the `Hexalith.Parties.AdminPortal` RCL for Admin party records management:

- Story 2.1 mounts AdminPortal behind the `Admin` policy.
- Story 2.2 implements list/search/filter/paging with stale/degraded read behavior.
- Story 2.3 implements detail view and responsive behavior.
- Story 2.4 implements create/edit with validation and party-picker integration.
- Story 2.5 re-skins the party picker and adds full WAI-ARIA combobox semantics.

Dependencies on Epic 1:

- Host route authorization, role landing, and Admin policy are ready.
- `parties-ui` host, AppHost, deployment, and accessibility scaffolding are ready.
- Shared freshness, status, badge, and destructive-action primitives exist in the UI host.
- AdminPortal RCL exists, but Story 2 must account for route embedding, host stub removal, `AdditionalAssemblies`, and RCL access to shared UI state/mapping.

## Significant Discoveries Affecting Epic 2

1. `StatusKind` and shared domain components live in `Hexalith.Parties.UI`, while AdminPortal is an independent RCL.
   Impact: Epic 2 must decide whether to promote status/freshness primitives into a shared UI package or keep mapping at the host composition boundary. Direct RCL reference to the host would violate the intended package direction.

2. `DegradedResponseHeaderHandler` is not yet a live per-circuit degraded-state bridge.
   Impact: Epic 2 data screens should rely on `ProjectionFreshnessMetadata` first and should not assume the header accessor reflects gateway responses in the active Blazor circuit until a bridge is implemented.

3. Host-local `/admin` and `/me` stubs are temporary.
   Impact: Story 2.1 must remove or avoid duplicate `/admin` host routes when AdminPortal routes are added to the router.

4. Live OIDC role claim verification remains environment-dependent.
   Impact: The first environment capable of interactive login should verify the flat `roles` mapper and `RoleClaimType = "roles"` assumption.

5. The interactive Playwright a11y gate is CI-bound where local socket/framework-script limits prevent complete execution.
   Impact: Epic 2 should preserve the CI gate and add AdminPortal-specific bUnit coverage so local work still has useful feedback.

## Action Items

| Category | Action | Owner | Success Criteria |
|---|---|---|---|
| Architecture | Decide how Epic 2 RCL pages consume `StatusKind`, freshness, and shared domain components without referencing the UI host from AdminPortal. | Winston (Architect) | Story 2.1 or 2.2 records the chosen boundary and tests enforce it. |
| Technical | In Story 2.1, remove or supersede the temporary host `/admin` stub before adding AdminPortal routed pages. | Amelia (Developer) | No duplicate route conflict; Admin routes are protected by `AuthorizeRouteView` and `Admin` policy. |
| Technical | Treat `ProjectionFreshnessMetadata` as the primary degraded signal in Epic 2; defer or implement a circuit-safe degraded-header bridge only if a real screen needs it. | Amelia (Developer) | List/detail screens render stale/degraded last-known data without depending on handler-scope state. |
| QA | Keep bUnit as the local accessibility contract and CI Playwright as the browser-level gate. | Murat (Test Architect) | Epic 2 stories add component tests for each Admin screen and do not weaken the `ui-a11y` job. |
| Process | Add a story-review checklist item: File List, Debug Log counts, and git status must agree before status moves to `done`. | Amelia (Developer) | Future story reviews record no undocumented source/test files or stale pass counts. |
| Operations | Verify live OIDC role claims in the first suitable environment and document the observed claim shape. | Amelia (Developer) + Winston (Architect) | `Admin`/`TenantOwner` and `Consumer` route correctly through real login, or the mapper/config is adjusted. |
| Documentation | Update durable docs for the completed `parties-ui` host, UI test/a11y lane, and RCL boundary findings. | Paige (Technical Writer) | README, project overview, development guide, and planning architecture match code and implementation notes. |

## Preparation Tasks For Epic 2

- Confirm Story 2.1 embeds AdminPortal without duplicate routes and with policy protection enforced by `AuthorizeRouteView`.
- Decide status/freshness primitive ownership before Story 2.2 maps list states.
- Preserve degraded last-known behavior through `ProjectionFreshnessMetadata`.
- Add AdminPortal bUnit tests for authorization, route discovery, stale/degraded states, and XSS/PII guardrails.
- Keep deployment and KMS gates unchanged; Epic 2 must not process real EU personal data without the production KMS prerequisite being satisfied.

## Readiness Assessment

Testing and quality: Story-level automated evidence is strong. Full interactive browser verification remains CI/environment-dependent for Playwright and live OIDC.

Deployment: Kubernetes manifests, ingress, ServiceDefaults, OIDC secret reference, static validation, and deployment docs are in place for `parties-ui`.

Stakeholder acceptance: No separate stakeholder acceptance notes were found in the story files. Acceptance is inferred from story status, review approval, and sprint-status completion.

Technical health: Epic 1 is ready for Epic 2 with explicit carry-forward decisions for RCL boundaries, degraded-header bridging, temporary routes, live OIDC claim verification, and browser a11y execution.

## Documentation Verification

Documents proposed for review based on implementation learnings:

- `README.md`
- `docs/project-overview.md`
- `docs/development-guide.md`
- `_bmad-output/project-context.md`
- `_bmad-output/initiative-parties/architecture/architecture.md`
- `docs/kubernetes-deployment-architecture.md`
- `docs/getting-started.md`
- `deploy/k8s/README.md`

Verified updates applied:

- `README.md`: updated for `parties-ui`, local topology expectations, UI docs, project structure, and the corrected GDPR/KMS posture.
- `docs/project-overview.md`: updated the regenerated overview caveat, project counts, integration surfaces, and repository structure to include `parties-ui`.
- `docs/development-guide.md`: updated local run expectations, test lanes, Node/Playwright prerequisites, UI/e2e test coverage, and runtime configuration sections for `parties-ui`.
- `_bmad-output/project-context.md`: updated the GDPR notice guidance so persistent BMAD facts match the corrected README/KMS posture.
- `_bmad-output/initiative-parties/architecture/architecture.md`: added implementation-learning notes about host-owned status/freshness primitives and the degraded-header bridge.

Discarded proposed updates:

- `docs/kubernetes-deployment-architecture.md`: already matches the 12-pod, non-Dapr `parties-ui`, public ingress, OIDC secret, and production KMS gate.
- `docs/getting-started.md`: already documents 12 pods, `parties-ui`, OIDC secret, no Dapr annotations, and synthetic-data-only KMS gate.
- `deploy/k8s/README.md`: already documents `parties-ui`, public ingress, OIDC secret handling, non-Dapr status, and validator behavior.

## Commitments

- Do not begin Epic 2 implementation without carrying the RCL status/freshness boundary decision into the relevant story.
- Do not treat degraded headers as circuit-visible UI state until that bridge is proven.
- Do not remove or weaken the CI a11y gate because of local sandbox limitations.
- Do not process real EU PII until the production KMS prerequisite is satisfied.
