---
epic: 6
---

# Epic 6 Retrospective: Internal Code Consolidation (Class A)

Date: 2026-07-07
Project: parties
Facilitator: Amelia (Developer)
Project Lead: Administrator
Mode: Autonomous retrospective from implementation evidence

## Epic Summary

Epic 6 delivered the approved Class A in-repository consolidation from
`sprint-change-proposal-2026-06-28.md`. It supported NFR9 and maintainability and
did not add PRD functional requirement coverage.

Sprint status showed 7 of 7 Epic 6 stories done:

| Story | Status |
| --- | --- |
| 6.1 Shared claim types and extraction helpers | done |
| 6.2 Canonical wire JSON serializer options | done |
| 6.3 Shared claims transformation library | done |
| 6.4 Projection names and actor id builders | done |
| 6.5 GDPR client mapping, tenant heuristic, and export filename | done |
| 6.6 Shared role arrays and policy names | done |
| 6.7 Shared portal display formatters | done |

The epic row itself was still marked `backlog` even though all story rows were
done. This retrospective updates that status hygiene issue to `done`.

## Participants

- Amelia (Developer): retrospective facilitator and implementation evidence review
- Alice (Product Owner): scope and backlog hygiene lens
- Winston (Architect): boundary, dependency, and platform-alignment lens
- Murat (Test Architect): validation evidence and release-risk lens
- Paige (Technical Writer): durable documentation and traceability lens
- Administrator (Project Lead): autonomous approval authority for this run

## What Went Well

- The shared-anchor convention landed across the intended surfaces. Claims,
  principal extraction, JSON options, projection names, actor ids, roles, policy
  names, text heuristics, export filenames, and display formatters now have
  canonical homes.
- `Contracts` remained infrastructure-free while still accepting BCL-only helpers.
  The one ASP.NET-bound exception, claims transformation, moved to the dedicated
  `Hexalith.Parties.Authentication` library as planned.
- Reviews caught meaningful risks before completion, including the Story 6.2
  deserialization regression and Story 6.4 GDPR `projectionType` routing bug.
- Several consolidations fixed real drift rather than just reducing duplication:
  payload protection regained string-enum behavior, GDPR export filenames now use
  one PII-free shape, projection rebuild keys now match live actor keys, and
  Consumer binding fails closed when tenant scope is missing or ambiguous.
- Focused test coverage improved around boundary fitness, package public API
  snapshots, authorization behavior, GDPR mapping, projection keys, and portal
  packaging.

## Challenges

- Story validation was repeatedly recorded as blocked when senior review later
  proved focused builds or direct xUnit runs could execute successfully with the
  repo's known fallback patterns.
- File List hygiene stayed noisy. Reviews fixed File List omissions in Stories
  6.1, 6.3, 6.4, 6.5, 6.6, and 6.7.
- Story 6.2 exposed the risk of treating a shared serializer as both canonical
  writer and strict reader without proving compatibility against the EventStore
  producer format and historical payloads.
- Line-ending churn appeared during review in more than one story and created
  avoidable diff noise.
- Full solution and package validation continued to be affected by workspace and
  dependency-graph blockers. The story records eventually distinguished focused
  story evidence from broader release readiness, but not consistently on first
  pass.

## Previous Retrospective Follow-Through

| Epic 5 action | Epic 6 evidence | Status |
| --- | --- | --- |
| Document `CancelPartyErasure`, `PartyErasureCancelled`, and authoritative `GetErasureStatus`. | `docs/api-contracts.md`, `docs/architecture.md`, and planning architecture now describe `CancelPartyErasure`, `GetErasureStatus`, and authoritative erasure lifecycle status. | Completed |
| Create a follow-up story or ADR for production identity-binding persistence and real IdP mutation hardening. | Epic 6 did not address production identity-binding hardening. Architecture still records the in-memory host service and future provisioning split. | Not addressed |
| Use compiled xUnit v3 executables for focused evidence while investigating local `dotnet test`/MTP behavior separately. | Epic 6 story records repeatedly used direct xUnit v3 execution for focused evidence. | Completed |
| Add an environment-capability note for Playwright runtime proof when sandbox socket binding is unavailable. | Epic 6 touched e2e specs, but no durable environment-capability note was found. | In progress |
| Add a pre-review File List check. | Reviews still found File List omissions in most Epic 6 stories. | Not addressed |
| Audit durable docs against Epic 5 implementation. | Durable docs and architecture contain the Epic 5 erasure/status and ConsumerPortal boundary notes. | Completed |

## Key Lessons

1. Consolidation stories need compatibility tests, not only shared-helper tests.
   Shared anchors can silently change producer/consumer behavior if historical
   wire shapes are not covered.
2. Senior review is paying for itself. It found real bugs, missing files, and
   overstated blockers before stories were closed.
3. Validation blockers need sharper classification. "Cannot run full solution
   build here" is different from "focused story evidence cannot run."
