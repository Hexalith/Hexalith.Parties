---
type: "epic"
title: "Consumer — Identity Binding & My Profile"
parent: "initiative-parties"
status: "done"
covers: ["R6", "R7"]
sources: ["_bmad-output/initiative-parties/archive-v6/epics.md"]
companions: ["_bmad-output/initiative-parties/architecture/architecture.md", "_bmad-output/initiative-parties/ux-parties-2026-06-09/DESIGN.md", "_bmad-output/initiative-parties/ux-parties-2026-06-09/EXPERIENCE.md"]
after: ["epic-app-foundation-secure-sign-in"]
---

# Consumer — Identity Binding & My Profile

## Description

A consumer signs in, is bound fail-closed to their own party, and views/corrects their own data. **Covers FR-Consumer-1, FR-Consumer-2**; resolves AR-Gap-Binding and stands up `ConsumerPortal`. All consumer data flows through `ISelfScopedPartiesClient`.

## Outcome

Verify the approved consumer identity binding and that a consumer can view and update only their own profile.

## Requirements

- R1 (parent R6): Bound Consumers can view their own personal data and projection freshness. They never see list/search surfaces. Stale/degraded reads show last-known data, and an erased self renders a PII-free tombstone.
- R2 (parent R7): Bound Consumers can correct their own data through validated, self-scoped update commands (same validation ownership as FR-Admin-3). Prefilled values match stored values, validation preserves input, and accepted commands reconcile through the shared optimistic/freshness pattern.

## Constraints

- C1–C3, C5, C7 and C9 for self-scoped routing and profile editing.

## Done when

- Verify the approved consumer identity binding and that a consumer can view and update only their own profile.

## Boundaries

- Does not claim operational readiness beyond the checks evidenced in the source PRD.

## References

- Parent — _bmad-output/initiative-parties/initiative-parties.md
- Source — _bmad-output/initiative-parties/archive-v6/epics.md, Epic 4
- Companion — _bmad-output/initiative-parties/architecture/architecture.md
- Companion — _bmad-output/initiative-parties/ux-parties-2026-06-09/DESIGN.md
- Companion — _bmad-output/initiative-parties/ux-parties-2026-06-09/EXPERIENCE.md

## Notes

- Retrospective: [Consumer — Identity Binding & My Profile](epic-consumer-identity-binding-my-profile-retrospective.md)
