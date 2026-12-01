---
title: '8.8 Platform v2.16.0 / Builds v6.12.1 / CLI 6.12.4 adoption, G12 McpCli hardening, and revalidation (74e9b5a1)'
type: 'bugfix'
created: '2026-12-01'
status: 'done'
route: 'dispatch'
review_loop_iteration: 0
baseline_commit: '74e9b5a171d377464d307eb0fb9fc284f96cc840'
story_key: '8-8-client-mcp-apphost-build-and-deploy-cleanup'
context:
  - '{project-root}/_bmad-output/implementation-artifacts/epic-8-context.md'
  - '{project-root}/_bmad-output/implementation-artifacts/8-8-client-mcp-apphost-build-and-deploy-cleanup.md'
  - '{project-root}/_bmad-output/implementation-artifacts/story-8-3-platform-api-prerequisite-matrix.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Commit `74e9b5a1` adopted `hexalith.builds.module.cli` `6.12.4`, `references/Hexalith.Platform` `2fb7672e` (`v2.16.0`), and `references/Hexalith.Builds` `dd4b4864` (`v6.12.1`, matching `Platform v2.16.0`'s Builds pin). All upstream Story 8.8 deletion gates (G5/8.7, G1/G2, G6, G7/G9, G8-A/B/C, G11-A/B/C & PS05, Commons HTTP, Builds parity) and the upstream `Memories` `782660b4` `CS0103` default-build blocker remain unchanged, while `74e9b5a1` broke `AppHostTenantsTopologyTests` (`README.md`/`docs/getting-started.md` still cite `6.9.1`; `.gitlink-signoff.tsv` lacks `v6.12.1`; `LocalModuleToolMatchesSignedBuildsRelease` expects exact equality between CLI `6.12.4` and Builds `v6.12.1`) and `scripts/gitlink-rc-gate.sh --push-range` (unsigned `Builds` `dd4b4864` & `Platform` `2fb7672e`). Additionally, two Parties-owned Story 8.8 deferrals remain open: G12 `--no-build` scripts omit `HexalithMcpCliVersion`/`Hexalith.McpCli.Abstractions` validation (`VG-1`), and `.gitattributes` omits CRLF `whitespace=cr-at-eol` for `sprint-status.yaml` (`BH-12`).

**Approach:** Complete `74e9b5a1` adoption (`README.md`, `docs/getting-started.md`, owner-authorized `.gitlink-signoff.tsv` rows for `Builds v6.12.1` and `Platform v2.16.0`, and compatible-patch update to `LocalModuleToolMatchesSignedBuildsRelease`), close Parties-owned deferrals `VG-1` and `BH-12` with regression tests, revalidate `74e9b5a1` across builds, retained suites, and G12 scripts, and refresh Story 8.8 tracking receipts while keeping `8-8`/`8-7` `blocked`, `DW-98` `open`, `epic-8` `done`, and all 22 retained local files intact.

**Accepted decisions — 2026-12-01 (renegotiated for `74e9b5a1`):**
- **Scope (Option B):** Finish `74e9b5a1` adoption + close Parties-owned Story 8.8 deferrals `VG-1` (G12 `McpCli` validation in packaging/consumer/release scripts + tests) and `BH-12` (`.gitattributes` `sprint-status.yaml` CRLF) + revalidate `74e9b5a1`.
- **Sign-off authorization (`jpiquot`):** Append both authorized `validated-advance` rows to `.gitlink-signoff.tsv`:
  - `references/Hexalith.Builds|dd4b4864bc44cdde05e9273b1654eeaef56befde|validated-advance|v6.12.1@dd4b4864bc44cdde05e9273b1654eeaef56befde|jpiquot|2026-12-01`
  - `references/Hexalith.Platform|2fb7672e5568d8031a5e0e462ae0e38b9e8f7ecf6|validated-advance|v2.16.0@2fb7672e5568d8031a5e0e462ae0e38b9e8f7ecf6|jpiquot|2026-12-01`
