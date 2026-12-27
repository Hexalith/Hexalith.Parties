---
id: 11
type: story
title: "Maintain protected current Human bindings without history custody"
okrs: []
invariants: []
context:
  - "_bmad-output/initiative-parties/EXT-PARTIES-IDENTITY-1-scope-approved-2026-12-27.md"
  - "_bmad-output/initiative-parties/EXT-PARTIES-IDENTITY-1-owner-response-2026-12-27.md"
after: [10]
refined: true
hitl: false
risk: high
---

# Maintain protected current Human bindings without history custody

## Description

Use the receipt story's isolated restart fixture to establish, replace and revoke one protected current binding. The two current reads in the next story consume the resulting authoritative Party state.

## Requirements

- **REQ-01** WHEN a distinct authorized writer supplies verified operator provenance and matching tenant, Party revision, actor revision and binding version, Parties shall establish one current binding for an active, unrestricted, unerased Person and verified active actor.
- **REQ-02** IF authority, provenance, scope, revision, version or establishment eligibility fails, THEN Parties shall refuse the change without granting authority.
- **REQ-03** WHEN a valid rebind occurs at UTC instant T, Parties shall replace the predecessor with one eligible successor at the shared exclusive and inclusive boundary T.
- **REQ-04** WHEN an authorized writer revokes the exact current binding, Parties shall close it at the exclusive UTC boundary even if the actor was disabled first.
- **REQ-05** WHEN a transition commits, Parties shall advance the binding version exactly once.
- **REQ-06** WHEN an authorized delivery repeats the immutable transition intent, Parties shall return its original outcome without changing current state.
- **REQ-07** IF intent diverges or a competing write supersedes its preconditions, THEN Parties shall refuse the stale change without restoring a predecessor.
- **REQ-08** WHEN history custody and the retained reader are absent, Parties shall recover protected current state from the authoritative current stream across restart.
- **REQ-09** IF protection or replay cannot establish the exact state, THEN Parties shall fail closed without skipping legacy data.
- **REQ-10** IF qualified historical custody is absent, THEN `ResolveAtAsync` shall refuse attribution regardless of current state.

## Invariants & Boundaries

Keep the historical event, snapshot, retention, erasure and expired-key safeguards. No plaintext fallback, fabricated custody, historical backfill, new snapshot enablement or history rewrite. Preserve ordinary Party operations and operator verification. Disablement never authorizes a new grant. The next story checks immediate loss of read eligibility.

## Verification

| Requirements | Exercise | Observable result |
| --- | --- | --- |
| 01–05 | Establish A, rebind to B, revoke B. Check immediately before, at and after each boundary. Reverse disable and revoke order. | One active interval at most, with `[ValidFrom, ValidUntil)` semantics. One version step per success. No active successor after revoke. |
| 02, 06–07 | Repeat each transition after restart. Race rebind against revoke. Change operator proof, tenant, actor or version. | Exact authorized retries append nothing. Only one race winner. No cross-tenant access or regained authority. |
| 08–10 | Inspect protected persisted bytes and replay with neither history service. Repeat with a legacy stream, unreadable protection and an unqualified action-time query. | Current-only recovery works. Legacy controls remain enforced. Unreadable state and unqualified history yield no attribution. |

Verify: Compare the last version and intervals before and after fresh service construction. Inspect stored events and any supported snapshots for clear actor material.

## References

- Contract — [_bmad-output/initiative-parties/EXT-PARTIES-IDENTITY-1-scope-approved-2026-12-27.md](../initiative-parties/EXT-PARTIES-IDENTITY-1-scope-approved-2026-12-27.md), Approved compatibility scenarios 3 and 7.
- Owner dependencies — [_bmad-output/initiative-parties/EXT-PARTIES-IDENTITY-1-owner-response-2026-12-27.md](../initiative-parties/EXT-PARTIES-IDENTITY-1-owner-response-2026-12-27.md), Owner inputs and delivery order.

## Notes

- Decision: 2026-12-27 — The project owner approved this story in the [delivery plan](../initiative-parties/EXT-PARTIES-IDENTITY-1-owner-response-2026-12-27.md#decision-record). Starting work requires a separate decision.
- Unknown: Parties Security and domain owners must agree on current protection, validity, existing-stream handling and rollback with EventStore. Platform must supply a separately admitted revocation contract for disabled targets.
- High risk because replay could revive a revoked actor. Also verify that an interrupted transition cannot expose a half-applied rebind.
