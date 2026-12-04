---
type: "epic"
title: "App Foundation & Secure Sign-In"
parent: "initiative-parties"
status: "done"
covers: ["R1"]
sources: ["_bmad-output/initiative-parties/archive-v6/epics.md"]
companions: ["_bmad-output/initiative-parties/architecture/architecture.md", "_bmad-output/initiative-parties/ux-parties-2026-06-09/DESIGN.md", "_bmad-output/initiative-parties/ux-parties-2026-06-09/EXPERIENCE.md"]
---

# App Foundation & Secure Sign-In

## Description

Stand up the `parties-ui` host and deliver secure sign-in with role-based landing, plus the shared security, freshness, accessibility, and shell foundation every later epic consumes. **Covers FR-Shell** and establishes AR-Starter, D1, D2, D3, D5, D6, D10, AR-StatusMap, UX-DR1/2/3/4/5/6/8/10/12, and the D9 a11y gate.

## Outcome

Verify role-aware routing, fail-closed binding, live freshness, accessibility and host readiness.

## Requirements

- R1 (parent R1): Authenticate users through host-owned OIDC, preserve return URLs, and route users to the correct area by role. Admin or TenantOwner users land in Admin; Consumer users land in Consumer. A principal holding both Admin and Consumer roles lands in Admin (the shell checks Admin-policy roles first); an authenticated principal with neither role sees a fail-closed no-area state. There is no separate DPO role: DPO duties are performed under the Admin policy. Navigation is policy-gated so Admin and Consumer entries do not cross-render. Consumers without exactly one verified `party_id` claim land in the fail-closed `NoPartyBinding` state, never on a data screen.

## Constraints

- C1–C9 as applicable to the host, role boundary, freshness, responsive shell and release checks.

## Done when

- Verify role-aware routing, fail-closed binding, live freshness, accessibility and host readiness.

## Boundaries

- Does not claim operational readiness beyond the checks evidenced in the source PRD.

## References

- Parent — _bmad-output/initiative-parties/initiative-parties.md
- Source — _bmad-output/initiative-parties/archive-v6/epics.md, Epic 1
- Companion — _bmad-output/initiative-parties/architecture/architecture.md
- Companion — _bmad-output/initiative-parties/ux-parties-2026-06-09/DESIGN.md
- Companion — _bmad-output/initiative-parties/ux-parties-2026-06-09/EXPERIENCE.md

## Notes

- Retrospective: [App Foundation & Secure Sign-In](epic-app-foundation-secure-sign-in-retrospective.md)