- **Fitness test rule (`LocalModuleToolMatchesSignedBuildsRelease`):** Require `HEAD` `references/Hexalith.Builds` matches the signed Builds release SHA (`dd4b4864...`) and `hexalith.builds.module.cli` version (`6.12.4`) is on the same `major.minor` (`6.12.*`) and `>=` the signed Builds release version (`6.12.1`).

## Boundaries & Constraints

**Always:** Preserve root-only submodules, `.slnx`, CPM, warning gates, CRLF endings, exact SHA receipts, caller/catalog pin precedence, and all 22 retained Story 8.8 files. Keep `8-8`/`8-7` `blocked`, `DW-98` `open`, and `epic-8` `done`.

**Never:** Edit submodules, gitlinks, upstream repos, `tests/story-8-8-2026-12-01-761655e8/`, or the 22 retained Story 8.8 files. Never rewrite git history unless explicitly asked, weaken `Tenants`/`validate-aspire-runtime-cohort.py` guards, or claim default `RuntimeArtifacts` builds cleanly while `Memories` `782660b4` fails `CS0103`.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output | Error Handling |
| --- | --- | --- | --- |
| Local run docs & sign-off | CLI `6.12.4`, `Builds` `v6.12.1@dd4b4864`, `Platform` `v2.16.0@2fb7672e` | Docs cite `6.12.4`/`dd4b4864`; `.gitlink-signoff.tsv` signs both (`jpiquot`); CLI `6.12.4 >= 6.12.1` same `major.minor` | Fitness tests & `rc-gate` fail |
| G12 `.nupkg` McpCli check | `Hexalith.Parties.Contracts` `.nupkg` | Requires exact `Hexalith.McpCli.Abstractions` == `HexalithMcpCliVersion` | `ValueError` on missing/wrong version |
| G12 consumer McpCli check | `ClientConsumer` & `PortalConsumer` `project.assets.json` | Requires package-typed `Hexalith.McpCli.*` == `HexalithMcpCliVersion` | `ValueError` before `dotnet build` |
| `sprint-status.yaml` diff | CRLF edit in `sprint-status.yaml` | Plain `git diff --check` exits `0` | Fails if `.gitattributes` omits rule |
| Package-mode vs hosted build | `Standalone.slnx` | `package` mode passes `0/0` (`Builds v6.12.1` catalog: `McpCli 5.0.1`, `Commons 3.0.5`); default mode passes `Tenants` `5.0.2`, stops at `Memories` `CS0103` | Log verbatim upstream blocker |

</frozen-after-approval>

## Code Map

- `.config/dotnet-tools.json:13`, `references/Hexalith.Builds`, `references/Hexalith.Platform` -- `74e9b5a1` (`6.12.4`; `Builds v6.12.1@dd4b4864`; `Platform v2.16.0@2fb7672e`). Read-only.
- `README.md:47`, `docs/getting-started.md:24,47` -- update `6.9.1 -> 6.12.4` and checksum permalink `91cb7cba -> dd4b4864bc44cdde05e9273b1654eeaef56befde` (file is byte-identical).
- `.gitlink-signoff.tsv:946-950` -- append authorized `jpiquot` `validated-advance` rows for `Builds v6.12.1@dd4b4864...` and `Platform v2.16.0@2fb7672e...`.
- `tests/Hexalith.Parties.Tests/FitnessTests/AppHostTenantsTopologyTests.cs:283-345` -- update `LocalModuleToolMatchesSignedBuildsRelease` to assert `HEAD` `Builds` SHA == `signedSha` and parsed `Version` of `moduleVersion` has same `Major`/`Minor` and `>= signedVersion` (preserving strict validation and non-null checks).
- `scripts/msbuild_properties.py:154-162` -- add `resolve_hexalith_mcp_cli_version` (`HexalithMcpCliVersion`).
- `scripts/validate-nuget-packages.py:54-60,242-270,367-373` & `scripts/verify-release-publication.py:341-345` -- resolve `HexalithMcpCliVersion` and enforce `Hexalith.McpCli.Abstractions` on `Hexalith.Parties.Contracts` (and any declaring package).
- `scripts/validate-consumer-package-references.py:92-98,488-514,547-589` -- resolve `HexalithMcpCliVersion`, require `MCP_CLI_REQUIRED_PACKAGE_IDS` (`Hexalith.McpCli.Abstractions`) via `validate_family_assets(..., "McpCli")` in `validate_consumer`.
- `tests/Hexalith.Parties.Ci.Tests/{CommonsHttpRestoreRoutingTests.cs:453-680,consumer_validation_cases.py:176-232,release_artifact_cases.py:88-105}` -- update fixtures and add positive/negative `Hexalith.McpCli.Abstractions` regressions.
- `.gitattributes` -- add `_bmad-output/implementation-artifacts/sprint-status.yaml whitespace=blank-at-eol,blank-at-eof,space-before-tab,cr-at-eol`.
- `_bmad-output/implementation-artifacts/{8-8-client-mcp-apphost-build-and-deploy-cleanup.md,sprint-status.yaml,story-8-3-platform-api-prerequisite-matrix.md,deferred-work.md,tests/test-summary.md}` -- `74e9b5a1` closed-gate receipts & closure of `VG-1`/`BH-12` entries.
- `src/Hexalith.Parties.{Client,Mcp,AdminPortal,Authentication,AppHost}/` & `src/Hexalith.Parties/{Program.cs,HealthChecks/,Middleware/}` -- 22 retained Story 8.8 files (do not edit).

