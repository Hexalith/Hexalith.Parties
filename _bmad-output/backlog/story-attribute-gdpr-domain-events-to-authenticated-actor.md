---
id: 2
type: story
title: "Attribute GDPR domain events to the authenticated gateway actor"
okrs: []
invariants: []
context:
  - "_bmad-output/initiative-parties/parties-ui-prd/parties-ui-prd.md"
  - "_bmad-output/initiative-parties/sprint-change-proposal-2026-11-20/sprint-change-proposal-2026-11-20.md"
  - "_bmad-output/initiative-parties/architecture/epic-8-domain-focus-2026-07-06/epic-8-domain-focus-2026-07-06.md"
after: []
refined: true
hitl: false
risk: high
---

# Attribute GDPR domain events to the authenticated gateway actor

## Description

Replace hardcoded literal actor strings on new GDPR domain events with the authenticated opaque actor identifier from gateway command metadata so domain events and Article 30 processing records agree for every distinct user while preserving replay of historical events. This delivers `audit-gdpr-actor-attribution`.

## Requirements

- **REQ-01 — Erasure request attribution:** WHEN an authenticated caller submits an erasure request, the Parties domain processor shall record the authenticated opaque actor identifier on the erasure event.
- **REQ-02 — Erasure cancellation attribution:** WHEN an authenticated caller cancels a pending erasure, the Parties domain processor shall record the authenticated opaque actor identifier on the cancellation event.
- **REQ-03 — Consent attribution:** WHEN an authenticated caller records or revokes consent, the Parties domain processor shall record the authenticated opaque actor identifier on the consent event.
- **REQ-04 — Restriction attribution:** WHEN an authenticated caller restricts processing or lifts a restriction, the Parties domain processor shall record the authenticated opaque actor identifier on the restriction event.
- **REQ-05 — Event and Article 30 agreement:** WHEN two distinct authenticated callers execute GDPR operations, the Parties projection handler shall record each domain event's opaque actor identifier on its processing record.
- **REQ-06 — Missing actor identity rejection:** IF a new GDPR command arrives without an authenticated gateway actor identifier, THEN the Parties domain processor shall reject the command without emitting events.
- **REQ-07 — Historical aggregate replay compatibility:** WHEN the Parties host replays historical GDPR events carrying missing or legacy literal actor values, the aggregate shall rehydrate without fabricating an identity.
- **REQ-08 — Historical projection replay compatibility:** WHEN the Parties projection handler replays historical GDPR events carrying missing or legacy literal actor values, the handler shall preserve existing fallback attribution.
- **REQ-09 — Opaque identifier hygiene:** WHEN the Parties host persists GDPR actor attribution, the host shall record the opaque gateway identifier without personal names or email addresses.

## Invariants & Boundaries

- Governing constraints: `NFR3` (no PII in logs, telemetry, or records), `NFR4` (GDPR honesty), Epic 8 `I5` (additive-only public contracts), `I7` (GDPR legal semantics and two-front-door erasure), and `I8` (no-leak diagnostics and Art. 30 processing records).
- Must not change: Existing public contract wire compatibility for historical events, two-front-door erasure semantics, Art. 18(3) restriction guards, or client-caller trust boundaries (clients must not spoof actor attribution over authenticated gateway metadata).

## Verification

| Case / ID | Input / Condition | Expected Observable Output | Check Method |
| --- | --- | --- | --- |
| REQ-01, REQ-02 | Authenticated caller A submits `EraseParty`, authenticated caller B submits `CancelPartyErasure` | Emitted events record caller A and caller B opaque IDs rather than `"admin"` or `"consumer"` | Automated domain/processor test |
| REQ-03, REQ-04 | Authenticated callers A and B submit consent and restriction commands | Emitted events record caller A and caller B opaque IDs rather than `"unknown"` | Automated domain/processor test |
| REQ-05 | Two distinct callers run GDPR operations through projection fold | Domain event actor fields match projected `ProcessingActivityRecord.ActorId` for both callers | Automated domain + projection test |
| REQ-06 | New GDPR command arrives with empty or whitespace gateway actor metadata | Command fails closed with rejection; zero events emitted | Automated negative test |
| REQ-07, REQ-08 | Aggregate and projection replay historical events with null, empty, `"admin"`, `"consumer"`, or `"unknown"` actor fields | State and processing records rehydrate identically without substituting a synthetic user ID | Automated replay test |
| REQ-09 | Opaque gateway user ID applied across command, event, and log paths | Only opaque ID persisted on events/records; zero PII leaked to logs | Automated privacy/no-leak test |

Verify: Run the domain and projection tests covering two distinct authenticated callers performing erase, cancel, consent, and restriction commands, and confirm that emitted events and Article 30 processing records show matching opaque actor IDs while historical legacy events replay unchanged.

## References

- initiative — _bmad-output/initiative-parties/initiative-parties.md, section Notes (`audit-gdpr-actor-attribution`)
- change-proposal — _bmad-output/initiative-parties/sprint-change-proposal-2026-11-20/sprint-change-proposal-2026-11-20.md, section Implementation handoff (`audit-gdpr-actor-attribution`)
- prd — _bmad-output/initiative-parties/parties-ui-prd/parties-ui-prd.md, section Functional Requirements (`FR-Admin-4`, `FR-Consumer-3`, `FR-Consumer-4`) and Non-Functional Requirements (`NFR3`, `NFR4`)
- architecture — _bmad-output/initiative-parties/architecture/epic-8-domain-focus-2026-07-06/epic-8-domain-focus-2026-07-06.md, section 3. Invariants (`I5`, `I7`, `I8`)

## Notes

- Risk rationale (high): GDPR audit trails are legal compliance evidence; breaking historical event replay or allowing client-supplied actor spoofing would corrupt regulated audit records.
- Extra high-risk check beyond criteria: Verify with a negative test that a caller-supplied `ActorUserId` differing from the authenticated gateway `CommandEnvelope.UserId` cannot spoof attribution on emitted events.
- Decision: 2026-12-19 — Authenticated gateway `CommandEnvelope.UserId` (the opaque identifier already consumed by `PartyProcessingActivityFold`) is the approved opaque identity for new GDPR domain events; `risk: high` confirmed.
