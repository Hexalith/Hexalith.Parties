---
epic: 7
---

# Epic 7 Retrospective: Platform Alignment - adopt Commons/EventStore (Class B)

Date: 2026-07-07
Project: parties
Facilitator: Amelia (Developer)
Project Lead: Administrator
Mode: Autonomous retrospective from implementation evidence

## Epic Summary

Epic 7 delivered the approved Class B platform-alignment maintenance scope from
`epic-7-implementation-plan-2026-06-29.md`. It moved selected generic
infrastructure toward Commons and EventStore through adapters, compatibility
harnesses, and readiness evidence. It did not add PRD functional requirement
coverage.

Sprint status shows 8 of 8 Epic 7 stories done:

| Story | Status |
| --- | --- |
| 7.1 Platform target-destination ADR and release/rollback plan | done |
| 7.2 Commons ServiceDefaults, correlation, ProblemDetails, and paging | done |
| 7.3 Search normalization and FrontComposer UI orchestration convergence | done |
| 7.4 Projection platform compatibility adapter | done |
| 7.5 Projection checkpoint/rebuild migration and local code removal | done |
| 7.6 Crypto/key-management ADR and compatibility harness | done |
| 7.7 Crypto/key-management migration behind EventStore provider contracts | done |
| 7.8 Release, rollback, cleanup, and readiness gate | done |

The final readiness record is explicit: Epic 7 evidence is complete, but release
readiness is blocked from this workspace. Cleanup was deferred where deletion-safe
parity and rollback evidence were incomplete.

## Participants

- Amelia (Developer): retrospective facilitator and implementation evidence review
- Alice (Product Owner): scope, backlog hygiene, and release-readiness lens
- Winston (Architect): platform ownership, rollback, and domain-boundary lens
- Murat (Test Architect): validation, blocker classification, and risk lens
- Paige (Technical Writer): documentation and traceability lens
- Administrator (Project Lead): requested the Epic 7 retrospective

## Facilitated Discussion Snapshot

Amelia (Developer): Epic 7 is complete as maintenance evidence, not as a release
candidate.

Winston (Architect): The strongest decision was preserving rollback paths when
deletion proof was incomplete. That kept the work controlled.

Murat (Test Architect): Focused evidence is credible, especially security and
projection coverage, but the release blockers are real and must stay visible.

Alice (Product Owner): Epic 8 is the right container for the stricter
domain-focus cleanup. We should not rewrite Epic 7 history to make it look
cleaner than it was.

Paige (Technical Writer): The documentation must keep saying "maintenance" and
must not imply new product feature coverage.

## What Went Well

- Story 7.1 created the target-destination ADR and release/rollback plan before
  code migration began. That prevented unowned cross-submodule changes.
- Commons adoption in Stories 7.2 and 7.3 kept Parties public surfaces stable.
  `PagedResult<T>`, correlation, ProblemDetails, health behavior, and local search
  semantics were preserved behind adapters or shims.
- Projection work in Stories 7.4 and 7.5 introduced an EventStore-facing adapter,
  kept replay-from-zero safety, wired freshness mapping into production reads,
  and retained rollback-only local paths where needed.
- Crypto work in Stories 7.6 and 7.7 used an ADR plus behavioral harnesses before
  migration. Review found and fixed a durable no-leak issue and an unbounded
  stack allocation in the new adapter.
- Senior review produced real quality gains: missing File List entries were fixed,
  false or weak evidence was corrected, and safety bugs were caught before closure.
- Story 7.8 gave an honest final readiness gate. It passed static deploy
  validation and focused security/projection/main assemblies, but did not claim a
  green release when broad validation was blocked.

## Challenges

- File List hygiene remained uneven. Reviews fixed missing files in several
  stories, which means the Epic 6 action item was not fully converted into a
  pre-review gate.
- Broad validation stayed sensitive to referenced-repo and environment blockers.
  The team improved at classifying blockers, but the release graph was still not
  green.
