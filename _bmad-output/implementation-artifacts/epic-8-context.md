# Epic 8 Context: Domain-Focus Refactoring and Platform Extraction (Class C)

<!-- Compiled from planning artifacts. Edit freely. Regenerate with compile-epic-context if planning docs change. -->

## Goal

Strip remaining generic platform infrastructure from Hexalith.Parties so the module keeps only domain substance: aggregates, contracts, validators, projection and query meaning, Parties GDPR policy, typed domain clients, domain UI, MCP tool definitions, and samples. Reusable hosting, crypto engines, UI mechanics, Aspire helpers, and runtime orchestration move to EventStore, Commons, FrontComposer, Builds, McpCli, or external platform operations. This is approved post-MVP maintenance with no new product functional requirements; finishing or deferring work does not count as MVP delivery, production readiness, or permission to delete retained rollback surfaces.

## Stories

- Story 8.1: Baseline and release-blocker stabilization
- Story 8.2: Identifier correctness and zero-risk hygiene
- Story 8.3: Platform API prerequisites
- Story 8.4: Leaf-project retirement
- Story 8.5: EventStore domain-service SDK host cutover
- Story 8.6: Projection and query SDK migration
- Story 8.7: Data-protection extraction
- Story 8.8: Client, MCP, AppHost, build, and runtime-boundary cleanup
- Story 8.9: UI FrontComposer and Fluent consolidation
- Story 8.10: Final readiness, documentation, and retirement gate
- Story 8.11: Validation fallback ladder runner and guidance
- Story 8.12: Parties-only Zot container publish CI
- Story 8.13: Retire legacy in-repo deployment artifacts

## Requirements & Constraints

Preserve command and query behavior, tenant isolation, consumer own-data checks (`aggregateId` equals `party_id`), and public Client, Contracts, and UI RCL shapes. Breaking public contracts needs an approved versioning plan. Logs, traces, exceptions, and ProblemDetails stay free of personal data, event payloads, key material, and unbounded identifiers. Brand, observability, and build-quality expectations stay in force: inherit FrontComposer and Fluent UI V5; keep OpenTelemetry and health without PII; target `net11.0` with the pinned SDK, `.slnx`, central package management, warnings as errors, MinVer, and root-only submodules. Run xUnit v3 projects individually; skipped or unrun tests are not proof.

Every remaining migration and every activated deferral must declare, in its spec, prerequisites, touched repositories, an exercised rollback, named validation lanes plus parity evidence, non-goals, and a parity checklist. Split or hard-gate broad cross-module work. Keep local implementations until the replacement proves compatibility and rollback. Stamp evidence with the exact package release or root gitlink consumed; moving a dependency invalidates earlier claims until they are re-run. Approvals live in the Story 8.3 ledger (decision, artifact, named human, date). Source checkout, selection signoff, and compilation do not establish adoption or parity.

Production protection requires a durable KMS or secret-backed backend; development in-memory keys do not qualify. Erasure needs an owned, idempotent consumer through destruction, certification, cleanup, and redacted reads. After certified destruction, replicas must refuse retired keys.

## Technical Decisions

Use adapter-first extraction: land or consume a Parties-compatible adapter, prove old/new parity, then delete. EventStore owns domain-service hosting, projection and query mechanics, command/query envelopes, freshness metadata, and generic payload protection. Commons owns HTTP helpers, paging primitives, and identifier helpers. FrontComposer owns UI mechanics and the target integrated AppHost. Builds owns shared props, targets, and build-root probing. McpCli is the Hexalith MCP/CLI surface; module MCP hosts are obsolete migration sources and retire only after enrolled replacement or approved withdrawal. Parties keeps aggregates, domain contracts (including shared anchors), query meaning, typed domain clients, GDPR policy and legal wording, and MCP tool definitions.

