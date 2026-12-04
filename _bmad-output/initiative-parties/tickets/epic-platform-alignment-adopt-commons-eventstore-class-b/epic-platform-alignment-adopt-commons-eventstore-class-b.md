---
type: "epic"
title: "Platform Alignment - adopt Commons/EventStore (Class B)"
parent: "initiative-parties"
status: "done"
covers: []
sources: ["_bmad-output/initiative-parties/archive-v6/epics.md"]
companions: ["_bmad-output/initiative-parties/architecture/epic-7-platform-alignment-2026-06-29/epic-7-platform-alignment-2026-06-29.md"]
---

# Platform Alignment - adopt Commons/EventStore (Class B)

## Description

Epic 7 is approved post-MVP platform maintenance for moving generic technical infrastructure toward shared Hexalith platform libraries. It is governed by:

## Outcome

Record the owner and release strategy, verify the adapter and parity gates, and document rollback before removing fallbacks.

## Requirements

- R1 (v6 Story 7.1): Platform target-destination ADR and release/rollback plan.
- R2 (v6 Story 7.2): Commons ServiceDefaults, correlation, ProblemDetails, and paging.
- R3 (v6 Story 7.3): Search normalization and FrontComposer UI orchestration convergence.
- R4 (v6 Story 7.4): Projection platform compatibility adapter.
- R5 (v6 Story 7.5): Projection checkpoint/rebuild migration and local code removal.
- R6 (v6 Story 7.6): Crypto/key-management ADR and compatibility harness.
- R7 (v6 Story 7.7): Crypto/key-management migration behind EventStore provider contracts.
- R8 (v6 Story 7.8): Release, rollback, cleanup, and readiness gate.

## Constraints

- Do not consume unapproved owner APIs or retire a rollback path before the source-defined gates.

## Done when

- Record the owner and release strategy, verify the adapter and parity gates, and document rollback before removing fallbacks.

## Boundaries

- No new PRD functional requirements.

## References

- Parent — _bmad-output/initiative-parties/initiative-parties.md
- Source — _bmad-output/initiative-parties/archive-v6/epics.md, Epic 7
- Companion — _bmad-output/initiative-parties/architecture/epic-7-platform-alignment-2026-06-29/epic-7-platform-alignment-2026-06-29.md

## Notes

- Retrospective: [Platform Alignment - adopt Commons/EventStore (Class B)](epic-platform-alignment-adopt-commons-eventstore-class-b-retrospective.md)
