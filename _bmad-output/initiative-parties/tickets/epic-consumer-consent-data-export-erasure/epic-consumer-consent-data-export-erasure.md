---
type: "epic"
title: "Consumer — Consent, Data Export & Erasure"
parent: "initiative-parties"
status: "done"
covers: ["R8", "R9"]
sources: ["_bmad-output/initiative-parties/archive-v6/epics.md"]
companions: ["_bmad-output/initiative-parties/architecture/architecture.md", "_bmad-output/initiative-parties/ux-parties-2026-06-09/DESIGN.md", "_bmad-output/initiative-parties/ux-parties-2026-06-09/EXPERIENCE.md"]
after: ["epic-consumer-identity-binding-my-profile"]
---

# Consumer — Consent, Data Export & Erasure

## Description

A consumer controls consent honestly, exports their data, and exercises erasure with honest copy. **Covers FR-Consumer-3, FR-Consumer-4**; delivers UX-DR13/14/15/16 and NFR4. All work lives in `ConsumerPortal`, self-scoped, copy localized.

## Outcome

Verify consent grant and withdrawal, data export, request/cancel erasure, and processing visibility.

## Requirements

- R1 (parent R8): Bound Consumers can grant and withdraw consent under the lawful-basis rules of UX-DR14. Consent toggles default Off, are real switch controls, and distinguish consent-based items from contract, legal, and legitimate-interest bases. For each legitimate-interest item, show the Article 21 right to object on its own line. Until an objection command exists, give the Consumer a usable contact route and explain that the team will review the objection and reply within a month. The Parties UI host supplies the privacy contact link.
- R2 (parent R9): Bound Consumers can export their own data as machine-readable JSON, request erasure, and cancel a requested erasure while the erasure obligation is still pending — cancellation is accepted until erasure processing begins and is rejected afterwards ("deletion has already begun"). They can view what is processed about them through the bounded Art.30 `ProcessingActivityRecord` reads defined by the architecture's projection/query contract. Copy follows UX-DR13 (commit to the start, permanent once complete), UX-DR15 (no time promise), and UX-DR16 (plain verbs, single status source), and carries no hard timing promise the system cannot guarantee.

## Constraints

- C1–C5, C7 and C9 for consumer privacy and consent.

## Done when

- Verify consent grant and withdrawal, data export, request/cancel erasure, and processing visibility.

## Boundaries

- Does not claim operational readiness beyond the checks evidenced in the source PRD.

## References

- Parent — _bmad-output/initiative-parties/initiative-parties.md
- Source — _bmad-output/initiative-parties/archive-v6/epics.md, Epic 5
- Companion — _bmad-output/initiative-parties/architecture/architecture.md
- Companion — _bmad-output/initiative-parties/ux-parties-2026-06-09/DESIGN.md
- Companion — _bmad-output/initiative-parties/ux-parties-2026-06-09/EXPERIENCE.md

## Notes

- Retrospective: [Consumer — Consent, Data Export & Erasure](epic-consumer-consent-data-export-erasure-retrospective.md)
