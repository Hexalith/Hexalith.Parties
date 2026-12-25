---
id: 8
type: story
title: "Verify header-only degradation on overlapping admin queries"
okrs: []
invariants: []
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
after: []
refined: true
hitl: false
risk: medium
---

# Verify header-only degradation on overlapping admin queries

## Description

An administrator should see a freshness warning for the page they are viewing, even when another query finishes during that read. Prove this from HTTP response headers through the standalone typed client to the grid for both list and search.

## Requirements

- **REQ-01 — Signal** WHEN a successful list or search response carries `X-Service-Degraded: true`, the portal shall mark that result degraded.
- **REQ-02 — Age** WHEN a degraded response supplies integer seconds in `X-Stale-Data-Age`, the portal shall associate that age with that result.
- **REQ-03 — Unknown age** IF the age is missing or malformed, THEN the portal shall report unknown age for that degraded response.
- **REQ-04 — Healthy control** WHEN a successful response omits the degradation flag or sets it to false, the portal shall report no transport degradation for that result.
- **REQ-05 — Attribution** WHILE admin queries overlap in one circuit, the portal shall derive each result’s transport metadata exclusively from its own response.
- **REQ-06 — Announcement** WHEN the grid admits a header-only degraded page, the grid shall announce the degraded label in its polite status region.
- **REQ-07 — Recovery** WHEN the grid admits a healthy page after a degraded read, the grid shall restore its normal loaded status.
- **REQ-08 — Supersession** IF a cancelled or superseded read completes late, THEN the grid shall ignore that completion.
- **REQ-09 — Empty page** WHEN an admitted degraded page is empty, the grid shall replace the previous view with that page’s empty state.
- **REQ-10 — Denial** IF the current read loses authorization, THEN the portal shall clear previously displayed personal data.
- **REQ-11 — Projection** IF a page reports stale projection data without degradation headers, THEN the grid shall retain its stale warning.
- **REQ-12 — Circuit isolation** WHILE two administrator sessions read concurrently, each circuit shall retain only its own successful read snapshot.
- **REQ-13 — Snapshot continuity** IF a query returns a non-2xx response or a write completes, THEN the host shall preserve the circuit’s last successful read snapshot.

## Invariants & Boundaries

- Preserve query admission (I10), privacy (I14), circuit isolation and server-side authorization. Keep the existing circuit snapshot for its consumers. A shared last-read value cannot identify a request.
- Preserve Bug #4’s confirmed-unchanged rule. Only explicit confirmation of the same authorized representation and validator permits reuse. Neither age nor degradation confirms a page.
- Keep accepted-edit Retry, conditional transport, gateway emission, live relay qualification and Epic 8 consolidation outside this story. Preserve public contracts, dependency pins, audits, release gates and rollback paths.

## Verification

Use synthetic authenticated requests through the standalone gateway registration, typed client and admin adapter. Stub only the HTTP transport for the attribution check. Control HTTP responses to `POST /api/v1/queries`. Exercise `PartyIndex` and `PartySearch` with distinguishable pages. For header-only cases use absent or Current body freshness, an available search capability and no other degradation signal. Assert each adapter result’s `(ServiceDegraded, StaleDataAge)` pair and check the rendered grid in bUnit. Injecting portal metadata or checking only the circuit snapshot cannot prove propagation.

| Cases | Controlled input | Expected observations |
| --- | --- | --- |
| REQ-01–05 | Start A and B in one circuit. Deliver A’s headers, hold its body, complete B, then release A. Repeat with B held. | A degraded at 17 seconds and B healthy yield `(true, "17")` and `(false, null)`. Swap signals and repeat. Two degraded responses retain `"17"` and `"43"` respectively. |
| REQ-01–05 | Repeat for list/list, search/search and list/search using explicit synchronization without sleeps. Try mixed-case true, missing age, malformed age, false and absent flags. | Each page retains its own rows and metadata. True with unusable age yields `(true, null)`. A stray age without a true flag yields `(false, null)`. |
| REQ-05–08 | Hold the degraded grid read after its headers. Finish an independent healthy read in that circuit. Release the grid body. Swap signals. | With default labels the grid shows only its own rows and bounds. Its `role="status" aria-live="polite"` says “Data may be stale or degraded” or “Parties loaded” respectively. No raw headers, reasons or identifiers appear in status. |
| REQ-06–09 | Supersede an older grid load with a degraded empty result, then with a healthy populated result in a separate run. Finish the older read last despite cancellation. | For both operations the winning rows, counts, paging, detail and status remain unchanged after late completion. Zero totals show page 1 of 0, disabled paging, no old rows or selected detail, and the polite warning. A full empty response with a matching ETag still replaces prior rows. |
| REQ-07, REQ-10–11 | Follow a degraded page with a healthy read. Exercise a stale body without headers and a 401 or 403 on the current query. | Healthy reads clear old warnings. Stale data stays marked. Denial clears rows, counts, paging and detail with a bounded outcome. |
| REQ-12–13 | Overlap two circuits with different ages. Follow with a 503 query and a successful command. | Each circuit keeps its own last successful read. Neither the failed query nor the write changes it. |

Run from the root of a disposable working copy under `run-with-temp` on Ubuntu 24.04. Include current edits, direct dependencies and public NuGet access. Keep the copy, feeds and outputs under `$TMPDIR`. Use .NET 11 per `global.json`, Node 26.13.1, npm 11.20.0 and the locked Chromium installation. Leave port 5072 free. The UI test project builds the Release host for Playwright.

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

Record the tested revision, interleavings, actual metadata pairs, rendered outcomes and nonzero pass counts. Run the new regression on the baseline first. If it fails, limit the correction to request attribution in Parties and repeat the checks. If it passes, keep the regression evidence without a product change. Report skipped or blocked checks separately. The browser fixture supplies metadata directly. It protects rendering but cannot prove HTTP attribution.

## References

- source — _bmad-output/initiative-parties/deferred-work.md, Admin grid follow-ups
- review — _bmad-output/backlog/bug-admin-grid-retains-stale-rows-on-degraded-search-plan.md, Review Triage Log, Alignment 2
- continuity — _bmad-output/backlog/story-wire-standalone-ui-gateway-token-relay.md, REQ-06–08
- product — _bmad-output/initiative-parties/parties-ui-prd/parties-ui-prd.md, FR-Admin-1, NFR2, UX-DR5 and UX-DR8
- architecture — _bmad-output/initiative-parties/architecture/architecture.md, D6 and Communication Patterns
- invariants — _bmad-output/initiative-parties/architecture/epic-8-domain-focus-2026-07-06/epic-8-domain-focus-2026-07-06.md, §3 I10 and I14
- design — _bmad-output/initiative-parties/ux-parties-2026-06-09/DESIGN.md, Components, Freshness indicator
- interaction — _bmad-output/initiative-parties/ux-parties-2026-06-09/EXPERIENCE.md#state-patterns, Empty and Degraded read. See also Component Patterns, Parties data grid
- mockup — _bmad-output/initiative-parties/ux-parties-2026-06-09/mockups/admin-parties.html, master-detail view

## Notes

- Decision: 2026-12-25 — Standalone follow-up to accepted Bug #4. Controlled responses allow local verification while Story #3 awaits live evidence and Bug #6 awaits upstream releases.
- Medium risk. A misplaced warning can make stale rows look current or cause an administrator to distrust a healthy result.
- At `ad643f2f` the host records headers per circuit while both typed admin operations return empty transport metadata. This source observation needs the overlapping HTTP test.
