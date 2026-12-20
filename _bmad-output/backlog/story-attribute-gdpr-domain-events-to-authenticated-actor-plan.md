---
title: 'Attribute GDPR domain events to the authenticated gateway actor'
type: bugfix
ticket: '2'
created: '2026-12-19'
status: built
baseline_revision: '063d8185ba56cf96079cd669789623fb87fb279e'
route: full
route_source: auto
risk: high
review: thorough
review_source: pinned
lenses_ran: [blind-hunter, edge-case-hunter, verification-gap, intent-alignment]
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

- `src/Hexalith.Parties/Domain/PartyDomainProcessor.cs` routes both interfaces through `TryRejectInvalidPayloadAsync`. Check the resolved command type before validator lookup or unprotection.
- `src/Hexalith.Parties/Domain/PartyAggregate.cs` supports SDK injection of a third `CommandEnvelope` parameter. Keep one handler per command.
- `src/Hexalith.Parties.Contracts/Events/` and `ValueObjects/ConsentRecord.cs` declare required actor properties. SDK replay uses its own JSON options. Preserve `ConsentHistory` and restriction defaults.
- `src/Hexalith.Parties.Projections/Handlers/PartyProcessingActivityFold.cs` uses event metadata in `CreateRecord`. Preserve this for live delivery and rebuild.

## Tasks & Acceptance

**Execution:**
- [x] In `tests/Hexalith.Parties.Tests/Domain/GdprActorAttributionTests.cs`, first reproduce failures through processor, SDK replay and detail handler. Adapt `PartyDomainProcessorValidationTests.cs` batch storage and `FakeEventPersister`, forwarding persisted UserId into projection DTOs. Capture logs. Use envelope copies for invalid IDs since construction rejects blanks.
- [x] In `src/Hexalith.Parties/Domain/`, share actor validation across admission and six handlers. Replace role literals and payload normalization.
- [x] In `tests/Hexalith.Parties.Server.Tests/Aggregates/`, supply envelopes to direct and reflection callers, replace obsolete unknown-actor expectations and verify lifecycle guards.
- [x] In `src/Hexalith.Parties.Contracts/`, support missing actors on reads of `ErasePartyRequested`, `PartyErasureCancelled`, `ConsentRecorded`, `ConsentRevoked` and nested `ConsentRecord`. Preserve public constructors and required members.
- [x] In `docs/architecture.md`, record the approved identifier and replay rules.

**Acceptance Criteria:**
- REQ-09, I5 — When payload or extension identity conflicts, events shall retain the trimmed authenticated ID.
- REQ-06 — If both actor and payload are invalid, admission shall deny the command before any validation event.
- REQ-07, I5 — If unrelated required data is absent, deserialization shall still fail.
- I7 — While restricted, consent edits shall remain allowed. While erasure is underway, they shall remain rejected.
- I7 — When deletion has begun, cancellation shall remain rejected.

## Implementation Notes

Approved 2026-12-20. The initial focused Release run failed 9 of 16 cases. After implementation all 17 passed, including a hosted denial check. The SDK returns 403 once it records a denial and 503 if that audit store is unavailable. Neither path emits a domain event.

Private JSON constructors accept omitted historical actors. Explicit JSON requirements preserve all other required data while public construction stays unchanged. The projection fold still reads envelope metadata.

Independent Release verification passed 2,672 tests across domain, gateway, server, projections and Contracts API. The installed SDK exposes StagedOperations, so the existing legacy-only projection test skipped. Pre-change topology startup with matching isolated tools exited 3 (HXR025). The runner confirmed cleanup.

After review, three Unicode formatting inputs reproduced the admission gap before the fix. All seven grouped patches were applied. The final package-reference Release checks passed 2,677 tests with one existing SDK-dependent skip. The counts were 293 domain (including all 22 attribution cases), 1,564 gateway, 341 server, 466 projections and 13 Contracts API tests. All four builds had zero warnings and errors. The Contracts build passed separately after a CLI telemetry thread creation failure. Whitespace checks passed.

The tests use SDK in-memory persistence with two live deliveries and a full rebuild. The pre-change live stack remained unavailable. `dotnet tool run hexalith-module -- debug --manifest module/hexalith.module-manifest.v2.json --output json` exited 3 with HXR025 after EventStore, Memories, Parties, Tenants and Tenants API exited. No platform dependencies changed.

### Live startup follow-up · 2026-12-20

A clean source launch reproduced HXR025 with EventStore in `Finished`. Separate attempts exposed MSBuild workers hitting the shared Linux task limit, a concurrent copy failure on `Hexalith.EventStore.Client.dll` (MSB3883), and a tenant bootstrap failure (HXR021) when Dapr could not locate `AggregateActor` despite eight successful readiness probes.

