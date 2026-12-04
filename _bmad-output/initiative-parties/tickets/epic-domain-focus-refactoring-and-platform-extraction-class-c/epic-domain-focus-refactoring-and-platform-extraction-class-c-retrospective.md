---
epic: 8
date: 2026-10-09
verdict: rejected
criteria: declared
headless: false
---

# Epic 8 retrospective

## Epic summary

Epic 8 is post-MVP maintenance with no new PRD functional coverage
([epics.md](../../archive-v6/epics.md), lines 1524-1553). Story 8.10 and
the epic closed `done` on 2026-10-05 at commit `81c00fed`
([test summary](../../tests/test-summary.md), lines 630-651). This retrospective
reviews that closure and evidence through 2026-10-09.

The scoped `detect-epic --epic 8` result found 13 story keys: ten `done` and
8.7, 8.8, and 8.9 `blocked`. The Administrator approved these as deferrals:
8.7 waits on G5; 8.8 waits on 8.7 and G6/G7/G8/G11; 8.9 waits on G4.
The [Story 8.3 matrix](evidence/story-8-3-platform-api-prerequisite-matrix.md),
lines 198-200 and 220-226, and [deferred-work.md](../../deferred-work.md),
DW-97–DW-99, preserve owners, exit proof, and rollback. The frozen story keys
and their `blocked` statuses stay intact.

**Inventory and scope.** The declared criteria are in epics.md, lines
1524-1566 and 1759-1780, and
[spec-8-10](tickets/story-final-readiness-documentation-and-retirement-gate-plan.md),
lines 17-41. The architecture spine, `spec-8-1` through `spec-8-13`,
matrix, deferred-work ledger, [Epic 7 retrospective](../epic-platform-alignment-adopt-commons-eventstore-class-b/epic-platform-alignment-adopt-commons-eventstore-class-b-retrospective.md),
test summary, and commits are available. The inclusive Git range is
`d6d3bbb2^..81c00fed`. The `git_evidence.py` pre-pass counted 227 commits
and three measured merges; the range changes 3,572 paths because unrelated
work is interleaved. Analysis below is narrowed to Epic 8 specs and selected
source and test paths. No story-session logs were available, so session
motives were not assessed.

## Findings

### Aggregate views and spec reconciliation

- Story 8.5 cut the host over to EventStore SDK (`bff30c11`); 8.6 migrated
  projection and query paths with rebuild and rollback proof
  ([spec-8-6](../../archive-v6/build-records/spec-8-6-projection-and-query-sdk-migration.md), lines 53-68;
  [test summary](../../tests/test-summary.md), lines 414-520). Stories 8.11–8.13
  added the validation runner, Parties-only publication, and legacy deploy
  retirement. The 8.10 closure reconciled source/package identities and
  retained local rollback ([matrix](evidence/story-8-3-platform-api-prerequisite-matrix.md),
  lines 169-200). Disposition: accept the evidenced boundary.
- The original epic sequence put 8.7–8.9 before 8.10 (epics.md lines
  1545-1553); the approved 8.10 closure contract explicitly permits owned
  deferrals (spec-8-10 lines 17-41). This is a recorded scope decision, not a
  failed story. G5, G4, G7/G9, G8, and G11 still need additive APIs (matrix
  lines 220-226). Disposition: carry DW-97–DW-99.
- The pre-pass ranked `PartyAggregate.cs` highly, but its current 1,720 lines
  are a relocation from the retired Server path, not 1,720 lines of growth.
  The targeted `PartySdkQueryService.cs` is 695 lines and
  `PartyIndexSdkProjectionHandler.cs` 576 lines. Inspection found no separately
  substantiated duplication or layering violation. The broad, interleaved
  range prevents a repository-wide clean claim.

### Diff review findings

