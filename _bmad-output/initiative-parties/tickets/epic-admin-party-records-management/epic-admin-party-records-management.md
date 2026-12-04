---
type: "epic"
title: "Admin — Party Records Management"
parent: "initiative-parties"
status: "done"
covers: ["R2", "R3", "R4"]
sources: ["_bmad-output/initiative-parties/archive-v6/epics.md"]
companions: ["_bmad-output/initiative-parties/architecture/architecture.md", "_bmad-output/initiative-parties/ux-parties-2026-06-09/DESIGN.md", "_bmad-output/initiative-parties/ux-parties-2026-06-09/EXPERIENCE.md"]
after: ["epic-app-foundation-secure-sign-in"]
---

# Admin — Party Records Management

## Description

An admin/tenant-owner can search, filter, view, create, edit, and link Person & Organization records within their tenant. **Covers FR-Admin-1, FR-Admin-2, FR-Admin-3**; delivers D11/UX-DR7 and threads NFR1/NFR2/NFR5. All work lives in `AdminPortal` + `Picker`.

## Outcome

Verify Admin list search and paging, detail states, create/edit validation and accessible picker linking.

## Requirements

- R1 (parent R2): Admins can search and filter parties server-side by display name, party type, and active state. The list supports paging, row-to-detail navigation, stale/degraded read handling per the NFR2 freshness contract, last-known rendering, and accessible keyboard navigation.
- R2 (parent R3): Admins can view the full `PartyDetail`, including lifecycle state and freshness. The detail view provides entry points to edit and GDPR operations. Missing or erased parties render PII-free tombstone states.
- R3 (parent R4): Admins can create and edit Person and Organization parties through validated forms; the validation rules are owned by the architecture's domain validation contract (rejections surface as `PartyCommandValidationRejected`). Person/Organization selection uses a real radiogroup, and the form embeds the in-form `<hexalith-party-picker>` to link a related party under the UX-DR7 WAI-ARIA combobox contract (delivered by Story 2.5). Route ids are authoritative on edit, validation errors are announced accessibly, and successful commands use optimistic UI plus projection reconciliation.

## Constraints

- C1–C3, C5–C7 and C9 for the Admin-area contracts.

## Done when

- Verify Admin list search and paging, detail states, create/edit validation and accessible picker linking.

## Boundaries

- Does not claim operational readiness beyond the checks evidenced in the source PRD.

## References

- Parent — _bmad-output/initiative-parties/initiative-parties.md
- Source — _bmad-output/initiative-parties/archive-v6/epics.md, Epic 2
- Companion — _bmad-output/initiative-parties/architecture/architecture.md
- Companion — _bmad-output/initiative-parties/ux-parties-2026-06-09/DESIGN.md
- Companion — _bmad-output/initiative-parties/ux-parties-2026-06-09/EXPERIENCE.md

## Notes

- Retrospective: [Admin — Party Records Management](epic-admin-party-records-management-retrospective.md)
