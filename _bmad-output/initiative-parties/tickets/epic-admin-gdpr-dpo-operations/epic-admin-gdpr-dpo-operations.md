---
type: "epic"
title: "Admin — GDPR / DPO Operations"
parent: "initiative-parties"
status: "done"
covers: ["R5"]
sources: ["_bmad-output/initiative-parties/archive-v6/epics.md"]
companions: ["_bmad-output/initiative-parties/architecture/architecture.md", "_bmad-output/initiative-parties/ux-parties-2026-06-09/DESIGN.md", "_bmad-output/initiative-parties/ux-parties-2026-06-09/EXPERIENCE.md"]
after: ["epic-admin-party-records-management"]
---

# Admin — GDPR / DPO Operations

## Description

A DPO can fulfill data-subject obligations on any party and prove erasure. **Covers FR-Admin-4**; delivers AR-Gdpr-Export/Erased/Records, UX-DR6/UX-DR9, and the D7 EventStore contract — split into an approval-gated backend story (**3.5**) and the report UI that consumes it (**3.6**). Wraps existing AdminPortal GDPR panels; uses `IAdminPortalGdprClient`.

## Outcome

Verify Admin GDPR erase, restriction, consent, export, processing records and contract-backed verification.

## Requirements

- R1 (parent R5): DPO/Admin users can request erasure with typed-name confirmation, restrict and lift processing restrictions, record and revoke consent, export data under Art.20, and view processing records under Art.30. The verification report must show completion only after the service persists the certificate and commits the terminal erasure events. Stories 3.5 and 3.6 supply the bounded D7 certificate and report UI. The matrix tracks the deployed erasure and replica checks separately. GDPR operations must avoid PII leakage and use the existing typed clients (`IAdminPortalGdprClient`, `IErasureVerificationService`).

## Constraints

- C1–C5, C7 and C9 for GDPR operations and honest evidence.

## Done when

- Verify Admin GDPR erase, restriction, consent, export, processing records and contract-backed verification.

## Boundaries

- Does not claim operational readiness beyond the checks evidenced in the source PRD.

## References

- Parent — _bmad-output/initiative-parties/initiative-parties.md
- Source — _bmad-output/initiative-parties/archive-v6/epics.md, Epic 3
- Companion — _bmad-output/initiative-parties/architecture/architecture.md
- Companion — _bmad-output/initiative-parties/ux-parties-2026-06-09/DESIGN.md
- Companion — _bmad-output/initiative-parties/ux-parties-2026-06-09/EXPERIENCE.md

## Notes

- Retrospective: [Admin — GDPR / DPO Operations](epic-admin-gdpr-dpo-operations-retrospective.md)
