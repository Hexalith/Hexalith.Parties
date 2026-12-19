---
title: 'Attribute GDPR domain events to the authenticated gateway actor'
type: bugfix
ticket: '2'
created: '2026-12-19'
status: draft
baseline_revision: ''
route: full
route_source: pinned
risk: high
review: ''
review_source: ''
lenses_ran: []
review_loop_iteration: 0
context:
  - _bmad-output/initiative-parties/parties-ui-prd/parties-ui-prd.md
  - _bmad-output/initiative-parties/sprint-change-proposal-2026-11-20/sprint-change-proposal-2026-11-20.md
  - _bmad-output/initiative-parties/architecture/epic-8-domain-focus-2026-07-06/epic-8-domain-focus-2026-07-06.md
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Traces:** REQ-01, REQ-02, REQ-03, REQ-04, REQ-05, REQ-06, REQ-07, REQ-08, REQ-09

**Problem:** Fixed roles and caller-controlled actor fields can misattribute GDPR actions and contradict Article 30 records.

**Approach:** Bind all six writes to the authenticated gateway `CommandEnvelope.UserId`. Verify two users through persisted processing records and keep replay independent of new identity checks.

## Boundaries & Constraints

**Always:** Preserve additive public contracts (I5), both erasure entry points and Article 18(3) (I7), historical data and private diagnostics (I8, NFR3, NFR4).

**Never:** Trust payload actors or extensions, infer historical users, change lifecycle rules, or touch blocked stories 8.7–8.9, UI relay, MCP, or platform dependencies.

## I/O & Edge-Case Matrix

| ID | Input | Expected behavior |
|---|---|---|
| REQ-01 | When A requests erasure | RequestedBy shall equal A. |
| REQ-02 | When B cancels pending erasure | CancelledBy shall equal B. |
| REQ-03 | When A grants consent | GrantedBy shall equal A. |
| REQ-03 | When B revokes consent | RevokedBy shall equal B. |
| REQ-04 | When A restricts processing | RestrictedBy shall equal A. |
| REQ-04 | When B lifts restriction | LiftedBy shall equal B. |
| REQ-05 | When each event projects | The corresponding processing record shall match its actor by sequence. |
| REQ-06 | If gateway identity is null, empty or whitespace | The processor shall deny admission with zero events, even with a payload actor. |
| REQ-07 | When replay sees an absent, null, empty, admin, consumer or unknown actor | State shall restore without inferring identity. |
| REQ-08 | When projecting those events | ActorId shall retain trimmed envelope attribution or the existing system fallback. |
| REQ-09 | When attribution is persisted | Only opaque gateway IDs shall appear as new actors. |
| NFR3, I8 | When processing succeeds or fails | Logs shall exclude actors and personal data. |

</frozen-after-approval>

## Code Map

- `src/Hexalith.Parties/Domain/PartyDomainProcessor.cs` resolves command types before validation and unprotection. Both interfaces share this path.
- `src/Hexalith.Parties/Domain/PartyAggregate.cs` has six static handlers. SDK discovery injects a third CommandEnvelope parameter. Keep one overload per command.
- `src/Hexalith.Parties.Contracts/Events/` and `ValueObjects/ConsentRecord.cs` contain required actor members. SDK replay uses its own JSON options. ConsentHistory retains grant and revoke values.
- `src/Hexalith.Parties.Projections/Handlers/PartyProcessingActivityFold.cs` already uses event metadata in CreateRecord. Preserve it across live delivery and rebuild.

## Tasks & Acceptance

**Execution:**
- [ ] In `tests/Hexalith.Parties.Tests/Domain/GdprActorAttributionTests.cs`, exercise the matrix through the processor, SDK replay and detail handler with stored processing records, conflicting actors and captured logs.
- [ ] In `src/Hexalith.Parties/Domain/`, share actor validation across processor admission and six envelope-aware handlers. Replace role literals and payload normalization.
- [ ] In `tests/Hexalith.Parties.Server.Tests/Aggregates/`, supply test envelopes to direct callers and check existing state guards.
- [ ] In `src/Hexalith.Parties.Contracts/`, allow omitted actors in historical erasure, consent and nested consent reads. Keep unrelated required checks and public API intact.
- [ ] In `docs/architecture.md`, record the approved identifier and replay rules.

**Acceptance Criteria:**
- REQ-09, I5 — When a caller supplies a conflicting ActorUserId, emitted attribution shall remain the authenticated ID.
- I7 — While restricted, consent edits shall remain allowed. While erasure is underway, they shall remain rejected.
- I7 — When deletion has begun, cancellation shall remain rejected.

## Implementation Notes

## Plan Change Log

## Review Triage Log

## Design Notes

Use the SDK authorization denial path (UnauthorizedAccessException, mapped to 403) before payload validation. DomainResult.Rejection requires a persisted rejection event and an empty result acknowledges a no-op. Reject obvious email, display-name and control-character inputs without disclosing values. The gateway owns opaque subject issuance. Preserve the metadata-based fold because old payloads may contain untrusted actors.

## Verification

- Use `run-with-temp` for isolated package-mode Release builds and run `dotnet test --project <project> --configuration Release --no-build --no-restore` per affected project. Cover Hexalith.Parties.Tests domain and gateway classes, Server.Tests aggregates, Projections.Tests handlers and Contracts.Tests API snapshot.
- Check stored actor IDs, successful replay outcomes and absence of synthetic privacy markers in diagnostics. Run `git diff --check` with CRLF handling.