4. File List drift is a process smell. It appeared often enough to require an
   explicit pre-review check.
5. The Class A and Class B separation was useful. Epic 6 stayed in-repo while
   deferring platform extraction and deletion decisions to the architecture-gated
   Epic 7 path.

## Significant Discoveries

- The shared JSON story uncovered a critical read-compatibility issue: EventStore
  payloads and historical records require case-insensitive reading even while the
  canonical Parties writer emits camelCase, null-omitting, string-enum JSON.
- Projection-name adoption fixed a latent GDPR query bug: the legacy PascalCase
  `PartyDetail` projection type was rejected by the EventStore query gateway.
- Projection rebuild key consolidation fixed a mismatch between index rebuild
  state and the live index actor key.
- Claim extraction consolidation intentionally tightened Consumer binding:
  missing or ambiguous tenant scope now resolves unbound instead of binding with
  an empty tenant.

These discoveries do not require changing the Epic 7 direction. They reinforce
the adapter-first, parity-test, rollback-retaining approach already used by
Epic 7 and now feeding Epic 8 cleanup decisions.

## Next Epic Review

The next planned epic after Epic 6 was Epic 7: Platform Alignment - adopt
Commons/EventStore (Class B). This retrospective is being created after Epic 7
has already been marked done, so the preparation notes are historical and should
now be read as carry-forward guidance for Epic 8.

Epic 7 depended on Epic 6's discipline:

- Keep shared anchors stable while platform adapters are introduced.
- Preserve compatibility adapters and rollback paths until deletion proof exists.
- Treat projection, serialization, and crypto/security changes as compatibility
  migrations, not simple refactors.
- Separate focused story evidence from release-candidate readiness evidence.

Epic 7 final readiness later confirmed the same caution: local rollback paths and
some cleanup surfaces were preserved because deletion-safe parity was not fully
proved.

## Action Items

| Category | Action | Owner | Success criteria |
| --- | --- | --- | --- |
| Process | Add a pre-review File List check that compares `git diff --name-only` to the story File List before status moves to review or done. | Amelia (Developer) | Code review no longer finds touched source, test, e2e, or artifact files missing from the story record. |
| QA | Document the standard fallback validation ladder for this repo: direct xUnit v3 assemblies, serialized `-m:1` builds, and focused project builds when `dotnet test` or solution build is environment-blocked. | Murat (Test Architect) | Future story records state whether focused evidence ran, which broader gate was blocked, and the exact blocker. |
| Architecture | Require producer/consumer compatibility tests for serializer, projection, gateway, and shared-anchor migrations before marking stories done. | Winston (Architect) + Amelia (Developer) | Compatibility tests cover both canonical writes and historical or upstream read shapes. |
| Process | Add sprint-status hygiene to retrospective prep: if all story rows for an epic are `done`, update the epic row before or during retrospective completion. | Alice (Product Owner) + Amelia (Developer) | Epic-level status cannot remain `backlog` after every story in that epic is done. |
| Release readiness | Keep broad release blockers tracked outside story-local acceptance when they are caused by submodule drift, package validation network access, or unrelated UI/deploy gates. | Winston (Architect) + Murat (Test Architect) | Story records do not overstate unrelated release blockers as story validation failures. |

## Technical Debt And Residual Risk

- Production identity-binding persistence and real IdP mutation hardening remain
  outside Epic 6.
- Playwright runtime proof capability still needs an explicit environment note.
- Broad release readiness remains separate from Epic 6 completion. Epic 7 final
  readiness records current full-solution, UI, package, deploy, and gitlink
  blockers.
- The repository still needs discipline around line-ending consistency in touched
  files, even when `git diff --check` is clean.

## Readiness Assessment

Testing and quality: All seven story records ended in `done` after senior review.
Focused story suites and affected project builds are recorded as passing after
review fixes. Full solution and package validation are broader release gates and
are not treated as Epic 6 story blockers.

Deployment: No independent production deployment evidence was found for Epic 6.
This is acceptable for an internal maintenance epic, but it should not be claimed
as production deployment evidence.

Stakeholder acceptance: Administrator approved the Correct Course proposal that
created Epic 6, and the story records show senior review approval for each story.

Technical health: Epic 6 improved maintainability and removed several drift
sources. The main remaining concern is process evidence quality, not the Class A
implementation itself.

Unresolved blockers: None for Epic 6 completion. Release blockers are tracked in
Epic 7 final readiness and should be resolved before release-candidate tagging.

## Commitments

- Keep shared anchors in `Contracts` BCL-only unless an explicit exception is
  approved.
- Keep ASP.NET authentication normalization in `Hexalith.Parties.Authentication`,
  not `Contracts`.
- Do not treat a serializer or projection consolidation as complete without
  read/write compatibility proof.
- Do not mark validation as blocked until the focused fallback ladder has been
  attempted or the exact blocker is recorded.
- Do not let story File Lists depend on reviewer cleanup.
