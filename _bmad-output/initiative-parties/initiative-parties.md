---
type: "initiative"
title: "Parties"
status: "in-progress"
sources: ["_bmad-output/initiative-parties/parties-ui-prd/parties-ui-prd.md"]
companions: ["_bmad-output/initiative-parties/architecture/architecture.md", "_bmad-output/initiative-parties/ux-parties-2026-06-09/DESIGN.md", "_bmad-output/initiative-parties/ux-parties-2026-06-09/EXPERIENCE.md", "_bmad-output/initiative-parties/architecture/epic-7-platform-alignment-2026-06-29/epic-7-platform-alignment-2026-06-29.md", "_bmad-output/initiative-parties/architecture/epic-8-domain-focus-2026-07-06/epic-8-domain-focus-2026-07-06.md", "_bmad-output/initiative-parties/tickets/epic-domain-focus-refactoring-and-platform-extraction-class-c/epic-domain-focus-refactoring-and-platform-extraction-class-c.md", "_bmad-output/initiative-parties/spec-ext-parties-1-continuation/spec-ext-parties-1-continuation.md", "_bmad-output/initiative-parties/spec-ext-parties-1-contract-amendment/spec-ext-parties-1-contract-amendment.md"]
---

# Parties

## Description

Parties provides the Admin and Consumer party-record experience on one authenticated FrontComposer and Fluent UI host. The platform maintenance epics retain their own scope and evidence.

## Outcome

Authorized administrators can manage party records and GDPR operations, while consumers act only on their own profiles, preferences, and privacy requests.

## Requirements

- R1 (FR-Shell): Authenticate users through host-owned OIDC, preserve return URLs, and route users to the correct area by role. Admin or TenantOwner users land in Admin; Consumer users land in Consumer. A principal holding both Admin and Consumer roles lands in Admin (the shell checks Admin-policy roles first); an authenticated principal with neither role sees a fail-closed no-area state. There is no separate DPO role: DPO duties are performed under the Admin policy. Navigation is policy-gated so Admin and Consumer entries do not cross-render. Consumers without exactly one verified `party_id` claim land in the fail-closed `NoPartyBinding` state, never on a data screen.
- R2 (FR-Admin-1): Admins can search and filter parties server-side by display name, party type, and active state. The list supports paging, row-to-detail navigation, stale/degraded read handling per the NFR2 freshness contract, last-known rendering, and accessible keyboard navigation.
- R3 (FR-Admin-2): Admins can view the full `PartyDetail`, including lifecycle state and freshness. The detail view provides entry points to edit and GDPR operations. Missing or erased parties render PII-free tombstone states.
- R4 (FR-Admin-3): Admins can create and edit Person and Organization parties through validated forms; the validation rules are owned by the architecture's domain validation contract (rejections surface as `PartyCommandValidationRejected`). Person/Organization selection uses a real radiogroup, and the form embeds the in-form `<hexalith-party-picker>` to link a related party under the UX-DR7 WAI-ARIA combobox contract (delivered by Story 2.5). Route ids are authoritative on edit, validation errors are announced accessibly, and successful commands use optimistic UI plus projection reconciliation.
- R5 (FR-Admin-4): DPO/Admin users can request erasure with typed-name confirmation, restrict and lift processing restrictions, record and revoke consent, export data under Art.20, and view processing records under Art.30. The verification report must show completion only after the service persists the certificate and commits the terminal erasure events. Stories 3.5 and 3.6 supply the bounded D7 certificate and report UI. The matrix tracks the deployed erasure and replica checks separately. GDPR operations must avoid PII leakage and use the existing typed clients (`IAdminPortalGdprClient`, `IErasureVerificationService`).
- R6 (FR-Consumer-1): Bound Consumers can view their own personal data and projection freshness. They never see list/search surfaces. Stale/degraded reads show last-known data, and an erased self renders a PII-free tombstone.
- R7 (FR-Consumer-2): Bound Consumers can correct their own data through validated, self-scoped update commands (same validation ownership as FR-Admin-3). Prefilled values match stored values, validation preserves input, and accepted commands reconcile through the shared optimistic/freshness pattern.
- R8 (FR-Consumer-3): Bound Consumers can grant and withdraw consent under the lawful-basis rules of UX-DR14. Consent toggles default Off, are real switch controls, and distinguish consent-based items from contract, legal, and legitimate-interest bases. For each legitimate-interest item, show the Article 21 right to object on its own line. Until an objection command exists, give the Consumer a usable contact route and explain that the team will review the objection and reply within a month. The current page shows a disabled Object button.
- R9 (FR-Consumer-4): Bound Consumers can export their own data as machine-readable JSON, request erasure, and cancel a requested erasure while the erasure obligation is still pending — cancellation is accepted until erasure processing begins and is rejected afterwards ("deletion has already begun"). They can view what is processed about them through the bounded Art.30 `ProcessingActivityRecord` reads defined by the architecture's projection/query contract. Copy follows UX-DR13 (commit to the start, permanent once complete), UX-DR15 (no time promise), and UX-DR16 (plain verbs, single status source), and carries no hard timing promise the system cannot guarantee.