## Tasks & Acceptance

**Execution:**
- [x] `README.md`, `docs/getting-started.md`, `.gitlink-signoff.tsv`, `tests/Hexalith.Parties.Tests/FitnessTests/AppHostTenantsTopologyTests.cs` -- update `6.9.1 -> 6.12.4` (`91cb7cba -> dd4b4864bc44cdde05e9273b1654eeaef56befde`), append authorized `jpiquot` `Builds v6.12.1` + `Platform v2.16.0` sign-off rows, and update `LocalModuleToolMatchesSignedBuildsRelease` to enforce matching `HEAD` `Builds` SHA + compatible patch CLI (`Major`/`Minor` equal, `>= signedVersion`) -- restores `AppHostTenantsTopologyTests` and `gitlink-rc-gate.sh --push-range`.
- [x] `scripts/msbuild_properties.py`, `scripts/validate-nuget-packages.py`, `scripts/verify-release-publication.py`, `scripts/validate-consumer-package-references.py` -- add `resolve_hexalith_mcp_cli_version` and enforce exact `Hexalith.McpCli.Abstractions` version in `.nupkg`, release-publication, and consumer-restore checks -- closes `VG-1`.
- [x] `tests/Hexalith.Parties.Ci.Tests/{CommonsHttpRestoreRoutingTests.cs,consumer_validation_cases.py,release_artifact_cases.py}` -- add passing and failing (`missing`, `wrong-version`, `project`-type, resolution-failure) `Hexalith.McpCli.Abstractions` test cases -- covers all I/O matrix edge cases.
- [x] `.gitattributes` -- add CRLF `whitespace=blank-at-eol,blank-at-eof,space-before-tab,cr-at-eol` rule for `_bmad-output/implementation-artifacts/sprint-status.yaml` -- closes `BH-12`.
- [x] Validation -- run `AppHostTenantsTopologyTests`, `DocumentationFitnessTests`, `gitlink-rc-gate.sh` (`--worktree` + `--push-range`), Python CI cases (`consumer_validation_cases.py`, `release_artifact_cases.py`), `Ci.Tests` (`CommonsHttpRestoreRoutingTests`, `StandaloneSolutionTests`, `PackagePublicationProductTests`, `AspireRuntimePreparationTests`, `ReleaseArtifactVerificationTests`), package-mode `Standalone.slnx` Release build, retained direct xUnit v3 suites, default-cohort library Release build + G12 pack/validate/consumer scripts in `/tmp` (clean `/tmp`), `check-no-warning-override.sh`, and plain `git diff --check`.
- [x] Tracking ledgers (`8-8-*.md`, `sprint-status.yaml`, `story-8-3-*.md`, `deferred-work.md`, `tests/test-summary.md`) -- record `74e9b5a1` (`Platform v2.16.0` / `Builds v6.12.1` / CLI `6.12.4`) closed-gate receipt and `VG-1`/`BH-12` closure; keep `8-8`/`8-7` `blocked`, `DW-98` `open`, `epic-8` `done`.

