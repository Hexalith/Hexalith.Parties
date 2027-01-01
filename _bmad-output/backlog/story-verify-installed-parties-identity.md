---
id: 13
type: story
title: "Verify installed identity with source and released clients"
okrs: []
invariants: []
context:
  - "_bmad-output/initiative-parties/EXT-PARTIES-IDENTITY-1-scope-approved-2026-12-27.md"
  - "_bmad-output/initiative-parties/EXT-PARTIES-IDENTITY-1-owner-response-2026-12-27.md"
after: [12]
refined: true
hitl: true
risk: high
---

# Verify installed identity with source and released clients

## Description

Give the Parties maintainer an executable, independently gated compatibility command for the seven approved scenarios using the preceding public operations. The maintainer coordinates the exact target and evidence date with the other owners.

## Requirements

- **REQ-01** WHEN preparing the commitment, the maintainer shall provide the literal command, working directory, immutable verifier, seven-case manifest and sanitized installation input references defined in the owner response.
- **REQ-02** IF any required pin, authority, dependency or execution permission is missing or mismatched, THEN the verifier shall stop before any installed contact.
- **REQ-03** WHEN eligible for an owner run, the verifier shall exercise every approved case out of process through the installed authenticated gateway with source and released-package clients.
- **REQ-04** WHEN comparing the two client runs, the verifier shall require equivalent decisions, receipt semantics and persisted results on the same accepted installation.
- **REQ-05** WHEN checking scenario 6, the verifier shall compare current observations against the agreed Agents configuration and runtime eligibility cases.
- **REQ-06** WHEN verifying isolation, the verifier shall check both tenants' persisted state and absence of foreign reads across faults and restart.
- **REQ-07** IF a case fails, drifts, skips, substitutes a fixture or lacks positive or persisted proof, THEN the verifier shall exit unsuccessfully.
- **REQ-08** WHEN reporting a run, the verifier shall emit the sanitized per-case evidence specified in the owner response.

## Invariants & Boundaries

Keep the bundled verifier and all readiness checks intact. Use independent owner checks and approved consumer contract vectors. No activation of Agents consumer paths or assumption of joint authority. No secrets, profiles or raw identifiers in diagnostics. Preserve the historical refusal.

## Verification

| Requirements | Exercise | Observable result |
| --- | --- | --- |
| 01–02 | Offline review of actual executable entry point and input handling. Omit a digest, change a target, supply an ineligible record. | Deterministic refusal before contact. No simulated success claim. |
| 03–04 | Check both modes against the same seven cases, including second assignment, lost acknowledgement, membership substitution and disabled actors. | One assignment before creation, original receipt, immutable membership identity, matching versions and intervals, immediate disablement denial. |
| 03, 05 | Check caller versus candidate purposes. Vary roles, participation, Facilitator status, read access and caller, editor or requester aliases. | Apply AD-8 at configuration and runtime. Exclude conflicted actors. Preserve observed actor, version and interval for the action. |
| 03, 06 | Swap proofs and targets across tenants. Remove historical services and restart. | Current operations still work. No foreign reads or changes. Historical lookup refuses. |
| 07–08 | Offline checks of evidence handling with missing cases, altered source attribution, unequal client results and missing restart observations. | Every incomplete set fails. Diagnostics contain only sanitized references. |

Verify: Before commitment, inspect the pinned runner and repeat its offline negative checks. After acceptance and prerequisite clearance, only the registered owner command can produce the installed Level 4 receipt. Track that run separately from verifier delivery.

## References

- Contract — [_bmad-output/initiative-parties/EXT-PARTIES-IDENTITY-1-scope-approved-2026-12-27.md](../initiative-parties/EXT-PARTIES-IDENTITY-1-scope-approved-2026-12-27.md), Approved compatibility scenarios 1–7.
- Owner dependencies — [_bmad-output/initiative-parties/EXT-PARTIES-IDENTITY-1-owner-response-2026-12-27.md](../initiative-parties/EXT-PARTIES-IDENTITY-1-owner-response-2026-12-27.md), Owner inputs and delivery order, Verifier and evidence date.

## Notes

- Decision: 2026-12-27 — The project owner approved this story in the [delivery plan](../initiative-parties/EXT-PARTIES-IDENTITY-1-owner-response-2026-12-27.md#decision-record).
- Decision: 2026-12-31 — Accepted REQ-01 through REQ-08 for verifier development at `7fd6c173cb9dc71ece5cac4cc423574352375971` under the project owner's conditional approval. See the [acceptance check](story-verify-installed-parties-identity-result.md#development-acceptance).
- The [owner gates](../initiative-parties/initiative-parties.md#identity-qualification) retain the exact installation, joint input inventory, schedule, independent controls and every exercised dependency. Development acceptance grants no execution permission.
- High risk because a false pass could open consumer gates. Also check that a package-mode process loading a local project assembly cannot pass.
- Story 12 development interface — VerifyPartyCallerAsync requires the exact actor and binding version. ResolvePredefinedApproverAsync accepts only PartyId in tenant scope. Both v1 observations echo a fresh X-Correlation-ID. See [development evidence](story-separate-caller-and-approver-resolution-result.md) for the conditional gateway exchange, local vectors and outstanding installation prerequisites.
