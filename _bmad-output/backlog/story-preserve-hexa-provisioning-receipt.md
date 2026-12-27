---
id: 10
type: story
title: "Preserve the original hexa provisioning receipt across retries"
okrs: []
invariants: []
context:
  - "_bmad-output/initiative-parties/EXT-PARTIES-IDENTITY-1-scope-approved-2026-12-27.md"
  - "_bmad-output/initiative-parties/EXT-PARTIES-IDENTITY-1-owner-response-2026-12-27.md"
after: []
refined: true
hitl: false
risk: high
---

# Preserve the original hexa provisioning receipt across retries

## Description

Give the Parties maintainer an isolated regression check for the original Branch B Organization receipt. The next story reuses its two-tenant persistence and restart fixture without historical custody.

## Requirements

- **REQ-01** WHEN an admitted Agents Service Principal submits the assigned v1 intent, Parties shall derive the reserved Party ULID using the approved tenant and Agent mapping.
- **REQ-02** WHEN the mapped slot is free, Parties shall persist Organization creation, display name and one immutable provisioning marker in a single append.
- **REQ-03** WHEN provisioning succeeds, the public client shall return the exact intent with the original positive marker position and original `SourceId`.
- **REQ-04** WHEN concurrent or repeated deliveries carry that intent, Parties shall recover the original receipt without another creation or marker.
- **REQ-05** IF the intent diverges or an unmarked Party occupies the slot, THEN Parties shall return a typed conflict without replacing the identity.
- **REQ-06** IF scope or workload admission fails or generic creation targets the reserved ID, THEN Parties shall refuse the mutation.
- **REQ-07** IF the acknowledgement lacks a matching, complete receipt, THEN the client shall report failure without inferring success.
- **REQ-08** WHEN current liveness changes after issuance, Parties shall preserve the original receipt independently of eligibility.

## Invariants & Boundaries

Keep the v1 wire contract and the frozen bundled fixtures intact. Use separate synthetic tests with real Parties handling, disposable persistence and simulated admission. No installed traffic. Agents owns the single assignment before creation and refuses legacy label, link or replacement paths. The mapping alone allows multiple Agent IDs.

## Verification

| Requirements | Exercise | Observable result |
| --- | --- | --- |
| 01–04, 08 | Freeze all seven intent fields. Use the same Agent ULID in two tenants. Race fresh delivery IDs, discard an acknowledgement, restart from storage, deactivate and retry. | Different mapped IDs. Each stream has one creation and marker. Replies match stored intent, revision and source through restart. Inactivity confers no authority. |
| 05–06 | Change one intent field at a time for the original slot, preoccupy it, swap proofs and scopes, use tenant roles or generic create paths. | Typed refusal, no new ownership, no foreign read or mutation. Inspect both streams and access observations. |
| 07 | Return an empty success, foreign intent, nonpositive revision or blank source. | No usable receipt. |

Verify: Replay the synthetic lost-acknowledgement case with both history services absent. For Agent `01HX0000000000000000000001`, check `tenant-a` maps to `0000000000TXYDY097JGTSDVEX` and `tenant-b` to `0000000000T5XCJN74D4TBDG0Y`. Compare the typed retry response to the first persisted marker after rebuilding the services.

## References

- Contract — [_bmad-output/initiative-parties/EXT-PARTIES-IDENTITY-1-scope-approved-2026-12-27.md](../initiative-parties/EXT-PARTIES-IDENTITY-1-scope-approved-2026-12-27.md), Approved compatibility scenarios 1, 2 and 7.
- Owner dependencies — [_bmad-output/initiative-parties/EXT-PARTIES-IDENTITY-1-owner-response-2026-12-27.md](../initiative-parties/EXT-PARTIES-IDENTITY-1-owner-response-2026-12-27.md), Owner inputs and delivery order.

- Test vectors — [AgentPartyProvisioningTests](../../tests/Hexalith.Parties.Server.Tests/Aggregates/AgentPartyProvisioningTests.cs), DeterministicMapping_IsTenantSpecificAndReserved.

## Notes

- Decision: 2026-12-27 — The project owner approved this story in the [delivery plan](../initiative-parties/EXT-PARTIES-IDENTITY-1-owner-response-2026-12-27.md#decision-record). Starting work requires a separate decision.
- High risk because a retry could replace a tenant identity. Also test a rejection-only prefix so the revision cannot be hard-coded.
- Record any product gap exposed by the new tests. Preserve the existing bundled delivery and its refusal paths.
