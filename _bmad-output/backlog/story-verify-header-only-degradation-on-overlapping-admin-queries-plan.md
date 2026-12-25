---
title: 'Verify header-only degradation on overlapping admin queries'
type: bugfix
ticket: 8
created: '2026-12-25'
status: built
baseline_revision: 'ad643f2fc5cba8a2d2f2ac075cbed8854f0c24fa'
route: full
route_source: auto
risk: medium
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context:
  - "_bmad-output/initiative-parties/deferred-work.md"
  - "_bmad-output/backlog/bug-admin-grid-retains-stale-rows-on-degraded-search-plan.md"
  - "_bmad-output/backlog/story-wire-standalone-ui-gateway-token-relay.md"
  - "_bmad-output/initiative-parties/parties-ui-prd/parties-ui-prd.md"
  - "_bmad-output/initiative-parties/architecture/architecture.md"
  - "_bmad-output/initiative-parties/architecture/epic-8-domain-focus-2026-07-06/epic-8-domain-focus-2026-07-06.md"
  - "_bmad-output/initiative-parties/ux-parties-2026-06-09/DESIGN.md"
  - "_bmad-output/initiative-parties/ux-parties-2026-06-09/EXPERIENCE.md"
  - "_bmad-output/initiative-parties/ux-parties-2026-06-09/mockups/admin-parties.html"
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Traces:** REQ-01, REQ-02, REQ-03, REQ-04, REQ-05, REQ-06, REQ-07, REQ-08, REQ-09, REQ-10, REQ-11, REQ-12, REQ-13.

An administrator needs the warning for the page on screen. Prove that standalone list and search results carry their own HTTP freshness through the typed client to the grid. Run the new regression first and change production attribution only if it fails.

## Boundaries & Constraints

**Always:** Preserve I10 admission, I14 privacy, circuit isolation, server authorization, existing snapshot consumers and Bug #4. Only explicit confirmation of the same authorized representation and validator permits reuse.