## Constraints

- C1 (NFR1): Accessibility. All product surfaces — Admin and Consumer — target WCAG 2.2 AA. The Consumer area is the phone-first priority, but no Admin surface is excluded: the typed-name erasure confirmation, the party-picker combobox, the admin data grid, and the phone detail sheet are in scope. Required patterns include real ARIA semantics, correct live-region politeness split, visible focus, forced-colors and reduced-motion support, non-color cues, keyboard operation, and target sizes of at least 24×24 CSS px (WCAG 2.2 SC 2.5.8).
- C2 (NFR2): Eventual Consistency UX. Projection freshness is first-class. The UI renders last-known data on stale or degraded reads, uses optimistic echo for accepted commands, reconciles on projection confirmation, and never treats accepted commands as read-your-write. A read counts as stale or degraded per the architecture's projection-freshness contract (`ProjectionFreshnessMetadata` and the degraded-response middleware). Live freshness is delivered by subscribing to EventStore projection updates over SignalR (`Hexalith.EventStore.SignalR`); when the stream is degraded the UI falls back to polling plus freshness metadata, surfaces `X-Service-Degraded` and `X-Stale-Data-Age` into UI state, and re-subscribes on reconnect without duplicate application (AR-D6 and Story 1.7 in `epics.md`).
- C3 (NFR3): Security and Own-Data Privacy. Consumer operations are own-data only. Consumer pages use the self-scoped accessor and must not accept caller-supplied party ids. Parties checks that `aggregateId == party_id`. Through the standalone OIDC host and real gateway, each signed-in user can read and update only their own record. Once a session expires, it must no longer authorize either operation. The NFR3 matrix row tracks the deployed qualification. Gateway-level data-subject/self principal support is deferred. Logs, telemetry, tombstones, and error copy do not expose PII.
- C4 (NFR4): GDPR Honesty. Consent is opt-in and default Off. Erasure copy commits to starting the obligation and states completed erasure is permanent. Export copy promises machine-readable delivery but no fixed completion time. Legal bases are surfaced as recorded (`LawfulBasis`), never coerced into consent toggles.
- C5 (NFR5): Responsive Design. Admin is desktop-first but reflows to sheet/full-screen detail on small screens. Consumer is phone-first and single-column. Both areas share one responsive codebase with different density postures.
- C6 (NFR6): Multi-Tenancy. Admin operates within tenant scope. Tenant access fails closed and may be eventually consistent after restart. Tenant warm-up is surfaced as a distinct temporary warm-up state, not as an access-denied error.
- C7 (NFR7): Brand Discipline. The UI inherits FrontComposer and FluentUI V5/Fluent 2. New styling is limited to the agreed domain deltas (UX-DR1 through UX-DR7, recorded in `epics.md`). Do not hard-code raw accent colors for text-bearing controls or redeclare Fluent tokens in product CSS.
- C8 (NFR8): Observability. The UI host uses `Hexalith.Commons.ServiceDefaults` (the local ServiceDefaults wrapper was retired by Story 8.4), OpenTelemetry, health checks, degraded headers, and freshness metadata without logging personal data or event payloads.
- C9 (NFR9): Build and Quality Gates. The UI targets `net11.0` and runs in an ASP.NET 11 container. The repository pins SDK `11.0.100`. The .NET 10 target in the frozen MVP inventory is historical. CI also installs SDK `10.0.404` as an additional tool. [SDK pin](../../global.json) · [Build target](../../Directory.Build.props) · [UI container](../../src/Hexalith.Parties.UI/Hexalith.Parties.UI.csproj) Builds use central package management, `.slnx`, warnings as errors, and direct submodules under `references/`. Tests use xUnit v3, Shouldly, NSubstitute, bUnit, and Playwright. The matrix identifies the hosted browser checks. **Waived NFR categories.** This PRD sets no UI performance, latency, availability, or browser-support threshold for the MVP. Reason: this is a brownfield readiness index for a Blazor Server shell over an existing service; the .NET test project runs `LocalFuzzySearchPerformanceBenchmarkTests` for service-side search. Browser support follows the FluentUI Blazor V5 and Blazor Server support matrix. Quantified thresholds for NFR2–NFR9 are likewise not set here; they live with the story records per the Source Artifacts precedence rule. Both waivers are revisited if this PRD becomes the chain-top requirements document again.

## Done when