- Story 7.3 left a duplicated UI fixture normalization helper because routing it
  to Commons changed the UI build surface.
- Projection cleanup could not safely delete `LocalPartyProjectionPlatformAdapter`,
  `PartyProjectionPlatformAdapterMode.Local`, actor companion sequence keys, or
  `ProjectionRebuildService`.
- Crypto cleanup could not safely delete `PartyPayloadProtectionService` or the
  Parties key-management and erasure implementation because the EventStore-facing
  adapter still depends on them.
- Current root gitlink drift in Builds, EventStore, FrontComposer, Memories,
  PolymorphicSerializations, and Tenants remains a release-readiness blocker or
  pre-release hygiene task.

## Previous Retrospective Follow-Through

| Epic 6 action | Epic 7 evidence | Status |
| --- | --- | --- |
| Add a pre-review File List check. | Reviews still found File List omissions in 7.1, 7.2, and 7.3. Later stories improved, but this did not become a reliable gate. | Not addressed |
| Document the fallback validation ladder. | Epic 7 records direct xUnit v3 assembly runs, serialized focused builds, and exact broad-gate blockers. Durable runner improvements are now tracked in deferred work. | In progress |
| Require producer/consumer compatibility tests for migrations. | Projection, search, paging, ProblemDetails, and crypto migrations used compatibility tests or harnesses before closure. | Completed |
| Add sprint-status hygiene to retrospective prep. | Epic 7's epic row is `done`, every story row is `done`, and this retrospective updates the retrospective row. | Completed |
| Keep broad release blockers outside story-local acceptance. | Story 7.8 separated focused story completion from release blockers in the final readiness record. | Completed |

## Key Lessons

1. Adapter-first migration worked. The team could adopt shared primitives without
   losing rollback, public compatibility, or GDPR safety.
2. "Done" and "release-ready" are different states. Epic 7 is complete, but the
   final release gate remains blocked.
3. Focused tests need broad follow-up. Direct assemblies and focused builds are
   valuable, but they do not replace full solution, package, UI, deploy, and
   submodule-owner validation.
4. Security harnesses should run the full affected assembly, not only focused
   subsets. Story 7.6 review proved a focused subset can miss regressions.
5. Deletion needs stronger proof than adoption. Epic 7 proved adapters and
   compatibility; Epic 8 owns deletion-heavy domain-focus cleanup.

## Significant Discoveries

- Epic 7 should be classified as completed partial platform alignment, not full
  domain-focus refactoring. The stricter domain-focus target became Epic 8.
- Projection rebuild and actor companion state still protect replay, erasure, and
  rollback behavior. They must not be removed without replacement proof.
- Crypto-shredding remains Parties-policy-heavy. EventStore-facing metadata and
  typed unreadable outcomes improved, but production KMS and shared provider
  extraction remain outside Epic 7.
- The current root submodule graph can make broad solution validation misleading
  unless pointer drift is validated or reset deliberately.
- UI accessibility evidence is still a release gate: one direct UI test failed
  against the current FrontComposer-related navigation surface.

## Next Epic Review

Epic 8 is already active as post-MVP maintenance: Domain-Focus Refactoring and
Platform Extraction. Sprint status shows Stories 8.1 through 8.5 done, with 8.6
through 8.10 still backlog.

Epic 8 depends directly on Epic 7 evidence:

- Use the Epic 7 readiness blockers as baseline gates, not as story-local excuses.
- Keep projection and crypto rollback paths until replacement APIs and parity
  proof exist.
- Do not consume unapproved checked-out submodule APIs as if they were stable
  platform contracts.
- Preserve PRD feature coverage statements: Epic 8 is also maintenance and does
  not add product feature scope.

## Action Items

