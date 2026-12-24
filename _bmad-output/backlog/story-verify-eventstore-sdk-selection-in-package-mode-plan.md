---
title: "Verify EventStore SDK selection in package mode"
type: feature
ticket: 7
created: '2026-12-25'
status: built
baseline_revision: '17241c35c4579b2b5d9688e118178cdaaa181497'
route: oneshot
route_source: auto
risk: medium
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context:
  - "_bmad-output/initiative-parties/initiative-parties.md"
  - "_bmad-output/initiative-parties/deferred-work.md"
  - "_bmad-output/backlog/bug-release-preparation-rejects-the-parties-module-cli-plan.md"
  - "docs/ci.md"
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Traces:** REQ-01, REQ-02, REQ-03, REQ-04, REQ-05, REQ-06, REQ-07, REQ-08, REQ-09

Separate version and capability checks can miss a regression when a new catalog selects an unqualified SDK. Exercise real package imports and targets with source disabled, then pass the selected version to native Admin UI preparation.

For 7.5.2, 7.6.0-preview.1 and 7.6.0+foreign, only catalog selection should grant catalog identity and enable the catalog API, hosts, query selectors and cancellable projections. Test overrides with absent and mismatched identities. Callback retirement must stay off. Every unqualified result must fail before compilation and remove both stale markers. Both selection paths for 7.5.1 and 7.6.0 must enable all five flags. Verify exact SDK receipts and published archives with the existing native builds.

Keep changes in Parties tests. Preserve older and source cases, provenance, deadlines, audits, pins, allowlists, production behavior, CiCd files and gitlinks. Catalog adoption, Stage 4, deployment and Epic 8 approvals remain separate.

</frozen-after-approval>

## Implementation Notes

The two existing test classes already provide bounded MSBuild evaluation and native preparation. One theory and a shared rejection assertion fit the oneshot route.

- `tests/Hexalith.Parties.Ci.Tests/AspireRuntimePreparationTests.cs` uses a copy of the real Builds catalog. Changing its default in the fixture preserves the conditions that assign identity. For the 7.5.1 override the catalog defaults to 7.6.0 so an ignored override cannot pass.
- `tests/Hexalith.Parties.Ci.Tests/NativeAdminUiBuildProfileTests.cs` shares the rejection check across both classes. A Python audit hook records and stops a `dotnet` launch in the rejection process. A separate observer control caught the first restore for 7.5.1. The positive builds run uninstrumented and now check the SDK in the owner receipt as well as the manifest.

- After review, both classes passed again on one fresh Release build of the revised tests. The temporary probe now uses the repository SDK settings. Only the native setup and observations remain shared.

## Plan Change Log

## Review Triage Log

Quick review identified one medium and two low findings. All three were patched. No high, false, uncertain or deferred findings.

- Medium. A probe outside the checkout could select a different .NET SDK on a machine with multiple feature bands. Copy the repository's `global.json` into the temporary project directory.
- Low. The shared helper obscured rejection assertions, contrary to the [fixture guidance](../../tests/README.md#fixture-and-data-rules). It now returns observations. Both test bodies assert the diagnostic, exit code, compiler activity and marker cleanup.
- Low. The new asynchronous test lacked the configured `Async` suffix. Renamed it to match `.editorconfig`.

## Verification

Run in a disposable Linux copy under `run-with-temp` with direct Builds, EventStore and Tenants checkouts, .NET 11, Bash, Python 3 and public NuGet access. Stop if the build fails.

```bash
project=tests/Hexalith.Parties.Ci.Tests/Hexalith.Parties.Ci.Tests.csproj
dotnet build "$project" -c Release -p:UseHexalithProjectReferences=false -p:UseNuGetDeps=true
dotnet test --project "$project" -c Release --no-build --no-restore --filter-class Hexalith.Parties.Ci.Tests.AspireRuntimePreparationTests
dotnet test --project "$project" -c Release --no-build --no-restore --filter-class Hexalith.Parties.Ci.Tests.NativeAdminUiBuildProfileTests
```

### Local results

The Release build on baseline `17241c35c4579b2b5d9688e118178cdaaa181497` plus the test edits passed with no warnings or errors. The repository's patch roll-forward selected .NET SDK 11.0.101. An independent MSBuild evaluation using command-line overrides confirmed all 13 rows below. Source stayed off. The API and host properties matched their symbols.

| Selected SDK | Input | Rows | Identity | API, hosts, selectors and cancellable projections | Callback retired |
| --- | --- | ---: | --- | --- | --- |
| 7.5.2, 7.6.0-preview.1, 7.6.0+foreign | Catalog | 3 | Exact input | On | No |
| Same three | Override over 7.5.1 | 3 | Empty | Off | No |
| Same three | Override with conflicting identity | 3 | 7.5.1 | Off | No |
| 7.5.1, 7.6.0 | Catalog | 2 | Exact input | On | Yes |
| 7.5.1, 7.6.0 | Override over the other control | 2 | Empty | On | Yes |

In a disposable copy, granting callback retirement to every catalog match caused exactly the three unqualified catalog rows to fail on the callback assertion. The other ten passed.

The project-level runs used `--output Detailed`. All 195 tests in `AspireRuntimePreparationTests` and 23 in `NativeAdminUiBuildProfileTests` passed with zero skips. Each matrix row ran once. All nine unqualified results exited 1 with `requires an exact SDK version` and the original value. None attempted a compiler invocation or retained `prepared.json` or `target.txt`. All nine actual native builds passed the public archive checks, including exact SDK receipts for 7.5.1 and 7.6.0.
