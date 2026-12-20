---
title: 'Clear superseded admin parties results'
type: bugfix
ticket: 4
created: '2026-12-20'
status: built
baseline_revision: '714105299059b96d3ee35ac000c20a9b363147f6'
route: full
route_source: pinned
risk: medium
review: thorough
review_source: pinned
lenses_ran: [blind-hunter, edge-case-hunter, verification-gap, intent-alignment]
review_loop_iteration: 0
context:
  - "_bmad-output/initiative-parties/tickets/epic-domain-focus-refactoring-and-platform-extraction-class-c/epic-domain-focus-refactoring-and-platform-extraction-class-c.md"
  - "_bmad-output/initiative-parties/architecture/epic-8-domain-focus-2026-07-06/epic-8-domain-focus-2026-07-06.md"
  - "_bmad-output/initiative-parties/parties-ui-prd/parties-ui-prd.md"
  - "_bmad-output/initiative-parties/ux-parties-2026-06-09/DESIGN.md"
  - "_bmad-output/initiative-parties/ux-parties-2026-06-09/EXPERIENCE.md"
  - "_bmad-output/initiative-parties/ux-parties-2026-06-09/mockups/admin-parties.html"
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Traces** — Backlog bug 4, Epic 8 R18, FR-Admin-1 and NFR2.

Admins see names from a previous query after a degraded empty search. Apply the authorized result as delivered and separate validator confirmation from freshness.

## Boundaries & Constraints

**Always** — I10 and I14 require exact authorization and representation matching, honest freshness and removal of denied personal data.

**Never** — Change Story 3 token relay, session isolation, gateway contracts, dependencies or broader 8.9 UI consolidation. Never infer confirmation from stale age or a backend reason.

## I/O & Edge-Case Matrix

| ID | Scenario | Input / State | Expected behavior | Error handling |
|---|---|---|---|---|
| BUG-01 | List or search | When an admitted degraded page is empty | The grid shall remove prior rows | Show empty state |
| BUG-02 | Counts | When that page replaces results | The grid shall show the returned count | No fallback |
| BUG-03 | Paging | When that page replaces results | Paging shall reflect the returned page and bounds | Normalize page zero |
| BUG-04 | Selection | When any empty page supersedes a result | Its detail shall disappear | Ignore late completions |
| BUG-05 | Denial | If list or search fails authorization | Grid shall clear rows, counts and paging | Disable paging |
| BUG-06 | Privacy | If a read is denied | Portal shall clear prior personal data including detail | Prevent stale repaint |
| BUG-07 | Outcome | If list or search is denied or absent | Portal shall show the bounded query outcome | No exception text |
| BUG-08 | Revalidation | When server confirms the same authorized request and validator | Grid shall retain verified results | Reject unmatched confirmations |
| BUG-09 | Announcement | When degraded metadata accompanies an empty result | Status shall announce bounded copy politely | No raw reason |

</frozen-after-approval>

## Code Map

- `src/Hexalith.Parties.AdminPortal/Components/PartiesAdminPortal.razor` — LoadPageAsync dispatches immutable requests. ApplyRowsAsync guesses reuse from metadata. ApplyFailure leaves the page index. Reuse version checks, route guards, coordinator and live region.
- `src/Hexalith.Parties.AdminPortal/Services/PartiesAdminPortalApiClient.cs` — MetadataFrom loses FrontComposer IsNotModified and ETag. Typed client supplies full pages.
- `tests/Hexalith.Parties.UI.Tests/StandaloneGatewayRelayTests.cs` — Story 3 regression guard.

## Tasks & Acceptance

**Execution**

- [x] `tests/Hexalith.Parties.AdminPortal.Tests/Components/PartiesAdminPortalComponentTests.cs` — reproduce first, correct both stale expectations and test matrix for list and search including races and mismatches. Extend `tests/Hexalith.Parties.AdminPortal.Tests/Services/RecordingAdminPortalApiClient.cs` as needed.
- [x] `src/Hexalith.Parties.AdminPortal/Services/AdminPortalQueryMetadata.cs` and sibling `PartiesAdminPortalApiClient.cs` — carry explicit signal and validator. Verify mapping in `tests/Hexalith.Parties.AdminPortal.Tests/Services/PartiesAdminPortalApiClientTests.cs`.
- [x] `src/Hexalith.Parties.AdminPortal/Components/PartiesAdminPortal.razor` — apply matrix, invalidate superseded detail and reset paging on denial. Preserve direct authorized routes.
- [x] `tests/e2e/specs/admin-parties-list.spec.ts` — replace stale preservation assertion with visible empty, paging, detail and polite announcement checks. Run full gate and thorough review.

**Acceptance criteria**

- BUG-10 — When regression checks run, they shall expose the original defect before the fix and pass for denial, empty and verified unchanged cases afterward.
- BUG-11 — If the baseline already clears stale rows, record proof superseding BUG-01 through BUG-10 in Notes.

## Implementation Notes