| Category | Action | Owner | Success criteria |
| --- | --- | --- | --- |
| Process | Convert the File List check into an actual pre-review gate that compares `git diff --name-only` with the story File List. | Amelia (Developer) | Reviews no longer find touched source, test, e2e, or artifact files missing from story records. |
| Release readiness | Create a release-candidate gate for root gitlinks: each drifted pointer is owner-validated or deliberately reset before tagging. | Winston (Architect) + Murat (Test Architect) | The release record has no unvalidated Builds, EventStore, FrontComposer, Memories, PolymorphicSerializations, or Tenants gitlink drift. |
| QA | Turn the validation fallback ladder into durable tooling guidance and runner support, including continue-after-failure reporting and inspectable result output. | Murat (Test Architect) | Validation records show every focused lane attempted, every broad blocker classified, and no false green from an omitted project. |
| Architecture | Keep projection rollback-only paths until Epic 8 proves EventStore SDK projection/query parity, GDPR processing-record reads, rebuild behavior, and rollback replacement. | Winston (Architect) + Amelia (Developer) | Projection deletion stories cite passing parity evidence and do not depend on deleting local code as rollback. |
| Security | Keep Parties crypto/key-management implementation until an approved shared provider proves payload compatibility, typed unreadable outcomes, no-leak diagnostics, exports, processing records, certificates, and rollback. | Winston (Architect) + Amelia (Developer) | Data-protection extraction stories include compatibility harness evidence before deleting Parties crypto mechanics. |
| UI | Resolve the FrontComposer navigation accessibility blocker or validate/reset the FrontComposer pointer that caused the mismatch. | Sally (UX Designer) + Amelia (Developer) | `Hexalith.Parties.UI.Tests` passes the navigation landmark assertion against the chosen FrontComposer surface. |
| Documentation | Keep Epics 7 and 8 classified as maintenance with no new PRD functional coverage; identify EXT-PARTIES-1 Branch B separately as spec-only external-consumer work outside Parties sprint tracking. | Paige (Technical Writer) | PRD and readiness scope notes distinguish the extension from Epics 7-8; MVP and epic/story counts always exclude it, and external-dependency availability remains unverified until its own live acceptance is complete. |

## Preparation For Epic 8

Critical preparation and carry-forward gates:

- Resolve or pin the full solution build blocker caused by EventStore/Tenants
  referenced-graph drift.
- Resolve the UI accessibility/navigation assertion or validate the current
  FrontComposer pointer as intentional.
- Re-run package compatibility checks where NuGet repository signature metadata
  access is available.
- Re-run deploy validation direct assembly execution until it produces a final
  result.
- Owner-validate or reset drifted root gitlinks.
- Use Epic 8 architecture approval before deletion-heavy projection, crypto,
  UI, deploy, or build cleanup.

## Readiness Assessment

Testing and quality: Focused story evidence is strong. Security passed 165 tests,
projection tests passed 139 tests, and the main Parties assembly passed 532 tests
in the final readiness evidence. Release validation is still blocked by the
recorded full solution, UI, package, deploy, and gitlink issues.

Deployment: Static deploy validation passed with no findings. Direct deploy
validation assembly completion remains blocked until rerun in an environment that
can produce a final result.

Stakeholder acceptance: Administrator approved the Epic 7 implementation plan and
the later Epic 8 course correction. Story records show senior review approval for
all Epic 7 stories.

Technical health: Epic 7 improved platform alignment while preserving rollback.
The codebase is not yet domain-focused; Epic 8 owns that stricter cleanup.

Unresolved blockers: No blocker remains for Epic 7 completion. Release-candidate
blockers are the five items listed in `epic-7-final-readiness-2026-06-29.md`.

## Commitments

- Do not claim release readiness while broad gates remain blocked.
- Do not delete projection or crypto rollback paths without replacement parity
  and rollback evidence.
- Do not treat package-network or submodule-drift blockers as story-local
  implementation failures.
- Run full affected assemblies for high-risk security and projection changes.
- Preserve maintenance scope classification for Epics 7 and 8.
