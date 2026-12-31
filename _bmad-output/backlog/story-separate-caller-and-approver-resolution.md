---
id: 12
type: story
title: "Verify callers and resolve predefined approvers separately"
okrs: []
invariants: []
context:
  - "_bmad-output/initiative-parties/EXT-PARTIES-IDENTITY-1-scope-approved-2026-12-27.md"
  - "_bmad-output/initiative-parties/EXT-PARTIES-IDENTITY-1-owner-response-2026-12-27.md"
after: [11]
refined: true
hitl: false
risk: high
---

# Verify callers and resolve predefined approvers separately

## Description

Use the protected current state from the binding story to verify a caller or look up a predefined candidate through separate authorized public operations. Supply one versioned Contracts and Client behavior for both modes of the installed verifier.

## Requirements

- **REQ-01** WHEN verifying a Human caller, Parties shall require the authenticated subject's exact current tenant, Party, stable actor and binding version.
- **REQ-02** WHEN a trusted resolver presents only the scoped candidate `PartyId` for the dedicated purpose, Parties shall select the sole current binding for an eligible Human from authoritative state.
- **REQ-03** IF the caller attempts to supply a candidate actor, claim, alias or unauthorized target, THEN Parties shall refuse the lookup.
- **REQ-04** WHEN qualifying the selected actor, Parties shall require Platform confirmation of active registry status and revision bound to the same tenant, Party, observation and binding.
- **REQ-05** IF any authority, source head or binding changes during asynchronous work through admission, THEN the resolver shall discard the result pending fresh resolution.
- **REQ-06** WHEN a current observation succeeds, Parties shall return only the version, tenant, Party, classification, active/restricted/erasing-or-erased flags, positive position, observation ID and in-request UTC observation time plus qualified Human evidence where applicable.
- **REQ-07** WHEN the result qualifies a Human, Parties shall include only the stable non-PII `AuthenticatedHumanActorId`, actor revision, `HumanActorBindingVersion` and validity interval as binding evidence.
- **REQ-08** IF a scenario 5 refusal condition applies, THEN the public operation shall return a typed failure without usable binding evidence.
- **REQ-09** IF the response fails scope, version, freshness, classification, completeness or validity checks, THEN the client shall refuse it.
- **REQ-10** WHEN an Organization resolves by exact tenant and ID, Parties shall report its classification and liveness without Human authority.

## Invariants & Boundaries

No profile data, historical fallback, optional-actor shortcut or new public host route. Protect both purposes through the gateway. Agents owns policy and action records. Preserve the history API and deadline, cancellation and authorization checks.

## Verification

| Requirements | Exercise | Observable result |
| --- | --- | --- |
| 01–04 | Use two subjects and two tenants without retained history. Swap callers, candidate permissions, targets and proof bindings. | Exact callers and permitted Party-only candidates succeed. Cross-purpose or foreign requests yield no foreign read or mutation. |
| 04–05, 08–09 | Disable before cleanup, rebind while awaiting confirmation, expire at admission, regress the clock or source, replay an old observation. | No usable result. Fresh resolution is required. |
| 06–10 | Compare the response field set across both reads and all scenario 5 negatives. Exercise non-Humans at configuration and runtime with Agents contract examples. | No profile or custody data. Predefined non-Human maps to `ApproverPartyInvalid(NonHuman)` and contributes no runtime approver. |
| 06–09 | Use identical vectors against the source client and a package-only candidate. | Same accepted fields and typed failures. Candidate packaging gives no released-package proof. |

Verify: Run both public reads with no expected actor on the candidate request. Only the dedicated resolver may obtain the qualified candidate. Repeat after revocation and check that neither path discloses a binding.

## References

- Contract — [_bmad-output/initiative-parties/EXT-PARTIES-IDENTITY-1-scope-approved-2026-12-27.md](../initiative-parties/EXT-PARTIES-IDENTITY-1-scope-approved-2026-12-27.md), Approved compatibility scenarios 4–7.
- Owner dependencies — [_bmad-output/initiative-parties/EXT-PARTIES-IDENTITY-1-owner-response-2026-12-27.md](../initiative-parties/EXT-PARTIES-IDENTITY-1-owner-response-2026-12-27.md), Owner inputs and delivery order.

## Notes

- Decision: 2026-12-27 — The project owner approved this story in the [delivery plan](../initiative-parties/EXT-PARTIES-IDENTITY-1-owner-response-2026-12-27.md#decision-record). The project owner later authorized development under the single-maintainer workflow.
- On 2026-12-31 the project owner approved the development implementation of all ten requirements. The [verification and review record](story-separate-caller-and-approver-resolution-result.md) covers the Platform, Tenants and EventStore authorization exchange, the Agents contract example and both client modes.
- Production activation remains disabled. [Story 13](story-verify-installed-parties-identity.md) retains installed qualification.
- High risk because candidate lookup could grant another actor's authority. Also test alias changes between selection and confirmation.
