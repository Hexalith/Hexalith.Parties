---
id: 4
type: bug
title: "Admin parties grid retains prior rows on a changed degraded search"
covers: []
invariants: []
context:
  - "_bmad-output/initiative-parties/tickets/epic-domain-focus-refactoring-and-platform-extraction-class-c/epic-domain-focus-refactoring-and-platform-extraction-class-c.md"
  - "_bmad-output/initiative-parties/architecture/epic-8-domain-focus-2026-07-06/epic-8-domain-focus-2026-07-06.md"
  - "_bmad-output/initiative-parties/parties-ui-prd/parties-ui-prd.md"
  - "_bmad-output/initiative-parties/ux-parties-2026-06-09/DESIGN.md"
  - "_bmad-output/initiative-parties/ux-parties-2026-06-09/EXPERIENCE.md"
  - "_bmad-output/initiative-parties/ux-parties-2026-06-09/mockups/admin-parties.html"
after: []
refined: true
hitl: false
risk: medium
severity: P2
---

# Admin parties grid retains prior rows on a changed degraded search

## Description

When an administrator loads parties in the Admin portal and then runs a different search that returns an admitted empty page carrying degraded or stale metadata, the grid keeps displaying the previous query's rows and counts instead of clearing them. Per Epic 8 requirements and invariants, an admitted empty page must replace prior rows, counts, paging, and superseded detail, and a denied read must clear prior personal data; prior rows may remain only when the server confirms the same authorized representation is unchanged.

## Reproduction

- **Environment:** `Hexalith.Parties.AdminPortal` `/admin/parties` surface (or the AdminPortal bUnit test harness).
1. Render the Admin parties list in an authorized tenant scope where the initial list returns one party row (for example, `"Last Known Row"`).
2. Enter a new search term (for example, `"needle"`) and trigger Search.
3. Have the search query return an admitted empty page (`Items = []`, `TotalCount = 0`, `TotalPages = 0`) with degraded metadata (for example, `SearchDegradedReason`, `ServiceDegraded = true`, or `StaleDataAge`).
4. **Actual output:** The table continues rendering `"Last Known Row"` and prior totals, and the empty-state placeholder does not render (matching the existing `PartiesAdminPortal_ReasonOnlyDegradedEmptySearch_PreservesLastKnownRows` test expectation).
5. **Expected output:** The grid clears `"Last Known Row"`, displays the admitted empty page counts, paging, and empty-state placeholder, clears any detail pane opened from the superseded result, and announces the degraded status politely without leaking raw backend reasons.

## Cause Hypothesis

The admin portal's row-application logic preserves existing rows and totals whenever an incoming page is empty and any degraded or stale metadata flag is set, without checking whether the server explicitly confirmed that the exact same authorized query representation (caller, tenant, operation, filters, search, sort, page, and validator) is unchanged.

## Acceptance Criteria

- **BUG-01 — Empty degraded read clears rows:** WHEN an admin list or search returns an admitted empty page with degraded metadata, the admin parties grid shall clear previously displayed rows.
- **BUG-02 — Empty degraded read updates counts:** WHEN an admin list or search returns an admitted empty page with degraded metadata, the admin parties grid shall render the admitted empty counts.
- **BUG-03 — Empty degraded read updates paging:** WHEN an admin list or search returns an admitted empty page with degraded metadata, the admin parties grid shall render the admitted empty paging.
- **BUG-04 — Superseded detail cleared:** WHEN an admitted empty list or search replaces prior rows, the admin portal shall clear any detail opened from the superseded result.
- **BUG-05 — Denied read clears rows:** IF an admin list or search read is denied, THEN the admin parties grid shall clear previously displayed rows, counts, and paging.
- **BUG-06 — Denied read clears detail:** IF an admin list or search read is denied, THEN the admin portal shall clear previously displayed detail from the detail pane.
- **BUG-07 — Denied read surfaces outcome:** IF an admin list or search read is denied, THEN the admin portal shall display the query's unavailable or absent outcome.
- **BUG-08 — Unchanged representation preserved:** WHEN the server explicitly confirms an unchanged authorized representation for the same query, the admin parties grid shall preserve the verified rows.
- **BUG-09 — Polite status without leakage:** WHEN degraded metadata accompanies an admitted empty read, the admin portal shall announce bounded degraded status politely without exposing raw backend reasons.
- **BUG-10 — Regression tests:** WHEN the test suite runs, updated regression tests shall fail without the fix and pass across denial, empty-degraded, and unchanged cases.
- **BUG-11 — No-change proof:** IF the reproduction already clears stale rows on current code, THEN the implementer shall record proof in Notes superseding BUG-01 through BUG-10.

## References

- epic — _bmad-output/initiative-parties/tickets/epic-domain-focus-refactoring-and-platform-extraction-class-c/epic-domain-focus-refactoring-and-platform-extraction-class-c.md, section Requirements (`R18`)
- architecture — _bmad-output/initiative-parties/architecture/epic-8-domain-focus-2026-07-06/epic-8-domain-focus-2026-07-06.md, section 3. Invariants (`I10`, `I14`)
- prd — _bmad-output/initiative-parties/parties-ui-prd/parties-ui-prd.md, section Functional Requirements (`FR-Admin-1`) and Non-Functional Requirements (`NFR2`)
- design — _bmad-output/initiative-parties/ux-parties-2026-06-09/DESIGN.md, section Components (`Freshness indicator`)
- ux — _bmad-output/initiative-parties/ux-parties-2026-06-09/EXPERIENCE.md, section Component Patterns (`Parties data grid`) and State Patterns (`Empty`, `Degraded read`)
- mockup — _bmad-output/initiative-parties/ux-parties-2026-06-09/mockups/admin-parties.html, Admin Parties master-detail view

## Notes

- Risk rationale (medium): Showing unrelated party names under a changed search query misleads administrators and violates GDPR/projection-honesty invariants, though no write-side data corruption occurs.
- Decision: 2026-12-19 — `risk: medium` and `severity: P2` confirmed.
- Note on existing test expectation: `PartiesAdminPortal_ReasonOnlyDegradedEmptySearch_PreservesLastKnownRows` currently encodes the buggy row-preservation behavior; Epic 8 `I14` requires updating the component and tests together. `PartiesAdminPortalComponentTests` is outside Epic 8 §7's frozen `I18` baseline (which lists only `MyConsentPageTests` and `MyPrivacyPageTests` under `I14`), so updating that test does not require an `I18`/`I20` approval row.