**Never:** Infer attribution from shared last-read state. Leave public contracts, dependency pins, audits, release gates, rollback paths, accepted-edit Retry, conditional transport, gateway emission, live relay qualification (Story #3) and Epic 8 consolidation unchanged.

## I/O & Edge-Case Matrix

| ID | Scenario | Input / State | Expected Output / Behavior | Error Handling |
|---|---|---|---|---|
| REQ-01 | List or search | When the flag is true, including mixed case | The result shall report degradation | Independent of body freshness |
| REQ-02 | Age | When degraded with integer seconds | The result shall carry those seconds as text | Invariant format |
| REQ-03 | Unknown age | If missing or malformed | The degraded result shall carry null age | No raw text |
| REQ-04 | Healthy | If flag absent or false | The pair shall be (false, null) | Ignore stray age |
| REQ-05 | Overlap | While either body waits after headers | Each page shall retain its rows and pair | No cross-talk |
| REQ-06 | Admitted degraded page | When only headers signal degradation | Polite status shall say “Data may be stale or degraded” | No identifiers or reasons |
| REQ-07 | Recovery | When healthy data follows | Polite status shall say “Parties loaded” | Clear warning |
| REQ-08 | Supersession | If an older read finishes after cancellation | Winning rows, counts, bounds, detail and status shall persist | Ignore late completion |
| REQ-09 | Degraded empty | When a full zero-total page arrives even with matching ETag | Grid shall clear rows and detail and show page 1 of 0 with warning | Disable paging |
| REQ-10 | Denial | If current read returns 401 or 403 | Grid shall clear rows, counts, paging and detail | Bounded outcome |
| REQ-11 | Projection | When only the body is stale | Grid shall retain its warning | No transport signal required |
| REQ-12 | Two circuits | While successful reads overlap | Each circuit shall keep its own snapshot | Distinct ages |
| REQ-13 | Continuity | If query fails or command succeeds | Prior read snapshot shall persist | Exercise 503 and write |

</frozen-after-approval>

## Code Map

- `src/Hexalith.Parties.UI/Extensions/PartiesUiServiceCollectionExtensions.cs` wires named clients. `Services/DegradedResponseHeaderHandler.cs` captures successful read headers before buffering.
- `src/Hexalith.Parties.Client/HttpPartiesQueryClient.cs` discards headers in PostQueryAsync. PostPagedQueryAsync normalizes the sealed page.
- `src/Hexalith.Parties.AdminPortal/Services/PartiesAdminPortalApiClient.cs` returns Empty in both typed branches. Preserve exception mapping, custom clients and FrontComposer fallback.
- `src/Hexalith.Parties.AdminPortal/Components/PartiesAdminPortal.razor` already guards load versions and computes PageStatus.

## Tasks & Acceptance

**Execution:**
- [x] `tests/Hexalith.Parties.UI.Tests/StandaloneGatewayRelayTests.cs` and `RelayGateway.cs` — reuse Host, synthetic sign-in and circuit scopes. Stub only HTTP, gate body serialization explicitly, cover the matrix through the adapter and bUnit with available search.
- [x] `tests/Hexalith.Parties.AdminPortal.Tests/Components/PartiesAdminPortalComponentTests.cs` — reuse RenderPageWithSelection for cancellation-ignoring list/search completions and both winner shapes. Check existing validator and denial cases. Run regressions on baseline.
- [x] If red, carry parsed response metadata through the typed paged path and adapter above. Preserve the handler snapshot. Repeat verification.

**Acceptance Criteria:**
- REQ-05 — When either response waits in list/list, search/search and list/search, tests shall prove degraded 17 versus healthy, the reverse, and degraded 17 versus degraded 43 without sleeps.
- REQ-06 — When an independent opposite result finishes mid-read, the rendered grid shall announce only its admitted page in `role="status" aria-live="polite"` with correct rows and bounds.

## Implementation Notes

- At the baseline revision, the four cancellation tests passed. Of 39 standalone regressions, 11 passed and 28 failed. The typed adapter returned `(false, null)` for degraded pages and the grid announced “Parties loaded”. No tests were skipped.
- The typed HTTP path now returns the normalized page and its own parsed headers together. The circuit handler uses the same parser and still records successful read headers before buffering. Public APIs, projection freshness, validators and custom clients are unchanged.
- All 43 focused checks passed after the fix. For list/list, search/search and list/search, either body waited during serialization while the other completed. Each page retained its rows and `(true, "17")` versus `(false, null)`, the reverse, or `(true, "17")` versus `(true, "43")`. Missing or malformed ages gave `(true, null)`. Absent or false flags ignored stray ages. Two circuits retained ages 17 and 43 through a 503 and an accepted command.
- With rich search available, bUnit showed only the admitted rows and bounds. The polite status announced “Data may be stale or degraded” for header-only and projection-only degradation and “Parties loaded” after recovery. A full degraded empty page with the same ETag cleared selection and disabled paging at page 1 of 0. Both 401 and 403 cleared personal data. Late cancelled list and search completions preserved the empty or populated winner, including its detail.
- Verified the working tree over `ad643f2fc5cba8a2d2f2ac075cbed8854f0c24fa` in disposable Ubuntu 24.04.4 Release builds with .NET 11.0.101, Node 26.13.1 and npm 11.20.0. Client 347/347, AdminPortal 423/423, UI 547/547, browser configuration 33/33 and Chromium 86/86 passed with no skips or browser retries. TypeScript passed. Browser fixtures verify rendering only.
- After review, the same 43 standalone cases failed 32 times on the original product and passed 43/43 with the fix. The grid moved from 27 results to 41 (page 1 of 3) while an independent read returned 61. Recovery showed one result on a single page. A negative age kept the warning with unknown age. Zero remained `"0"`. The focused checks also passed 10 header handler, 13 Contracts public API, 17 middleware and 6 projection cases.
- Separate source topology check on the baseline ran `dotnet tool run hexalith-module -- debug --manifest module/hexalith.module-manifest.v2.json --output json` using Aspire 17.0.1 and isolated Dapr CLI 1.19.1 with runtime 1.19.3. It exited 3 with HXR021 after 600 seconds. Ten resources missed readiness, including EventStore, Parties and Tenants. The runner confirmed complete cleanup. This check provides no live relay evidence.
- Final post-review Release run passed Client 347/347, AdminPortal 423/423 and UI 551/551 with no warnings, errors or skips. All 18 synchronized overlaps and four late completions passed. Browser configuration passed 33/33, TypeScript passed and locked Chromium 1255 passed 86/86 with retries disabled. The test copy matched all 12 changed code, test and configuration files byte for byte.

## Plan Change Log

## Review Triage Log

Quick review found one medium and three low issues. No high, false or uncertain findings.

| Finding | Verdict | Route | Evidence and response |
| --- | --- | --- | --- |
| Negative age | Low | Patch | The parser accepts signed integers. The middleware contract requires a nonnegative age. Preserve the flag and discard a negative age. |
| Grid bounds | Medium | Patch | Equal totals could mask reuse of the initial or independent count. Vary totals and pages and verify the admitted and recovered paging controls. |
| Header names | Low | Patch | The server and client spell the same two strings separately. Share internal Contracts constants so a rename cannot silently break attribution. |
| Earlier handoff | Low | Leave unchanged | The initiative and deferred-work notes describe the pre-build state. The user expressly reserved both files. This plan records the subsequent local verification and leaves live relay qualification separate. |

## Design Notes

Share parsing for both operations and the existing handler. Prefer internal per-response data over new public API. Keep projection freshness and unchanged confirmation separate.

## Verification

Run the focused regressions on the baseline first. For the full checks, use a disposable working copy under `run-with-temp` on Ubuntu 24.04 with current edits, direct dependencies and public NuGet access. Keep the copy, feeds and outputs under `$TMPDIR`. Use .NET 11, Node 26.13.1, npm 11.20.0 and locked Chromium. Leave port 5072 free. The browser fixtures verify rendering only.

```bash
set -euo pipefail
for area in Client AdminPortal UI; do
  name="Hexalith.Parties.$area.Tests"
  project="tests/$name/$name.csproj"
  dotnet build "$project" -c Release -p:UseHexalithProjectReferences=false -p:UseNuGetDeps=true
  dotnet test --project "$project" -c Release --no-build --no-restore --output Detailed
done
cd tests/e2e
unset PLAYWRIGHT_SKIP_WEBSERVER BASE_URL
npm ci
npm run test:config
npm run typecheck
CI=true npm run test:ui -- --retries=0
```