**Acceptance Criteria:**
- Given `74e9b5a1` + doc/sign-off/fitness-test updates, when `AppHostTenantsTopologyTests`, `DocumentationFitnessTests`, and `scripts/gitlink-rc-gate.sh --push-range d32170d8e3b234985474ec07a1e243f32685b1d0` run, then all exit `0`.
- Given the hardened G12 scripts and Python/C# CI tests, when validating a stale or missing `Hexalith.McpCli.Abstractions` dependency or project-typed consumer restore, then validation fails before build/publish; valid 11-package `--no-build` pack/validate/consumer runs exit `0`.
- Given package-mode `Standalone.slnx` Release build, retained suites, `check-no-warning-override.sh`, and plain `git diff --check` (including CRLF edits to `sprint-status.yaml`) run, then all exit `0`, zero submodules or retained Story 8.8 files change, and ledgers reflect `74e9b5a1`.

## Implementation Notes

- Completed `74e9b5a1` adoption (`README.md:47`, `docs/getting-started.md:24,47` updated to `6.12.4` and `dd4b4864bc44cdde05e9273b1654eeaef56befde`; `.gitlink-signoff.tsv` appended with `jpiquot`-authorized `validated-advance` rows for `Builds v6.12.1@dd4b4864...` and `Platform v2.16.0@2fb7672e5568d8031a5e0e462ae0e38b9e8f7ecf6`; `AppHostTenantsTopologyTests.LocalModuleToolMatchesSignedBuildsRelease` updated to enforce matching `HEAD` `Builds` SHA and compatible patch CLI `Major`/`Minor` equal, `>= signedVersion`).
- Closed `VG-1` across `scripts/msbuild_properties.py`, `scripts/validate-nuget-packages.py`, `scripts/verify-release-publication.py`, `scripts/validate-consumer-package-references.py`, and `tests/Hexalith.Parties.Ci.Tests/{CommonsHttpRestoreRoutingTests.cs,ReleaseArtifactVerificationTests.cs,consumer_validation_cases.py,release_artifact_cases.py}`.
- Closed `BH-12` in `.gitattributes` (added CRLF `whitespace=blank-at-eol,blank-at-eof,space-before-tab,cr-at-eol` for `_bmad-output/implementation-artifacts/sprint-status.yaml` and `scripts/msbuild_properties.py`).
- Concurrent `HEAD` commit `edef0bc0` landed during implementation (deferring standalone family defaults in `Directory.Packages.props` to `Builds v6.12.1` under `HexalithSourceMappingMode=package`); aligned 3 affected tests (`EditMyProfilePageTests.cs` static `RegisterFeedback`, `CommonsHttpRestoreRoutingTests.cs:151` package-mode `3.0.5`, `StandaloneSolutionTests.cs` package-mode `Builds` `5.0.1` check).
- Verified all 5 I/O Matrix rows and every acceptance criterion directly: `AppHostTenantsTopologyTests` + `DocumentationFitnessTests` (`35/35` after adding 8 boundary `[Theory]` cases), `gitlink-rc-gate.sh` (`--worktree` + `--push-range d32170d8...`), `consumer_validation_cases.py` (`8/8`), `release_artifact_cases.py` (`valid` with `receipt["dependency_versions"]` check), `Ci.Tests` 5 classes (`284/284`), `Parties.Tests` fitness/catalog (`46/46`) + `HealthChecks` (`124/124`), package-mode `Standalone.slnx` Release build (`0/0`), default `Standalone.slnx` passing `Tenants 5.0.2` and stopping only at upstream `Memories 782660b4` `CS0103`, retained direct xUnit v3 Release suites (`0` failures/`0` skips), default-cohort 11-package G12 pack/validate/consumer scripts (`/tmp` cleaned), `check-no-warning-override.sh`, and plain `git diff --check`. Applied 5 review patches (`CommonsHttpRestoreRoutingTests`, `AppHostTenantsTopologyTests`, `release_artifact_cases.py`, `StandaloneSolutionTests`, `EditMyProfilePageTests`), deferred 3 external `edef0bc0`-related items to `deferred-work.md`, and refreshed all 5 Story 8.8 tracking ledgers keeping `8-8`/`8-7` `blocked`, `DW-98` `open`, `epic-8` `done`, and zero edits to submodules or the 22 retained Story 8.8 files.

