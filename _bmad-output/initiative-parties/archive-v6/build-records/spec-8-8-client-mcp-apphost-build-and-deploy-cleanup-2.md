---
title: '8.8 Fix default Standalone.slnx McpCli cohort restore and refresh consumer G12 validation'
type: 'bugfix'
created: '2026-12-01'
status: 'done'
route: 'dispatch'
review_loop_iteration: 0
baseline_commit: 'cdd7691f6b9418a0f22e0d2a8db0b51f945d907a'
story_key: '8-8-client-mcp-apphost-build-and-deploy-cleanup'
context:
  - '{project-root}/_bmad-output/implementation-artifacts/epic-8-context.md'
  - '{project-root}/_bmad-output/implementation-artifacts/8-8-client-mcp-apphost-build-and-deploy-cleanup.md'
  - '{project-root}/_bmad-output/implementation-artifacts/story-8-3-platform-api-prerequisite-matrix.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Default package-mode Release restore/build of `Hexalith.Parties.Standalone.slnx` fails in `tests/Hexalith.Parties.RuntimeArtifacts` -> `references/Hexalith.Tenants` (`a8a1c272`, `v8.1.2-1`) on two default-catalog cohort mismatches in `Directory.Packages.props`: (1) `HexalithMcpCliVersion` is omitted, falling through to `Builds`'s `5.0.1` while `Tenants/Directory.Build.targets:53-54` requires `5.0.0`; and (2) `HexalithTenantsVersion` is pinned to `8.1.1` while `Tenants` `v8.1.2-1` references `TenantAccessStateMalformedRejection` from `Hexalith.Tenants.Contracts` `8.1.2` (already published and already `Builds`'s default). In addition, the consumer-only G12 package pack/validate action item (`sprint-status.yaml:341-348`) still references stale `Commons 2.29.0 / Tenants 5.3.0`.

**Approach:** Pin `HexalithMcpCliVersion` to `5.0.0` and align `HexalithTenantsVersion` to `8.1.2` under the default catalog in `Directory.Packages.props` (matching the existing peer-family pin pattern and keeping `validate-aspire-runtime-cohort.py`'s root-vs-host family invariant intact), update the two fallback assertions in `AspireRuntimePreparationTests.cs` (`716`, `759`), add focused regression tests in `StandaloneSolutionTests.cs`, verify the full 48/48 default `Standalone.slnx` Release build plus the existing G12 pack/validate/consumer scripts on the current cohort, and close the open consumer G12 tracker row concisely without creating a new audit bundle.

**Accepted decision — 2026-12-01 (Option B, minimal + Option 1 Tenants alignment):** Fix the consumer-owned default `Standalone.slnx` Release restore/compile cohort (`HexalithMcpCliVersion=5.0.0`, `HexalithTenantsVersion=8.1.2`, zero submodule edits) and refresh consumer-only G12 pack/validate evidence on the current pinned cohort. Keep Story 8.8 `blocked`, `DW-98` `open`, `epic-8` `done`, and all 22 retained local Story 8.8 files untouched.

## Boundaries & Constraints

**Always:** Keep explicit caller properties (`-p:HexalithMcpCliVersion=...`) and alternate caller catalogs (`Hexalith1BuildPackageProps`) authoritative over the default pin. Preserve root-only submodules (zero nested submodule init), `.slnx`, CPM, warning gates (`scripts/check-no-warning-override.sh`), CRLF line endings per `.editorconfig`, and exact cohort attribution in tracker receipts. Keep Story 8.8 `blocked`, `8-7` `blocked`, `DW-98` `open`, and `epic-8` `done`.

**Never:** Edit any submodule checkout, submodule gitlink, upstream repository, or any of the 22 retained Story 8.8 local runtime files (`Client`, `Mcp`, `AdminPortal`, `Authentication`, `AppHost`, `Host G1/G2`). Never weaken `Tenants`'s cohort guard, disable warnings/audits, alter historical `tests/story-8-8-2026-12-01-761655e8/` receipts, or generate a redundant new audit bundle.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
| --- | --- | --- | --- |
| Default catalog evaluation | No `-p:HexalithMcpCliVersion`, default `Builds` catalog | `HexalithMcpCliVersion` evaluates to `5.0.0` across Parties, `RuntimeArtifacts`, and `Tenants` | Fails regression test if default pin drifts from `Tenants`'s required literal |
| Caller override | Explicit `-p:HexalithMcpCliVersion=5.0.1` or distinct caller catalog | Caller value wins; default `5.0.0` fallback does not override it | Fails regression test if unconditional assignment breaks caller authority |
| Default `Standalone.slnx` Release build | `UseHexalithProjectReferences=false`, `UseNuGetDeps=true`, no `HexalithSourceMappingMode=package` | Full `Standalone.slnx` restores and builds with `0` warnings and `0` errors while keeping `Commons 3.0.4` | Halt and diagnose any MSBuild warning/error or cohort mismatch |
| Consumer G12 pack & validation | Prebuilt Release outputs packed via `pack-release-packages.py` | All 11 `.nupkg` files pack cleanly; `validate-nuget-packages.py` and `validate-consumer-package-references.py` exit `0` | Fail closed on missing/mismatched dependency versions or consumer build failure |

</frozen-after-approval>

## Code Map

- `Directory.Packages.props:22-27` -- pins `HexalithCommonsVersion` (`3.0.4`), `HexalithEventStoreVersion` (`5.8.0`), `HexalithTenantsVersion` (`8.1.2`, aligned with `references/Hexalith.Tenants` `v8.1.2-1` and `Builds`), `HexalithFrontComposerVersion` (`6.2.0`), `HexalithMemoriesVersion` (`4.1.4`), and `HexalithMcpCliVersion` (`5.0.0`) when `$(_PartiesUsesDefaultCatalog) == 'true'`.
- `references/Hexalith.Builds/Props/Directory.Packages.props:53,55` -- read-only upstream defaults (`McpCli 5.0.1`, `Tenants 8.1.2`); do not modify.
- `references/Hexalith.Tenants/Directory.Build.props:6` & `Directory.Build.targets:53-54` -- read-only upstream guard requiring `HexalithMcpCliVersion == 5.0.0` in package mode; `v8.1.2-1` source requires `Hexalith.Tenants.Contracts` `8.1.2`; do not modify.
- `Directory.Solution.targets:9`, `scripts/PartiesRuntimeGraph.props:13`, `scripts/validate-aspire-runtime-cohort.py:87,97` -- propagate and enforce identical root-vs-host `HexalithMcpCliVersion` and `HexalithTenantsVersion`; requires root pins (not edge-only overrides).
- `tests/Hexalith.Parties.Ci.Tests/StandaloneSolutionTests.cs` -- existing solution/dependency-boundary test class; add focused regression tests for default `HexalithMcpCliVersion` cohort alignment and caller/alternate-catalog override.
- `tests/Hexalith.Parties.Ci.Tests/AspireRuntimePreparationTests.cs:716,759` -- fallback default-catalog assertions for `HexalithTenantsVersion`; update from `"8.1.1"` to `"8.1.2"`.
- `scripts/{pack-release-packages.py,validate-nuget-packages.py,validate-consumer-package-references.py}` -- existing release pack, package metadata, and isolated package-only consumer validators; reuse as-is.
- `_bmad-output/implementation-artifacts/{sprint-status.yaml,story-8-3-platform-api-prerequisite-matrix.md,tests/test-summary.md}` -- update consumer G12 tracker row (`sprint-status.yaml:341-348` -> `done`), G12 matrix note, and concise test-summary entry.

## Tasks & Acceptance

**Execution:**
- [x] `Directory.Packages.props` -- pin `HexalithMcpCliVersion` to `5.0.0` and align `HexalithTenantsVersion` to `8.1.2` under `$(_PartiesUsesDefaultCatalog) == 'true'` alongside lines 22–27 -- aligns the default runtime-graph cohort with committed `Tenants` (`v8.1.2-1` / `McpCli 5.0.0`) while preserving caller/alternate-catalog authority and `validate-aspire-runtime-cohort.py` parity.
- [x] `tests/Hexalith.Parties.Ci.Tests/{StandaloneSolutionTests.cs,AspireRuntimePreparationTests.cs}` -- add focused xUnit v3 tests covering the I/O matrix (default catalog evaluates `HexalithMcpCliVersion=5.0.0` matching `Tenants`, and explicit caller override / alternate catalog win) and update `AspireRuntimePreparationTests.cs:716,759` fallback `HexalithTenantsVersion` assertions to `"8.1.2"` -- prevents future `Builds`-vs-`Tenants` cohort regressions.
- [x] Build, test, and G12 validation -- run default `Hexalith.Parties.Standalone.slnx` Release build (full `48/48`), direct xUnit v3 Release suites (`Ci.Tests` including `StandaloneSolutionTests`, `PackagePublicationProductTests`, `AspireRuntimePreparationTests`; `Contracts.Tests`; `Mcp.Tests`; `Client.Tests`), `pack-release-packages.py`, `validate-nuget-packages.py`, and `validate-consumer-package-references.py` into `/tmp` (cleaned up afterward), plus `scripts/check-no-warning-override.sh` -- proves full default solution build and consumer G12 parity green on the pinned cohort.
- [x] `_bmad-output/implementation-artifacts/{sprint-status.yaml,story-8-3-platform-api-prerequisite-matrix.md,tests/test-summary.md}` -- close the consumer G12 action item (`sprint-status.yaml:341-348`) and record concise dated command/result evidence, keeping `8-8: blocked`, `8-7: blocked`, `DW-98: open`, and `epic-8: done` -- keeps tracking ledgers synchronized with zero redundant artifacts.

**Acceptance Criteria:**
- Given clean `cdd7691f` plus the `Directory.Packages.props` pins, when `dotnet build Hexalith.Parties.Standalone.slnx --configuration Release -p:UseHexalithProjectReferences=false -p:UseNuGetDeps=true -m:1` runs without `-p:HexalithSourceMappingMode=package`, then it succeeds (`48/48`) with `0` warnings and `0` errors and evaluates `HexalithCommonsVersion=3.0.4`, `HexalithEventStoreVersion=5.8.0`, `HexalithTenantsVersion=8.1.2`, and `HexalithMcpCliVersion=5.0.0`.
- Given the packed 11 Release `.nupkg` artifacts in a temporary output directory, when `validate-nuget-packages.py` and `validate-consumer-package-references.py` run, then both exit `0` against the current pinned cohort.
- Given all tests and tracking updates are complete, when `scripts/check-no-warning-override.sh` and CRLF-aware `git diff --check` run, then both exit `0`, zero submodule gitlinks or retained Story 8.8 files are modified, and `sprint-status.yaml` marks the consumer G12 refresh `done` while keeping `8-8: blocked`.

## Implementation Notes

- Pinned `HexalithMcpCliVersion=5.0.0` (line 27) and aligned `HexalithTenantsVersion=8.1.2` (line 24) under `'$(_PartiesUsesDefaultCatalog)' == 'true'` in `Directory.Packages.props` after initial build revealed `references/Hexalith.Tenants` (`v8.1.2-1`) requires `Hexalith.Tenants.Contracts` `8.1.2` (`TenantAccessStateMalformedRejection`); renegotiated and approved by human (Option 1).
- Added `DefaultCatalogAlignsMcpCliVersionWithTenantsCohort` and `CallerOverrideAndAlternateCatalogWinOverDefaultMcpCliPin` in `tests/Hexalith.Parties.Ci.Tests/StandaloneSolutionTests.cs` and updated fallback assertions at `tests/Hexalith.Parties.Ci.Tests/AspireRuntimePreparationTests.cs:716,759` from `"8.1.1"` to `"8.1.2"`.
- Verified default `dotnet build Hexalith.Parties.Standalone.slnx --configuration Release -p:UseHexalithProjectReferences=false -p:UseNuGetDeps=true -m:1` (`48/48` projects, `0` warnings, `0` errors; `Commons=3.0.4`, `EventStore=5.8.0`, `Tenants=8.1.2`, `McpCli=5.0.0`), direct xUnit v3 Release suites (`Ci.Tests` 158/158, `Contracts.Tests` 271/271, `Mcp.Tests` 94/94, `Client.Tests` 347/347, `PackageCatalogFallbackTests` 3/3), all three G12 scripts (`pack-release-packages.py`, `validate-nuget-packages.py`, `validate-consumer-package-references.py` exit `0`, `/tmp` cleaned up), `scripts/check-no-warning-override.sh` exit `0`, and CRLF `git diff --check` exit `0`.
- Closed the consumer G12 refresh action item in `sprint-status.yaml` and recorded concise dated evidence in `story-8-3-platform-api-prerequisite-matrix.md` and `tests/test-summary.md`, keeping `8-8: blocked`, `8-7: blocked`, `DW-98: open`, `epic-8: done`, and all 22 retained Story 8.8 files and submodules untouched (note: external workspace drift on `references/Hexalith.EventStore` `72f56708..3002da87` was preserved untouched).
- Review patches applied and re-verified: updated `Directory.Packages.props:18-21` comment; added `isolateEnvironment` to `EffectivePackageVersions.ReadProperty`; hardened `StandaloneSolutionTests.cs` (`isolateEnvironment: true`, `CiTestPaths.RepoFile` for `Tenants`, `_PartiesRuntimeBuildProperties` forwarding + `HexalithTenantsVersion=8.1.2` + `HexalithSourceMappingMode=package`, synthetic `"99.1.1"` sentinel, alternate-catalog `RuntimeArtifacts` check, single-literal guard); extended `AspireRuntimePreparationTests.cs` and `PackageCatalogFallbackTests.cs` for `HexalithMcpCliVersion`; ran full `Standalone.slnx` Release build (`48/48`, `0/0`), all direct xUnit v3 suites (`Ci.Tests` 3 targeted classes `158/158`, `Contracts.Tests` `271/271`, `Mcp.Tests` `94/94`, `Client.Tests` `347/347`, `Server.Tests` `315/315`, `AdminPortal.Tests` `362/362`, `Parties.Tests` `PackageCatalogFallbackTests` + `EffectivePackageVersionsTests` `11/11`), all 3 G12 scripts (exit `0`, `/tmp` cleaned up), `scripts/check-no-warning-override.sh` (exit `0`), and CRLF `git diff --check` (exit `0`); aligned tracking receipts to disclose external `references/Hexalith.EventStore` `3002da87` vs untouched committed `72f56708`.

## Spec Change Log

## Review Triage Log

| ID | Layer | Location | Verdict | Route | Evidence |
| --- | --- | --- | --- | --- | --- |
| VG-1 | verification-gap | `Directory.Packages.props:27`, `AspireRuntimePreparationTests.cs:687-764`, `PackageCatalogFallbackTests.cs:12-18` | `medium` | `patch` | Pre-verified: `-p:` is immutable in MSBuild and alternate catalog skips `_PartiesUsesDefaultCatalog`; removing `'$(HexalithMcpCliVersion)' == ''` or moving line 27 post-import would not fail any test. Extend both suites with `HexalithMcpCliVersion`. |
| VG-2 | verification-gap | `test-summary.md:3104`, `story-8-3:1961`, `sprint-status.yaml:346-352` | `medium` | `patch` | Verified: `references/Hexalith.EventStore` was externally at uncommitted `3002da87` (`72f56708..3002da87`) during `Standalone.slnx` and `Contracts.Tests` runs; preserve external checkout untouched and explicitly disclose `EventStore 3002da87` vs committed `72f56708` in all three receipts. |
| BH-1 | blind-hunter | `test-summary.md:3104`, `story-8-3:1961`, `sprint-status.yaml:346-352` | `medium` | `patch` | Same root cause as VG-2 / EC-4: disclose exact external `references/Hexalith.EventStore` `3002da87` checkout vs committed `72f56708` gitlink consistently across receipts without touching the submodule. |
| BH-2 | blind-hunter | `Directory.Packages.props:24`, `sprint-status.yaml:355` | `medium` | `patch` | Verified: after bumping `HexalithTenantsVersion` `8.1.1 -> 8.1.2` and closing G12 consumer parity, `Tenants`-consuming suites (`Server.Tests`, `AdminPortal.Tests`) were not executed; run them on the `8.1.2`/`5.0.0` cohort and record exact counts. |
| BH-3 | blind-hunter | `StandaloneSolutionTests.cs:167-171` | `low` | `patch` | Verified: querying `Hexalith.Tenants.csproj` alone reads `Tenants/Directory.Build.props:6` without exercising Parties' `_PartiesRuntimeBuildProperties` forwarding; also assert `RuntimeArtifacts`'s `_PartiesRuntimeBuildProperties` carries `HexalithMcpCliVersion={tenantsRequiredVersion}`. |
| BH-4 | blind-hunter | `EffectivePackageVersions.cs:13-25`, `StandaloneSolutionTests.cs:157-245` | `medium` | `patch` | Verified: `EffectivePackageVersions.Query` supports `isolateEnvironment` but `ReadProperty` omits the parameter, allowing ambient env vars to pollute `ReadProperty` while sibling `ReadPackages` strips them. |
| BH-5 | blind-hunter | `StandaloneSolutionTests.cs:188,241-250` | `low` | `patch` | Verified: `explicitVersion = "5.0.1"` collides with `Builds`'s default (`5.0.1`), and alternate-catalog assertions omit `RuntimeArtifacts`; switch sentinel to `"99.1.1"` and add `RuntimeArtifacts` check. |
| BH-6 | blind-hunter | `PackageCatalogFallbackTests.cs:12-18`, `AspireRuntimePreparationTests.cs:687-764` | `medium` | `patch` | Same root cause as VG-1: extend both existing catalog-precedence suites to include `HexalithMcpCliVersion`. |
| BH-7 | blind-hunter | `StandaloneSolutionTests.cs:148-182` | `low` | `patch` | Verified: new tests check `HexalithMcpCliVersion` only, omitting `HexalithTenantsVersion` on `RuntimeArtifacts` and `HexalithSourceMappingMode=package` behavior on `HexalithMcpCliVersion`; add direct assertions. |
| BH-8 | blind-hunter | `StandaloneSolutionTests.cs:258-271` | `low` | `patch` | Verified: `ReadTenantsRequiredMcpCliVersion` uses a single `IndexOf` and would ignore a second allowed literal if `Tenants` adds one; assert no second occurrence exists. |
| BH-9 | blind-hunter | `Directory.Packages.props:18-21` | `low` | `patch` | Verified: comment directly above edited lines still says `Keep the signed Platform v2.9.0 owner versions` despite `EventStore 5.8.0`, `Tenants 8.1.2`, and `McpCli 5.0.0`; update comment accurately. |
| BH-10 | blind-hunter | `scripts/validate-nuget-packages.py:367-372`, `scripts/validate-consumer-package-references.py:500-513` | `low` | `reject` | Pre-existing validator scope unchanged by this diff; `ContractsPackageTests.cs:90-91` (`271/271`) already verifies `Hexalith.McpCli.Abstractions` in the packed `Contracts` nuspec, and extending unrelated Python scripts adds non-trivial complexity. |
| BH-11 | blind-hunter | `sprint-status.yaml:349`, `story-8-3:1960-1961`, `spec-8-8-...-2.md:71,74` | `low` | `patch` | Verified for `sprint-status.yaml` & `story-8-3`: clarify `Ci.Tests (158/158, 3 targeted classes)`, include `PackageCatalogFallbackTests (3/3)` and `Server`/`AdminPortal` runs, and note post-`cdd7691f` resolution in `Builds` row; spec-edit portion (`spec-8-8-...-2.md`) rejected per review rules. |
| EC-1 | edge-case-hunter | `EffectivePackageVersions.cs:13-25`, `StandaloneSolutionTests.cs:157-245` | `medium` | `patch` | Same root cause as BH-4: add optional `isolateEnvironment` parameter to `EffectivePackageVersions.ReadProperty` and pass `isolateEnvironment: true` in `StandaloneSolutionTests.cs`. |
| EC-2 | edge-case-hunter | `StandaloneSolutionTests.cs:167-171` | `low` | `patch` | Verified: `CiTestPaths.RepoFile` resolves `HexalithTestRoot:Hexalith.Tenants` while raw relative path in `ReadProperty` bypasses it; pass `CiTestPaths.RepoFile(...)` for the `Tenants` project path. |
| EC-3 | edge-case-hunter | `StandaloneSolutionTests.cs:266-270` | `low` | `patch` | Same root cause as BH-8: assert `condition.IndexOf(marker, end, StringComparison.Ordinal).ShouldBe(-1, ...)`. |
| EC-4 | edge-case-hunter | `references/Hexalith.EventStore:hunk` & receipts | `medium` | `patch` | Same root cause as VG-2 / BH-1: disclose exact external `references/Hexalith.EventStore` `3002da87` workspace checkout vs committed `72f56708` gitlink across all receipts without modifying the submodule. |

## Verification

**Commands:**
- `dotnet build Hexalith.Parties.Standalone.slnx --configuration Release -p:UseHexalithProjectReferences=false -p:UseNuGetDeps=true -m:1` -- expected: exit 0, 0 warnings, 0 errors.
- Direct xUnit v3 Release runs for `Hexalith.Parties.Ci.Tests` (`-class Hexalith.Parties.Ci.Tests.StandaloneSolutionTests`, `-class Hexalith.Parties.Ci.Tests.PackagePublicationProductTests`, and `-class Hexalith.Parties.Ci.Tests.AspireRuntimePreparationTests`), `Hexalith.Parties.Contracts.Tests`, `Hexalith.Parties.Mcp.Tests`, and `Hexalith.Parties.Client.Tests` -- expected: 0 failures, 0 unexpected skips.
- `python3 scripts/pack-release-packages.py /tmp/parties-g12-pack 0.0.0-g12-verify && python3 scripts/validate-nuget-packages.py /tmp/parties-g12-pack && python3 scripts/validate-consumer-package-references.py /tmp/parties-g12-pack --work-directory /tmp/parties-g12-consumer` -- expected: exit 0 for all 3 commands (followed by removing both `/tmp` dirs).
- `bash scripts/check-no-warning-override.sh && git -c core.whitespace=blank-at-eol,blank-at-eof,space-before-tab,cr-at-eol diff --check` -- expected: exit 0.
