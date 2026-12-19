---
id: 3
type: story
title: "Wire gateway token relay on standalone Parties UI clients"
okrs: []
invariants: []
context:
  - "_bmad-output/initiative-parties/parties-ui-prd/parties-ui-prd.md"
  - "_bmad-output/initiative-parties/architecture/architecture.md"
  - "_bmad-output/initiative-parties/ux-parties-2026-06-09/DESIGN.md"
  - "_bmad-output/initiative-parties/ux-parties-2026-06-09/EXPERIENCE.md"
  - "_bmad-output/initiative-parties/sprint-change-proposal-2026-11-20/sprint-change-proposal-2026-11-20.md"
after: []
refined: true
hitl: false
risk: high
---

# Wire gateway token relay on standalone Parties UI clients

## Description

Reuse the existing gateway authorization registration on the standalone Parties UI host's query, command, and GDPR HTTP clients so authenticated users access only their own authorized gateway resources, expired sessions fail closed, and concurrent user sessions stay isolated. This delivers `audit-standalone-token-relay` while preserving the frozen host continuity boundary.

## Requirements

- **REQ-01 — Authenticated query relay:** WHEN a signed-in user loads a record in the standalone UI host, the host shall attach gateway authorization to query client requests.
- **REQ-02 — Authenticated command relay:** WHEN a signed-in user submits an update in the standalone UI host, the host shall attach gateway authorization to command client requests.
- **REQ-03 — Authenticated GDPR relay:** WHEN a signed-in user invokes a GDPR action in the standalone UI host, the host shall attach gateway authorization to GDPR client requests.
- **REQ-04 — Expired session read denial:** IF a user session has expired in the standalone UI host, THEN the host shall deny gateway reads with a sign-in required outcome.
- **REQ-05 — Expired session write denial:** IF a user session has expired in the standalone UI host, THEN the host shall deny gateway writes with a sign-in required outcome.
- **REQ-06 — Concurrent session isolation:** WHEN two signed-in users operate concurrent standalone UI sessions, the host shall attach each user's own token without cross-session leakage.
- **REQ-07 — Server-side token containment:** WHEN the standalone UI host relays gateway authorization, the host shall keep OIDC tokens server-side without exposing bearer tokens to the browser.
- **REQ-08 — Degraded header continuity:** WHEN gateway responses include degraded freshness headers, the standalone UI host shall continue propagating degraded metadata alongside gateway authorization.

## Invariants & Boundaries

- Governing constraints: `FR-Shell` (host-owned OIDC, server-side tokens), `NFR2` (degraded-response header propagation), `NFR3` (own-data security and session expiry), Architecture `D3` / `D5` (self-scoped consumer access, scoped DI lifetime under ADR-030), and `EXPERIENCE.md` State Patterns (`SignInRequired`, `Degraded`).
- Must not change: No new public endpoints on `Hexalith.Parties.UI`, no gateway-level data-subject/self principal changes (deferred), no changes to visual branding or UX flows, and no expansion beyond continuity of the standalone UI host.

## Verification

| Case / ID | Input / Condition | Expected Observable Output | Check Method |
| --- | --- | --- | --- |
| REQ-01, REQ-02, REQ-03 | Signed-in user executes read, profile update, and GDPR request through standalone UI DI graph | Outbound query, command, and GDPR requests carry the authenticated user's gateway bearer token | Automated UI host integration test |
| REQ-04, REQ-05 | Session expires before read or update attempt | Gateway calls do not succeed; UI maps outcome to `SignInRequired` | Automated negative host/gateway test |
| REQ-06 | Two signed-in consumers (User A and User B) issue concurrent reads and updates | User A accesses only User A's party with User A's token; User B accesses only User B's party with User B's token; cross-party request is denied | Automated two-session isolation test |
| REQ-07 | Rendered Blazor Server markup, logs, and error responses for signed-in session | Zero bearer tokens or raw authorization headers appear in browser payloads or logs | Automated inspection / no-leak test |
| REQ-08 | Authenticated query response returns `X-Service-Degraded` / `X-Stale-Data-Age` headers | Degraded freshness handler still captures headers alongside auth handler | Automated client pipeline test |

Verify: Run the standalone UI host tests (and gateway qualification test when the local topology runs) confirming that two independent signed-in users can read and update only their own records through the gateway, and that an expired session is denied on both read and write.

## References

- initiative — _bmad-output/initiative-parties/initiative-parties.md, section Notes (`audit-standalone-token-relay`)
- change-proposal — _bmad-output/initiative-parties/sprint-change-proposal-2026-11-20/sprint-change-proposal-2026-11-20.md, section Implementation handoff (`audit-standalone-token-relay`)
- prd — _bmad-output/initiative-parties/parties-ui-prd/parties-ui-prd.md, section Non-Functional Requirements (`NFR3`) and Traceability Matrix (`FR-Shell`, `FR-Consumer-1`, `FR-Consumer-2`, `NFR3`)
- architecture — _bmad-output/initiative-parties/architecture/architecture.md, section Core Architectural Decisions (`D3`, `D5`) and Implementation Patterns & Consistency Rules (`Process Patterns`)
- design — _bmad-output/initiative-parties/ux-parties-2026-06-09/DESIGN.md, section Brand & Style
- ux — _bmad-output/initiative-parties/ux-parties-2026-06-09/EXPERIENCE.md, section State Patterns (`SignInRequired`, `Degraded read`)

## Notes

- Risk rationale (high): Miswiring HTTP client auth handlers in Blazor Server can either leak one user's bearer token into another circuit (critical security breach) or break `ValidateScopes=true` (ADR-030) singleton/scoped lifetimes at startup.
- Extra high-risk check beyond criteria: Boot the standalone UI host with `ValidateScopes=true` and run the Playwright UI/a11y gate (`npm run test:ui`) to verify no DI scope-validation regression or broken anonymous/fixture test boot paths.
- Decision: 2026-12-19 — Reusing the existing `AddHexalithPartiesUiModule` / `AddFrontComposerGatewayAuthorization` registration pattern satisfies standalone host wiring without custom token-forwarding middleware; live OIDC IdP + EventStore gateway qualification runs against the local/hosted topology; `risk: high` confirmed.