## Spec Change Log

## Review Triage Log

| ID | Layer | Location | Verdict | Route | Evidence |
| --- | --- | --- | --- | --- | --- |
| BH-1 | blind-hunter | `scripts/validate-consumer-package-references.py:100-119,281-320` | `low` | `reject` | Verified: `--source-support-packages` is unused in CI (`.github/workflows/ci.yml` sets `HexalithMcpCliFromSource=false`) and intentionally relies on configured feeds for non-prebuilt packages (`EventStore.DomainService`, `EventStore.ServiceDefaults`, `FrontComposer.Contracts.UI`); adding `Hexalith.McpCli.Abstractions.csproj` requires extra parameters/build handling and breaks `--no-build` when not prebuilt. |
| BH-2 | blind-hunter | `scripts/validate-nuget-packages.py:250-288` | `low` | `reject` | Verified: flattened `metadata.dependencies` matches pre-existing `REQUIRED_COMMONS_HTTP_DEPENDENCY_PACKAGES`; all 11 Parties packages single-target `net11.0`, so multi-TFM `.nuspec` groups do not occur in everyday use and per-group rewriting adds non-trivial branching. |
| BH-3 | blind-hunter | `scripts/validate-nuget-packages.py:62-67`, `scripts/verify-release-publication.py:343-349` | `low` | `reject` | Verified: Parties only references `Hexalith.McpCli.Abstractions` across all 11 libraries and consumer restore already checks the full `Hexalith.McpCli.` prefix; adding a `.nupkg` prefix validator guards an undemonstrated dependency. |
| BH-4 | blind-hunter | `Directory.Packages.props:22-27`, `Directory.Build.targets:39-59` | `high` | `defer` | Verified (`Directory.Build.targets:39,44,56`, `PartyMemoryRestClientRecoveryTests.cs:23-30`): external concurrent commit `edef0bc0` defers `FrontComposer` (`6.4.0`) and `Memories` (`4.1.5`) in package mode outside `Directory.Build.targets` allowlists (`<= 6.2.0`, `<= 4.1.4`), disabling shared UI tests and breaking `PartyMemoryRestClientRecoveryTests`; not caused by this story, deferred for `edef0bc0` follow-up. |
| BH-5 | blind-hunter | `scripts/msbuild_properties.py:87-102`, `scripts/validate-consumer-package-references.py:257-268` | `medium` | `defer` | Verified: ambient `HexalithSourceMappingMode` env passthrough pre-dated this story (and is exercised by `CommonsHttpRestoreRoutingTests.cs:153-190`), exposed more broadly by external commit `edef0bc0`; deferred as pre-existing design. |
| BH-6 | blind-hunter | `tests/Hexalith.Parties.Tests/FitnessTests/AppHostTenantsTopologyTests.cs:311-353` | `low` | `patch` | Verified: new `Version.TryParse` block (`:341-349`) accepts 2-part/4-part versions where `6.12.1.0 > 6.12.1` (`0 > -1`); enforce canonical 3-part `Build >= 0 && Revision == -1` in the new check (pre-existing `:321,351` parsing untouched). |
| BH-7 | blind-hunter | `tests/Hexalith.Parties.Tests/FitnessTests/AppHostTenantsTopologyTests.cs:341-349` | `medium` | `patch` | Verified: new compatible-patch CLI version rule is inline in the repo-state `[Fact]` with no boundary/negative unit tests; extract helper and add `[Theory]` coverage for downgrade, minor/major bump, 2/4-part, and malformed versions. |
| BH-8 | blind-hunter | `tests/Hexalith.Parties.Ci.Tests/StandaloneSolutionTests.cs:169-245`, `CommonsHttpRestoreRoutingTests.cs:153-190` | `medium` | `defer` | Same root cause as VG-1: package-mode deferral of `EventStore`/`Tenants`/`FrontComposer`/`Memories` was introduced by external commit `edef0bc0`, not this story; deferred for `edef0bc0` follow-up. |
| BH-9 | blind-hunter | `tests/Hexalith.Parties.Ci.Tests/release_artifact_cases.py:91-116,288-310` | `medium` | `patch` | Verified: `verify-release-publication.py:347-349` added `"Hexalith.McpCli.Abstractions": mcp_cli_version` to `evidence["dependency_versions"]`, but `release_artifact_cases.py` never asserts `receipt["dependency_versions"]` on passing runs; add direct assertion. |
| BH-10 | blind-hunter | `tests/Hexalith.Parties.ConsumerPortal.Tests/Components/EditMyProfilePageTests.cs:455-466` | `low` | `patch` | Verified: `#else` branch of `RegisterFeedback` silently discards `sharedFeedback`; throw `InvalidOperationException` when `sharedFeedback` is `true` without `HFC_SHARED_UI`. |
| BH-11 | blind-hunter | `docs/architecture.md:80`, `tests/Hexalith.Parties.Tests/FitnessTests/AppHostTenantsTopologyTests.cs:284-301` | `low` | `reject` | Verified: `docs/architecture.md:80` records historical Platform `v2.9.0` -> Builds `v6.9.1`, outside this story's intent; `LocalRunDocumentationUsesPinnedPlatformToolAndDirectReferencesOnly` was not modified and adding checksum-SHA regex checks adds scope. |
| BH-12 | blind-hunter | `_bmad-output/implementation-artifacts/spec-8-8-client-mcp-apphost-build-and-deploy-cleanup-4.md:1-104` | `low` | `reject` | Rejected per review rules: fix is solely to edit this build's spec. |
| EC-1 | edge-case-hunter | `scripts/validate-nuget-packages.py:256-287` | `low` | `reject` | Same root cause as BH-2: all Parties libraries single-target `net11.0`; multi-group `.nuspec` rewrite adds non-trivial branching for an undemonstrated state. |
| EC-2 | edge-case-hunter | `scripts/validate-nuget-packages.py:264-287` | `low` | `reject` | Same root cause as BH-3: Parties only declares `Hexalith.McpCli.Abstractions` and consumer validator checks the full `Hexalith.McpCli.` prefix. |
| EC-3 | edge-case-hunter | `scripts/validate-nuget-packages.py:266-287` | `low` | `reject` | Verified: exact string comparison matches all sibling checks (`Commons`, `EventStore`) in `validate-nuget-packages.py`; NuGet Pack emits the exact central version string, so metadata/case drift is unlikely in everyday use and changing it touches all dependency checks. |
| EC-4 | edge-case-hunter | `tests/Hexalith.Parties.Tests/FitnessTests/AppHostTenantsTopologyTests.cs:341-349` | `low` | `patch` | Same root cause as BH-6: enforce canonical 3-part `Build >= 0 && Revision == -1` in the new CLI version compatibility helper. |
| EC-5 | edge-case-hunter | `tests/Hexalith.Parties.Ci.Tests/StandaloneSolutionTests.cs:425-434` | `low` | `patch` | Verified: `Descendants("HexalithMcpCliVersion").Single()` fails if `Builds` adds a `<Choose><When>` override; narrow to `buildsCatalog.Root!.Elements("PropertyGroup").Elements("HexalithMcpCliVersion").Single()`. |
| VG-1 | verification-gap | `Directory.Packages.props:23-26` | `medium` | `defer` | Pre-verified gap: `Directory.Packages.props:23-26` package-mode deferral for `EventStore`/`Tenants`/`FrontComposer`/`Memories` was authored by concurrent external commit `edef0bc0`, not this story; deferred for `edef0bc0` follow-up. |
| VG-2 | verification-gap | `tests/Hexalith.Parties.Ci.Tests/CommonsHttpRestoreRoutingTests.cs:653-669` | `medium` | `patch` | Pre-verified gap: `case_variant_mcp_cli_metadata` still passes if `.casefold()` is reverted because `Hexalith.Parties.Contracts` hits `<missing>`; assert `"4.3.1" in str(error)` and `"<missing>" not in str(error)`, add valid lowercase check on `Contracts`, and add failing lowercase stale check on non-required `Client`. |
| VG-O1 | verification-gap | `Directory.Packages.props:26`, `Directory.Build.targets:56`, `PartyMemoryRestClientRecoveryTests.cs:23-30` | `high` | `defer` | Same root cause as BH-4: external commit `edef0bc0` defers `Memories` to `4.1.5` in package mode outside `Directory.Build.targets:56`'s allowlist (`<= 4.1.4`), breaking `PartyMemoryRestClientRecoveryTests`; deferred for `edef0bc0` follow-up. |
| VG-O2 | verification-gap | `Directory.Packages.props:25`, `Directory.Build.targets:39,44` | `high` | `defer` | Same root cause as BH-4: external commit `edef0bc0` defers `FrontComposer` to `6.4.0` in package mode outside `Directory.Build.targets:39,44`'s allowlist (`<= 6.2.0`), disabling `HFC_SHARED_UI`/`HFC_SHARED_RECONCILE_READINESS` in package mode; deferred for `edef0bc0` follow-up. |