- Deliver the tracked role-scoped Admin and Consumer capabilities with the deployment and quality evidence the PRD requires.
- Apply the source-defined readiness gates, including deployed own-data isolation and production key storage, before claiming those capabilities verified.
- Preserve the rollback and owner-approval conditions for deferred platform work.

## Boundaries

- Epic 6 is conditional maintenance. Epics 7 and 8 add no MVP functional requirements.
- Deployment and shared platform operation remain owned outside Parties.

## References

- PRD — _bmad-output/initiative-parties/parties-ui-prd/parties-ui-prd.md
- Companion — _bmad-output/initiative-parties/architecture/architecture.md
- Companion — _bmad-output/initiative-parties/ux-parties-2026-06-09/DESIGN.md
- Companion — _bmad-output/initiative-parties/ux-parties-2026-06-09/EXPERIENCE.md
- Companion — _bmad-output/initiative-parties/architecture/epic-7-platform-alignment-2026-06-29/epic-7-platform-alignment-2026-06-29.md
- Companion — _bmad-output/initiative-parties/architecture/epic-8-domain-focus-2026-07-06/epic-8-domain-focus-2026-07-06.md
- Companion — _bmad-output/initiative-parties/tickets/epic-domain-focus-refactoring-and-platform-extraction-class-c/epic-domain-focus-refactoring-and-platform-extraction-class-c.md
- Companion — _bmad-output/initiative-parties/spec-ext-parties-1-continuation/spec-ext-parties-1-continuation.md
- Companion — _bmad-output/initiative-parties/spec-ext-parties-1-contract-amendment/spec-ext-parties-1-contract-amendment.md
- [Archived v6 sprint status](archive-v6/sprint-status.yaml)
- [Deferred work](deferred-work.md)

## Notes

- Epic 8 closed with explicit deferrals; tickets 8.7–8.9 remain blocked. Review completion is not acceptance.
- Action item: Keep Parties crypto/key-management implementation until an approved shared provider proves payload compatibility, typed unreadable outcomes, no-leak diagnostics, exports, processing records, certificates, and rollback. Owner: Winston (Architect) + Amelia (Developer). Epic 7. Status: open.
- Action item: Resolve the baseline commit-message policy failure reported by `npx --no-install commitlint --last --verbose` (`type-empty`, `subject-empty`, and `body-max-line-length`) through approved Git governance, and verify direct-main commitlint protection before tagging or releasing. Owner: Administrator + release governance owner. Epic 8. Status: open.
- Action item: Deliver G8 owner proof: EventStore.Aspire audience-aware JWT run/publish parity; EventStore.Client granular typed-client registration with Parties/FrontComposer coexistence; FrontComposer.AppHost or approved platform AppHost integrated topology parity; external platform-operations deploy handoff. Blocks the Story 8.8 G8 slice until exact identities, producer/consumer evidence, and rollback are recorded. Owner: Winston (Architect) + Hexalith.EventStore.Aspire + Hexalith.EventStore.Client + Hexalith.FrontComposer.AppHost + platform-operations owners. Epic 8. Status: in-progress.
- Action item: Deliver G7/G9 owner APIs before Parties migration: EventStore.Contracts public `eventstore:tenant` constant plus AggregateIdentity.IsValid(string); lightweight Hexalith.EventStore.Authentication reusable tenant transformation; Commons UniqueIdHelper.IsValidUlid(string). Record named approvals, exact release or root-submodule pins, producer-consumer parity, and rollback in Story 8.3 before deleting Hexalith.Parties.Authentication. Blocks deferred 8.4 deletion/8.8. Owner: Hexalith.EventStore & Hexalith.Commons owners + Amelia (Developer) + Murat (Test Architect). Epic 8. Status: open.
- Action item: Deliver G4 + G11 owner proof: FrontComposer Contracts.UI/Shell `FcEntityPicker<T>`, per-record freshness, public live-region politeness, safe file/JSON download, typed-name destructive mode, and existing skip-link parity (G4, blocks 8.9); FrontComposer.Mcp server-authoritative auth/tenant relay, FrontComposer EventStore Admin UI links/capability result, and Commons.Http safe header/URI/bounded named-health mechanics (G11, blocks 8.8). Record exact identities, producer/consumer evidence, and rollback in Story 8.3. Owner: Sally (UX Designer) + Winston (Architect) + Hexalith.FrontComposer.Contracts.UI/Shell/Mcp + Hexalith.Commons.Http owners. Epic 8. Status: in-progress.
- Action item: Validate the four `available` 8.3 rows at consumption (no additive API needed): EventStore domain-service host (8.5-proven), EventStore DataProtection, Commons HTTP helpers, Builds shared props/targets each need release or submodule-pin availability recorded in the matrix row before 8.6/8.8/8.10 consume them. Owner: Murat (Test Architect) + respective owners. Epic 8. Status: open.
