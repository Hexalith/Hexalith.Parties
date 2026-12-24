---
id: 7
type: story
title: "Verify EventStore SDK selection in package mode"
okrs: []
invariants: []
context:
  - "_bmad-output/initiative-parties/initiative-parties.md"
  - "_bmad-output/initiative-parties/deferred-work.md"
  - "_bmad-output/backlog/bug-release-preparation-rejects-the-parties-module-cli-plan.md"
  - "docs/ci.md"
after: []
refined: true
hitl: false
risk: medium
---

# Verify EventStore SDK selection in package mode

## Description

Give Parties maintainers a regression test that distinguishes an SDK selected by the package catalog from the same version supplied by a caller. The test must catch accidental changes to which features require exact SDK qualification before the next catalog delivery.

## Requirements

- **REQ-01 — Catalog selection** WHEN the package catalog selects an unqualified SDK, the build shall expose the selected version as its catalog identity.
- **REQ-02 — Caller selection** WHEN a caller overrides the catalog, the build shall retain the caller's version without assigning it catalog authority.
- **REQ-03 — Catalog capabilities** WHEN an unqualified SDK matches its catalog identity, the build shall enable all four capabilities listed under Verification.
- **REQ-04 — Override isolation** IF an unqualified override lacks a matching catalog identity, THEN the build shall leave all four capabilities disabled.
- **REQ-05 — Projection callback** IF either path selects an unqualified SDK, THEN the build shall leave the projection callback retirement flag off.
- **REQ-06 — Native UI** IF either path selects an unqualified SDK, THEN native Admin UI preparation shall reject it before compilation.
- **REQ-07 — Stale output** IF preparation rejects the SDK, THEN the preparer shall remove both previous output markers.
- **REQ-08 — Qualified controls** WHEN either path selects 7.5.1 or 7.6.0, the build shall enable all four capabilities plus callback retirement.
- **REQ-09 — Qualified artifact** WHEN the private Admin UI builds with either qualified control, its receipt shall identify the exact SDK used.

## Invariants & Boundaries

- Tests only in Parties. Exercise the real package selection, build targets and native preparation checks. Keep source selection off for the paired cases.
- Preserve the existing source and older SDK tests, package provenance checks, deadlines and audits. Leave dependency pins, allowlists, production behavior, CiCd files and gitlinks unchanged.
- This covers the local part of the [SDK follow-up](../initiative-parties/deferred-work.md#eventstore-sdk-selection). Actual catalog adoption, hosted Stage 4, deployment and all Epic 8 approvals remain separate.

## Verification

The unqualified test inputs are 7.5.2, 7.6.0-preview.1 and 7.6.0+foreign. The four capabilities are the catalog API, catalog hosts, query selector bindings and cancellable projections. Check the evaluated API and host properties and the compiler symbols after `ConfigureFrontComposerFeedbackCandidate` runs.

| Cases | Package input with source disabled | Expected result |
| --- | --- | --- |
| REQ-01, REQ-03, REQ-05 | Temporary catalog selects 7.5.2 without an override | Selected and catalog versions both 7.5.2. Four capabilities on, callback retirement off. |
| REQ-02, REQ-04, REQ-05 | Caller selects 7.5.2 over a 7.5.1 catalog | Selected version 7.5.2, no matching catalog identity. All five flags off. Repeat with an absent and a mismatched identity. |
| REQ-01–07 | Repeat both paths for 7.6.0-preview.1 and 7.6.0+foreign | Same selection rules as 7.5.2. No normalization to 7.6.0. |
| REQ-06, REQ-07 | Pass each unqualified result to native preparation with stale `prepared.json` and `target.txt` | Exit 1 with `requires an exact SDK version` and the original value. Zero native compiler invocations. Neither marker survives. |
| REQ-08, REQ-09 | Use 7.5.1 and 7.6.0 through both paths | All five flags on. Existing native builds verify the exact SDK and published archives for each version. |

1. Use `run-with-temp` on Linux with Bash, Python 3, the repository’s .NET 11 SDK and its direct Builds, EventStore and Tenants checkouts. Keep the disposable copy, fixtures and outputs under `$TMPDIR`. The real native builds require public NuGet archives.
2. Evaluate the Parties package imports with a temporary catalog. Capture the selected version, catalog identity and flags from each evaluation. The unqualified test versions need no download. For negative cases, observe compiler invocations during native preparation.
3. Build `Hexalith.Parties.Ci.Tests` once in Release. Stop on failure. Use project-level `dotnet test` with `-c Release --no-build --no-restore --filter-class` separately for `Hexalith.Parties.Ci.Tests.AspireRuntimePreparationTests` and `Hexalith.Parties.Ci.Tests.NativeAdminUiBuildProfileTests`.
4. Record the revision, matrix results, native outcomes and nonzero test counts for both classes. Require all matrix cases to execute and pass. Report unavailable archives or failing checks separately.

## References

- priority — _bmad-output/initiative-parties/initiative-parties.md, Next Parties task
- follow-up — _bmad-output/initiative-parties/deferred-work.md, EventStore SDK selection
- regression — _bmad-output/backlog/bug-release-preparation-rejects-the-parties-module-cli-plan.md, Plan Change Log and Review Triage Log
- build contract — docs/ci.md, Product boundary and Local verification

## Notes

- Decision: 2026-12-25 — The owner approved the tests-only scope, acceptance criteria and verification steps for build handoff only. Implementation and acceptance remain separate.
- Medium risk. A false pass can hide an incompatible SDK until release preparation. Earlier deliveries failed there on 7.5.0 and 7.5.1.
- The disposable evaluation of `41f0e9cc` confirmed the selection differences. The missing deliverable is repeatable regression coverage. No new SDK admission is proposed.