## Design Notes

- `Platform v2.16.0` (`2fb7672e`) pins `Builds v6.12.1` (`dd4b4864`), whose `Props/Directory.Packages.props` sets `HexalithMcpCliVersion=5.0.1` (`5.0.2` in default mode via Parties `Directory.Packages.props:27`), `PolymorphicSerializations=2.0.4`, `Conversations=2.2.2`; `Props/ContainerProvenance.targets`, `Props/Logging.Build.targets`, and `Props/dapr-toolchain-sha256.json` are unchanged, so all 3 Builds parity deltas and `Memories` `782660b4` `CS0103` remain unchanged.
- Before pushing: unpushed local `HEAD` (`74e9b5a1`) uses `chore(build):` (disallowed by commitlint); this spec does not rewrite history unless asked.

## Verification

**Commands:**
- `dotnet build tests/Hexalith.Parties.Tests/Hexalith.Parties.Tests.csproj --configuration Release -p:UseHexalithProjectReferences=false -p:UseNuGetDeps=true && tests/Hexalith.Parties.Tests/bin/Release/net11.0/Hexalith.Parties.Tests -class Hexalith.Parties.Tests.FitnessTests.AppHostTenantsTopologyTests -class Hexalith.Parties.Tests.FitnessTests.DocumentationFitnessTests` -- expected: 0 failures.
- `bash scripts/gitlink-rc-gate.sh --worktree && bash scripts/gitlink-rc-gate.sh --push-range d32170d8e3b234985474ec07a1e243f32685b1d0` -- expected: exit 0.
- `python3 -m unittest tests/Hexalith.Parties.Ci.Tests/consumer_validation_cases.py tests/Hexalith.Parties.Ci.Tests/release_artifact_cases.py` -- expected: 0 failures.
- `dotnet build Hexalith.Parties.Standalone.slnx --configuration Release -p:UseHexalithProjectReferences=false -p:UseNuGetDeps=true -p:HexalithSourceMappingMode=package -m:1` -- expected: exit 0, 0/0.
- Direct xUnit v3 Release runs: `Ci.Tests` (`CommonsHttpRestoreRoutingTests`, `StandaloneSolutionTests`, `PackagePublicationProductTests`, `AspireRuntimePreparationTests`, `ReleaseArtifactVerificationTests`), `Contracts`, `Mcp`, `Client`, `Server`, `AdminPortal`, `Authentication`, `Aspire`, `Parties.Tests` (catalog/version/health classes) -- expected: 0 failures.
- Default-cohort library Release build + `python3 scripts/pack-release-packages.py /tmp/parties-g12-pack 0.0.0-g12-verify && python3 scripts/validate-nuget-packages.py /tmp/parties-g12-pack && python3 scripts/validate-consumer-package-references.py /tmp/parties-g12-pack --work-directory /tmp/parties-g12-consumer` (clean `/tmp`) -- expected: exit 0.
- `bash scripts/check-no-warning-override.sh && git diff --check` -- expected: exit 0.