- Before edits both old bUnit preservation tests passed (2/2), reproducing stale display. BUG-11 condition is false. Use run-with-temp for disposable jobs, place repository copies and build outputs under $TMPDIR, keep useful logs outside and wait for children. The module debug prerequisite check found Aspire CLI 17.0.0 vs 17.0.1. Use the independent managed Test fixture for Playwright.
- The baseline component suite passed 141 tests. Correcting the two stale expectations and adding denial and absence cases produced 10 failures in 149 before production edits. The previous row remained and failed page navigation kept its requested index.
- The grid now binds its validator to the authorized request and drops it on invalidation. The API adapter keeps ETag and IsNotModified separate from stale age. A superseded detail cannot reopen through late completion or repeated route parameters. An independent direct link still performs its own authorized read, including after an accepted edit.
- The Playwright regression opens detail first and verifies the empty page, disabled paging, cleared detail and exact polite status. Initial overlapping checks exhausted host threads. Final verification uses a disposable Release copy with two processors and sequential builds.
- Detailed test output confirmed BUG-01–04 and BUG-09 in stale list, reason-only search, projection-only stale, returned bounds and late detail cases. BUG-05–07 passed eight list/search denial and absence cases plus four detail denial checks. BUG-08 passed two matching confirmations, fourteen mismatches and two same-validator full responses. BUG-10 passed after the red run. Release results were 404 admin tests and 18 relay tests, zero skips. Chromium passed 86/86 with retries disabled.
- After review, the same Release commands passed 419/419 AdminPortal tests (195 component cases), 18/18 standalone relay tests and 86/86 Chromium cases including accessibility and the visual baseline. Test source matched the working tree byte for byte. The SDK selected 11.0.101 via latestPatch. Node 26.4.0 and npm 11.18.0 were installed instead of the declared 26.13.1 and 11.20.0. Detailed logs are under ~/.local/state/parties-grid/verified-*.log.

## Plan Change Log

## Review Triage Log
Pass 1. 3 high, 21 medium, 2 low, 0 false and 0 uncertain. Repeated findings share the same correction.

| Finding | Verdict | Route | Evidence and action |
|---|---|---|---|
| Blind 1 | medium | patch | A bare confirmation had no freshness. Carry prior degradation with the validator. |
| Blind 2 | medium | patch | ClearPage reset the field used by Retry. Keep the requested index for retries. |
| Blind 3 | medium | patch | Old rows remain clickable during paging. Drop row detail missing from the new page. |
| Blind 4 | high | patch | An older outstanding page could reintroduce erased data and bind a validator. Invalidate the load on erasure. |
| Blind 5 | medium | patch | Enter indexes the shortened collection after removal. Clamp the focus index. |
| Blind 6 | medium | patch | The capability branch took priority over a stale payload. Prioritize stale empty status. |
| Blind 7 | medium | patch | Dismissal by ID alone included a separate GDPR route. Match the route too. |
| Blind 8 | medium | patch | Auth failure could reset a newer view. Check the generation before resetting. |
| Blind 9 | medium | patch | The capability assignment preceded the context check. Guard the assignment. |
| Blind 10 | low | defer | Pre-existing accepted-edit Retry needs a selected ID after an intervening search. Receipt lifetime is separate from row reuse. |
| Blind 11 | medium | patch | An invalid confirmation used the no-matches placeholder. Show bounded failure instead. |
| Blind 12 | low | patch | The positive confirmation tests used normal page one. Add conflicting payload and canonical page coverage. |
| Edge 1 | high | patch | An older load could overwrite RemovePartyRow. Invalidate it on erasure. |
| Edge 2 | medium | patch | Removing the focused final row left a stale Enter index. Clamp it. |
| Edge 3 | medium | patch | LocalOnly or probe copy masked stale freshness. Prioritize actual stale empty results. |
| Edge 4 | high | patch | The cancellation catch treated active authorization loss as disposal. Fail closed while mounted. |
| Edge 5 | medium | patch | A stale auth exception reset a newer tenant. Apply the same claim guard as success. |
| Edge 6 | medium | patch | Completion only cleared selections on empty pages. Check row membership for replacements. |
| Edge 7 | medium | patch | A dismissed party ID matched a different route. Include the route in the comparison. |
| Edge 8 | medium | patch | Confirmation without metadata lost earlier freshness. Preserve degraded status. |
| Gap 1 | medium | patch | Existing races selected before loading or denied detail. Select during loading and finish detail late. |
| Gap 2 | medium | patch | Gone tests stopped at removal. Follow removal with the original validator. |
| Gap 3 | medium | patch | Ordinary role changes did not exercise a throwing authorization provider. Add a failed refresh check. |
| Alignment 1 | medium | defer | The typed client delivers full pages. FrontComposer excludes filtered queries from automatic caching. Conditional transport is independent of receiving a confirmation. |
| Alignment 2 | medium | defer | The existing header handler writes circuit state separately from per-request grid metadata. The tests cover delivered page freshness and admin metadata. |
| Alignment 3 | medium | patch | Confirmation is separate from recovery. Carry degradation forward. |

## Design Notes

Keep one component-local association between displayed results, authorized caller and tenant, immutable operation-specific request (search, filters, fixed sort, page and size) and nonblank validator. Discard it on invalidation. Share reset logic to prevent list and search from diverging. Keep independent detail deep links working.

## Verification

Run in disposable workspaces via `run-with-temp` with Release package builds.

- `dotnet test --project tests/Hexalith.Parties.AdminPortal.Tests/Hexalith.Parties.AdminPortal.Tests.csproj -c Release` — all admin tests pass after red reproduction.
- `dotnet test --project tests/Hexalith.Parties.UI.Tests/Hexalith.Parties.UI.Tests.csproj -c Release --filter-class Hexalith.Parties.UI.Tests.StandaloneGatewayRelayTests` — session tests pass.
- `CI=true npm --prefix tests/e2e run test:ui -- --retries=0` — all five Chromium suites pass with the Release UI.