1. **Erasure status precedes committed events — fix now.**
   `PartyDomainProcessor.ProcessAsync` saves side status before returning its
   `DomainResult`, including terminal retry status
   ([PartyDomainProcessor.cs](../../../../src/Hexalith.Parties/Domain/PartyDomainProcessor.cs),
   lines 224-226 and 348-407). EventStore persists those events afterward
   (`references/Hexalith.EventStore/src/Hexalith.EventStore.Server/Actors/AggregateActor.cs`,
   lines 1321-1405). If append fails, the side record can claim `Verified` or
   `Erased` without a committed event; `PartySdkQueryService.cs` lines 169-177
   reads it first. Source-traced risk; no fault test was run. Route to Amelia,
   Winston, and Murat for committed-event reconciliation and a failure test.
2. **Search notifications can race erasure — fix now.** Live projection writes
   the index, then notifies search from a captured fold
   ([PartyIndexSdkProjectionHandler.cs](../../../../src/Hexalith.Parties.Projections/Handlers/PartyIndexSdkProjectionHandler.cs),
   lines 103-169). The eraser can remove that entry and notify search between
   those operations (`PartySdkReadModelEraser.cs`, lines 65-83 and 198-210).
   Rebuild completion also reads the index once before awaited removals and
   later indexed notifications (handler lines 282-324). The search adapter has
   no current erasure/version fence
   (`src/Hexalith.Parties/Search/PartyMemoryIndexEntrySearchIndexer.cs`,
   lines 35-75). This can republish erased data. The rebuild race is already
   D11 ([deferred-work.md](../../deferred-work.md), lines 1306-1308), while DW-80
   at lines 654-661 incorrectly says per-notification rereads resolved it.
   Route live and rebuild paths together to Amelia and Murat.
3. **Marker failure can mask destroyed-key typing — fix now.** The no-key
   branch catches a failed best-effort crypto-pending marker write and throws
   `PartyEncryptionKeyDestroyedException`. The outer catch attempts the same
   marker write again without preserving that exception
   ([PartyPayloadProtectionService.cs](../../../../src/Hexalith.Parties.Security/PartyPayloadProtectionService.cs),
   lines 532-562). Persistent marker failure masks the typed post-erasure
   redaction outcome. No marker-failure test was found. Route to Amelia and
   Murat for a guard and fault test.
4. **Authenticated projected-query proof remains open — defer.** The live
   gateway test stops at event count; routing tests replace the query router
   and handler tests use a substitute store
   (`EventStoreGatewayE2ETests.cs` lines 33-74,
   `EventStoreGatewayRoutingTests.cs` lines 1167-1168,
   `PartySdkQueryHandlerTests.cs` lines 33-51). This is already DW-30
   (deferred-work.md lines 251-257); no duplicate sprint action is added.

The adversarial, edge-case, and verification-gap lenses checked a targeted
eight-file diff plus current caller, store, and test paths. Findings 1–3 are
source-traced failure paths, not runtime reproductions.

## Behavior verification

On 2026-10-09, `npm --prefix tests/e2e run test:a11y` passed 6/6 in Chromium,
including axe, keyboard, forced-colors, and reduced-motion checks. It exercises
the current UI specimen, not full admin, consumer, or picker flows (DW-143,
deferred-work.md line 1218). The stamped 2026-10-05 closure receipts report
a zero-warning Release build; all 15 .NET test projects passing (2,635 passed,
six skipped); nine package validations and package-only consumers; and 6/6
source-mode Playwright accessibility tests (test summary lines 630-651).
I13/DW-111 content-control proof remains an accepted deferral. The
2026-10-09 G5 recheck passed 32 static checks and 33 focused fitness tests,
while dual-provider, GDPR, and post-v2 rollback lanes remain unrun
([spec-8-7](../../archive-v6/build-records/spec-8-7-data-protection-extraction-2.md), lines 77-104).
No live erasure, multi-instance, or storage-failure fault scenario was
exercised in this run.

## Previous-retro follow-through

The two earlier-epic items still unfinished in sprint status were checked.
These are the exact legacy selectors:

- Epic 7 action: "Keep Parties crypto/key-management implementation until an approved shared provider proves payload compatibility, typed unreadable outcomes, no-leak diagnostics, exports, processing records, certificates, and rollback." **Carry open.** The 2026-10-09 matrix receipt keeps G5 `needs-additive-api` with owner 8.4–8.11, parity, and rollback outstanding (matrix lines 259-273).
- Epic 7 action: "Keep Epics 7 and 8 classified as maintenance with no new PRD functional coverage; identify EXT-PARTIES-1 Branch B separately as spec-only external-consumer work outside Parties sprint tracking." **Close done.** The current PRD lines 386-414, epics.md lines 359-361, and 2026-10-09 readiness scope addendum lines 8-20 state the boundary. The PRD and addendum are uncommitted user work and are preserved.

## Action items

All nine previously open or in-progress items were dispositioned. "Carry"
preserves the prior status. Row is the 1-based position in
[sprint-status.yaml](../../archive-v6/sprint-status.yaml) `action_items`.

| Row | Item | Disposition | Evidence |
| --- | --- | --- | --- |
| 10 | Epic 7 crypto retention | Carry `open` | G5 closed; matrix lines 259-273, DW-97. |
| 12 | Epic 7 maintenance/EXT-PARTIES-1 classification | Close `done` | PRD lines 386-414; epics.md lines 359-361; readiness addendum lines 8-20. |
| 14 | Commons 2.29.0/Tenants 5.3.0 package parity | Carry `open` | Historical versions are no longer selected; 8.8 has not consumed target surfaces (matrix lines 173-179, 225-228). Refresh against current identities before deletion. |
| 15 | Baseline commit-message governance | Carry `open` | Item records `ed007f8` failure; closure receipts contain no approved disposition or direct-main protection proof. |
| 16 | EventStore 1.20 identity, 8.6 parity/rollback | Close `done` | Checked 8.6 gates (spec lines 53-68); final parity/regression receipts (test summary lines 414-520). |
| 17 | G8 JWT/client/AppHost/deploy proof | Carry `in-progress` | Client/AppHost slices have proof, but external handoff DW-11 is open; G8 matrix row 223 is not fully available. |
| 19 | G7/G9 owner APIs | Carry `open` | Matrix line 222 still needs additive API and approval. |
| 20 | G4/G11 owner proof | Carry `in-progress` | G4 shell slice landed; A–E and G11 remain (matrix lines 224, 226; DW-99). |
| 21 | Four available-row receipts | Carry `open` | 8.10 reconciled identities (matrix lines 169-189); 8.8 consumption and rollback remain blocked. |

Three new remediation items are proposed for sprint tracking, with no code
change authorized by this review:

1. Amelia, Winston, Murat: derive erasure status from committed events or
   reconcile it after commit, and test failed persistence (finding 1).
2. Amelia, Murat: fence live and rebuild search notifications against
   concurrent erasure, test both interleavings, and reconcile DW-80/D11
   (finding 2).
3. Amelia, Murat: preserve typed destroyed-key outcome when marker storage
   fails, with a focused fault test (finding 3).

## Acceptance verdict

**Rejected as an evidence-based acceptance verdict.** The skill's automatic
completeness check reports `rejected` for the three blocked keys. The
Administrator's explicit approval overrides *that reason*: 8.7–8.9 are
authorized deferrals, not failed delivery, and the 2026-10-05 `epic-8: done`
record remains intact. Independently, findings 1–3 leave unresolved erasure
status, stale-search, and typed-redaction risks against the declared GDPR and
rollback criteria (spec-8-10 lines 17-41; epics.md lines 1759-1780). Their
source paths support plausible failures; runtime fault reproduction remains
to be done. `epic-8-retrospective: done` records completion of the review,
not release readiness or acceptance.

## Open questions

- Which owners will schedule the three proposed remediations, and where will
  event-append failure and projection/erasure interleavings be exercised?
- When 8.8 activates, which current Commons/Tenants identities should replace
  the obsolete 2.29.0/5.3.0 wording in sprint row 14?