The domain-service host has no public API. Traffic enters through the EventStore gateway over DAPR with deny-by-default ACLs; subscription delivery is a separate non-public ingress. The host uses the EventStore SDK shape and keeps only domain registrations, policy, and payload-protection hooks the SDK cannot own. Projection folds and queries use the SDK handler, read-model store, write-policy, and cursor-codec seams. Live delivery resumes from persisted checkpoints, tolerates duplicates, and refuses gap-or-conflict checkpoint advances. Rebuilds fold history into an empty candidate and must match aggregate replay without rolling back newer state or losing erasure tombstones. Classify each store as a rebuildable read model or an operational side-effect ledger; ledgers survive rebuilds, carry their own consistency tests, and still obey erasure.

Parties alone writes erasure-in-progress, restriction, personal-data classification, and lawful basis. Shared engines may read aggregate or event-stream state; they must not decide or persist those facts. Preserve `json+pdenc-v1`, `json-redacted`, legacy unprotected reads, key zeroing, typed unreadable outcomes, Art.20 exports, Art.30 records, and one versioned erasure certificate/report. Admin and Consumer erasure use the same two aggregate commands; MCP soft-deactivation is not an erasure door. Profile erasure ends current human-actor eligibility; historical attribution is separate custody with a fixed 365-day expiry from binding effectiveness.

Cursor/key-ring `AddEventStoreDataProtection` is a separate EventStore DataProtection gate from shared payload-engine G5. G5 adoption still requires an approved consumable provider and identity, I2/I19a policy-hook classification, dual-provider parity, seven deletion proofs, and exercised post-v2 switch-back. An internal cryptographic core, source checkout, or package pin does not open that gate. G8 authentication and publish proof belongs to Story 8.8.

Keep ULID-compatible identifiers and GUID-shaped replay. Ordinary create retries against an already-created party emit no events, including after erasure; erased IDs stay unreused. Retain the Parties AppHost until an approved integrated topology and every dependent rollback pass. Runtime deployment stays with the external orchestrator; this repository owns source, local topology, CI, and Parties-owned container publication to Zot (`parties`, `parties-mcp`, `parties-ui`, immutable tags, no `latest`). Publication does not satisfy production deployment, security, or promotion gates.

## UX & Interaction Patterns

Replace local projection-stream, freshness, reconcile, status, envelope, grid, picker, and E2E-fixture primitives with FrontComposer and Fluent UI V5/Fluent 2 only where parity is proven. Purge FAST/v4 tokens. Teal accent is non-text only; filled actions use AA-safe brand background. Keep WCAG 2.2 AA keyboard/pointer parity, visible focus, skip links, forced colors, reduced motion, semantic controls, and non-color status cues. Polite status announcements stay distinct from assertive errors; optimistic updates must not steal focus.

Freshness is three states: current, stale (age known, last-known data), and degraded (honest “last knew” copy, never implied read-your-write). Denied reads must clear previously shown personal data. An admitted empty page replaces prior rows. Parties owns legal wording—consent versus lawful basis, restriction still allowing consent edits, cancellation versus permanence, realistic export timing—and shared components only render it. Admin erase uses typed-name confirmation; Consumer erase is a reversible request until deletion begins. Runtime content-control focus and remaining shared-primitive parity stay open under the UI deferral.

## Cross-Story Dependencies

Epic 8 depends on completed Epic 7 readiness evidence. Sequence is `8.1 → 8.2 → 8.3 → 8.4 → 8.5 → 8.6 → 8.7 → 8.8 → 8.9 → 8.10`. Story 8.2 may start after 8.1 when submodule release work is not blocking. Stories 8.5–8.7 require Story 8.3 platform API readiness, including exact EventStore DataProtection and Commons/Builds identities before those replacements are consumed. Story 8.10 closes last among the original slices, reconciling consumed identities and explicit deferrals. Accepted deferrals and child work inherit the `8.6 → 8.7 → 8.8 → 8.9` order and their rollback gates; closing an umbrella does not finish blocked migrations or authorize deletion. Stories 8.11–8.13 were later maintenance additions (validation ladder, Zot publish, in-repo deploy-artifact retirement) and do not reopen product FR scope. Remaining extraction around data protection, runtime-boundary cleanup, and UI consolidation stays gated on owner-approved replacements, custody/erasure qualification, and parity.
