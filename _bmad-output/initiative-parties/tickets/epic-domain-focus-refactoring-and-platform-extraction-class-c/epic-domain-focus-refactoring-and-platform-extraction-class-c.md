---
type: "epic"
title: "Domain-Focus Refactoring and Platform Extraction (Class C)"
parent: "initiative-parties"
status: "done"
covers: []
sources: ["_bmad-output/initiative-parties/archive-v6/epics.md"]
companions: ["_bmad-output/initiative-parties/architecture/epic-8-domain-focus-2026-07-06/epic-8-domain-focus-2026-07-06.md"]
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

## Constraints

- Requires explicit owner approvals, exact dependency identities, producer and consumer evidence, and rollback parity.

## Done when

- Verify exact owner APIs, consumer compatibility, rollback and readiness evidence before any local retirement. Preserve approval-only deferrals.

## Boundaries

- No new PRD functional requirements.

## References

- Parent — _bmad-output/initiative-parties/initiative-parties.md
- Source — _bmad-output/initiative-parties/archive-v6/epics.md, Epic 8
- Companion — _bmad-output/initiative-parties/architecture/epic-8-domain-focus-2026-07-06/epic-8-domain-focus-2026-07-06.md

## Notes

- Retrospective: [Domain-Focus Refactoring and Platform Extraction (Class C)](epic-domain-focus-refactoring-and-platform-extraction-class-c-retrospective.md)
- Closed as done in the v6 tracker with explicit 8.7–8.9 deferrals. The retrospective acceptance verdict remains separate.
