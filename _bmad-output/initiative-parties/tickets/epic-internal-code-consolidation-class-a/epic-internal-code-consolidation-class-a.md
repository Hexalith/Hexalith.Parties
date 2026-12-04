---
type: "epic"
title: "Internal Code Consolidation (Class A)"
parent: "initiative-parties"
status: "done"
covers: []
sources: ["_bmad-output/initiative-parties/archive-v6/epics.md"]
companions: ["_bmad-output/initiative-parties/architecture/architecture.md", "_bmad-output/initiative-parties/ux-parties-2026-06-09/DESIGN.md", "_bmad-output/initiative-parties/ux-parties-2026-06-09/EXPERIENCE.md"]
after: ["epic-app-foundation-secure-sign-in", "epic-admin-party-records-management", "epic-admin-gdpr-dpo-operations", "epic-consumer-identity-binding-my-profile", "epic-consumer-consent-data-export-erasure"]
---

# Internal Code Consolidation (Class A)

## Description

Remove duplicated in-repo technical constants and helper logic by introducing shared anchors in the correct Parties projects. The work is intentionally scoped to `Hexalith.Parties.*` and must not move code into submodules. It is ready for developer execution after the two readiness decisions below:

## Outcome

Re-use shared claims, serialization, projection identity, client mapping, policy and display helpers without regressing behavior.

## Requirements

- R1 (v6 Story 6.1): Shared claim types and extraction helpers (A1/A5).
- R2 (v6 Story 6.2): Canonical wire JSON serializer options (A2).
- R3 (v6 Story 6.3): Shared claims transformation library (A3).
- R4 (v6 Story 6.4): Projection names and actor id builders (A4).
- R5 (v6 Story 6.5): GDPR client mapping, tenant heuristic, and export filename (A6/A7/A8).
- R6 (v6 Story 6.6): Shared role arrays and policy names (A9).
- R7 (v6 Story 6.7): Shared portal display formatters (A10).

## Constraints

- Keep public behavior stable and preserve shared wire, identifier, and presentation contracts.

## Done when

- Re-use shared claims, serialization, projection identity, client mapping, policy and display helpers without regressing behavior.

## Boundaries

- No new PRD functional requirements.

## References

- Parent — _bmad-output/initiative-parties/initiative-parties.md
- Source — _bmad-output/initiative-parties/archive-v6/epics.md, Epic 6
- Companion — _bmad-output/initiative-parties/architecture/architecture.md
- Companion — _bmad-output/initiative-parties/ux-parties-2026-06-09/DESIGN.md
- Companion — _bmad-output/initiative-parties/ux-parties-2026-06-09/EXPERIENCE.md

## Notes

- Retrospective: [Internal Code Consolidation (Class A)](epic-internal-code-consolidation-class-a-retrospective.md)