The optional Linux launcher runs the existing module command in a user scope. [Platform commit 417e5f24](https://github.com/Hexalith/Hexalith.Platform/commit/417e5f24189d476f80213d396e796090f2efbb28) isolates server build outputs and gates Dapr discovery on `/alive` for the actor hosts in Parties source runs. Parties still pins Platform v2.26.0 because the managed build requires a release tag. The launcher alone did not reliably resolve HXR025 on that pin.

The isolated fix passed on run `d92c6038c51297421b4450b893e30d45`. A second run from a clean build directory (`dac01008542af640a37e0ec0b9bd5a0a`, `bash scripts/debug-parties-linux.sh --output json`) reached `ready` in 229 seconds with the original 600-second deadline. All eight server directories were distinct, eight direct `/ready` checks returned HTTP 200, and `tenants/create-synthetic-tenant` passed. Both runs stopped successfully with `down --run-id`. These checks cover startup only. The actor attribution checks above still use SDK in-memory persistence.

## Plan Change Log

## Review Triage Log

### 2026-12-20 · Thorough review

Four reviews produced 21 observations. Verdicts were 0 high, 8 medium, 9 low, 4 false and 0 maybe-false. Repeated observations share fixes.

| Finding | Verdict and route | Evidence |
|---|---|---|
| Blind 1 · Invisible subject | Medium · patch | U+200B passes whitespace and control checks. Test and refuse formatting characters on admission. |
| Blind 2 · Nullable reads | Low · patch | A missing actor reads as null. Document this on the five required properties. ConsentHistory copies or compares values safely. |
| Blind 3 · Processor paths | Low · patch | Both routes converge, but each tested a different payload. Exercise both shapes per route. |
| Blind 4 · Audit outage | Medium · patch | The hosted check returned 503 without the audit store. Keep a deterministic outage case. |
| Blind 5 · Wire binding | Low · patch | CommandEnvelope rejects blanks during construction. Distinguish binding from the processor denial response in the documentation. |
| Blind 6 · Omitted actors | Medium · patch | Removing fields before inspecting replay could hide an inferred actor. Check original state first. |
| Blind 7 · Mixed history | Low · patch | Equal historical values mask copying one actor into the other. Add an asymmetric grant and revocation. |
| Blind 8 · Erasure and restriction | Low · patch | PartyState retains lifecycle flags only. Read the four event actor fields directly. |
| Blind 9 · Required fields | Medium · patch | Only PartyId and Purpose omissions were checked. Test each non-actor requirement separately. |
| Blind 10 · Message IDs | Low · patch | FakeEventPersister assigns event IDs but the commands shared one ID. Generate distinct command IDs. |
| Blind 11 · Incremental delivery | Low · patch | Existing convergence checks compare sequence numbers. Check stored actors across deliveries. |
| Blind 12 · Hidden log state | False · reject | No actor or payload is passed to the processor log calls or scopes. The generated templates render all supplied arguments. |
| Edge 1 · Nullable getters | Low · patch | Document the legacy return value. Changing public nullability would affect callers under I5. |
| Edge 2 · Replay evidence | Medium · patch | Assert the replay output before preparing an actorless snapshot. |
| Edge 3 · Erasure reads | Low · patch | The processing fold uses metadata. Direct payload assertions catch changed erasure defaults. |
| Gap 1 · Consent inference | Medium · patch | A fabricated default could survive the old assertions. Inspect both original consent fields. |
| Gap 2 · Lawful basis | Medium · patch | The API snapshot checks C# required markers only. Test missing JSON fields including LawfulBasis. |
| Alignment 1 · End-to-end scope | False · reject | The story specifies a processor and projection test. Actual gateway issuance, live delivery and UI relay remain outside this evidence. |
| Alignment 2 · Hosted response | Medium · patch | Exercise unavailable and working denial storage. Processor tests independently check denial before any event result. |
| Alignment 3 · Replay scope | False · reject | The SDK and projection readers both need compatible JSON. The approved historical cases require no change to protection or custody. |
| Alignment 4 · Diagnostic scope | False · reject | The reviewed Parties paths add no actor-bearing log fields or scopes. This evidence covers the Parties module. |

## Design Notes

Use the SDK authorization denial path (UnauthorizedAccessException, mapped to 403) before payload validation. DomainResult.Rejection requires a persisted rejection event and an empty result acknowledges a no-op. Reject obvious email, display-name and control-character inputs without disclosing values. The gateway owns opaque subject issuance. Preserve the metadata-based fold because old payloads may contain untrusted actors.

## Verification

- Use `run-with-temp` for isolated package-mode Release builds and run `dotnet test --project <project> --configuration Release --no-build --no-restore` per affected project. Cover Hexalith.Parties.Tests domain and gateway classes, Server.Tests aggregates, Projections.Tests handlers and Contracts.Tests API snapshot.
- Check stored actors and Succeeded outcomes by sequence, raw event and snapshot replay, and absence of synthetic privacy markers in diagnostics. Run `git diff --check` with CRLF handling.
