---
title: '8.8 Post-sync cohort alignment and revalidation (3ec2ac29)'
type: 'bugfix'
created: '2026-12-01'
status: 'done'
route: 'dispatch'
review_loop_iteration: 0
baseline_commit: '3ec2ac29d6dc78e4d25e706e964176ae071a8f8b'
story_key: '8-8-client-mcp-apphost-build-and-deploy-cleanup'
context:
  - '{project-root}/_bmad-output/implementation-artifacts/epic-8-context.md'
  - '{project-root}/_bmad-output/implementation-artifacts/8-8-client-mcp-apphost-build-and-deploy-cleanup.md'
  - '{project-root}/_bmad-output/implementation-artifacts/story-8-3-platform-api-prerequisite-matrix.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Submodule sync `3ec2ac29` updated 8 root submodules (`Builds` `a22f775d`, `CiCd` `6eb831c7`, `EventStore` `d118c1f86`, `FrontComposer` `51e91eb6`, `McpCli` `07b52cd0`, `Memories` `782660b4`, `Platform` `1fe5be5e`, `Tenants` `e45bffcc`). All upstream Story 8.8 deletion gates (G5/8.7, G1/G2, G6, G7/G9, G8-A/B/C, G11-A/B/C & PS05, Commons HTTP, Builds parity) remain closed, while two regressions broke default `Hexalith.Parties.Standalone.slnx` Release build: (1) `Tenants` `e45bffcc` (`v8.1.3-10`) and `Builds` `a22f775d` require `HexalithMcpCliVersion=5.0.2`, breaking Parties' `5.0.0` pin (`Directory.Packages.props:27`) and `StandaloneSolutionTests`; (2) `Memories` `782660b4` (post-`v4.1.5`) calls `RedisClusterTopologyReader` in `Memories.Server`, absent from published `Hexalith.Memories.ServiceDefaults` `4.1.4`/`4.1.5`, failing `CS0103` under `RuntimeArtifacts`'s `MemoriesPublishedHostedTestProfile=true`.

**Approach:** Align Parties' default `HexalithMcpCliVersion` pin (`5.0.0 -> 5.0.2`) and CI/catalog regression tests, verify package-mode `Standalone.slnx`, retained Release test suites, and consumer G12 pack/validate scripts on `McpCli 5.0.2`, and record the `3ec2ac29` closed-gate revalidation plus the verbatim upstream `Memories` `CS0103` blocker while keeping `8-8`/`8-7` `blocked`, `DW-98` `open`, `epic-8` `done`, and all 22 retained local Story 8.8 files and submodules untouched.

**Accepted decision — 2026-12-01 (Option A):** Re-align `HexalithMcpCliVersion` (`5.0.0 -> 5.0.2`) in Parties, update affected tests, re-verify package-mode build, retained suites, and G12 scripts, and record `3ec2ac29` closed-gate revalidation plus the upstream `Memories` `782660b4` `CS0103` hosted-build blocker with zero submodule edits.

## Boundaries & Constraints

**Always:** Keep `-p:HexalithMcpCliVersion` and alternate `Hexalith1BuildPackageProps` catalogs authoritative. Preserve root-only submodules, `.slnx`, CPM, warning gates, CRLF endings, and exact cohort/SHA receipts. Keep `8-8`/`8-7` `blocked`, `DW-98` `open`, `epic-8` `done`.

**Never:** Edit submodules, gitlinks, upstream repos, or the 22 retained Story 8.8 files. Never weaken `Tenants`'s guard or `validate-aspire-runtime-cohort.py`'s package-type check (`Memories.ServiceDefaults`). Never alter `tests/story-8-8-2026-12-01-761655e8/` or claim default `RuntimeArtifacts` builds cleanly while `Memories` `782660b4` fails `CS0103`.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output | Error Handling |
| --- | --- | --- | --- |
| Default catalog | Default `Builds` (`a22f775d`), no override | `HexalithMcpCliVersion=5.0.2` across Parties, `RuntimeArtifacts`, `Tenants` | Fails `StandaloneSolutionTests` on drift |
| Caller/catalog override | `-p:HexalithMcpCliVersion=99.1.1` or catalog `90.5.1` | Caller/catalog wins over default pin | Fails test on sentinel collision or override loss |
| Package-mode build | `Standalone.slnx` + `HexalithSourceMappingMode=package` | `0` warnings, `0` errors | Halt and diagnose |
| Hosted `RuntimeArtifacts` | Default `Standalone.slnx` (no mapping override) | Passes `Tenants` `5.0.2` guard; stops only at `Memories.Server` `CS0103` | Log verbatim upstream blocker |

</frozen-after-approval>

## Code Map

- `Directory.Packages.props:22-27` -- default pins (`Commons 3.0.4`, `EventStore 5.8.0`, `Tenants 8.1.2`, `FrontComposer 6.2.0`, `Memories 4.1.4`, `McpCli 5.0.0`); bump line `27` to `5.0.2`.
- `references/Hexalith.Builds/Props/Directory.Packages.props:53,55` & `references/Hexalith.Tenants/Directory.Build.targets:51-54` -- read-only upstream `McpCli 5.0.2` / `Tenants 8.1.2`.
- `references/Hexalith.Memories/src/Hexalith.Memories.Server/{Hexalith.Memories.Server.csproj:40,71,Hosting/MemoriesServerServiceCollectionExtensions.cs:393}` -- read-only upstream `CS0103` (`RedisClusterTopologyReader` absent from `4.1.4`/`4.1.5`); `scripts/validate-aspire-runtime-cohort.py:85,97` requires package type.
- `tests/Hexalith.Parties.Ci.Tests/StandaloneSolutionTests.cs:169-244,279` -- fails at `HEAD`; change `:279` sentinel `"5.0.2"` -> `"90.5.1"`.
- `tests/Hexalith.Parties.Ci.Tests/AspireRuntimePreparationTests.cs:720,765` & `tests/Hexalith.Parties.Tests/FitnessTests/PackageCatalogFallbackTests.cs:18` -- update `"5.0.0"` -> `"5.0.2"`.
- `_bmad-output/implementation-artifacts/{8-8-client-mcp-apphost-build-and-deploy-cleanup.md,sprint-status.yaml,story-8-3-platform-api-prerequisite-matrix.md,deferred-work.md,tests/test-summary.md}` -- concise `3ec2ac29` receipts.

## Tasks & Acceptance

**Execution:**
- [x] `Directory.Packages.props` -- bump `:27` `HexalithMcpCliVersion` `5.0.0 -> 5.0.2` -- aligns default cohort with `Tenants` (`e45bffcc`) and `Builds` (`a22f775d`).
- [x] `tests/Hexalith.Parties.Ci.Tests/{StandaloneSolutionTests.cs,AspireRuntimePreparationTests.cs}` & `tests/Hexalith.Parties.Tests/FitnessTests/PackageCatalogFallbackTests.cs` -- update `:279` -> `"90.5.1"` and `:720,:765,:18` -> `"5.0.2"` -- restores regression coverage without sentinel collision.
- [x] Validation -- run package-mode `Standalone.slnx` Release build (`0/0`), confirm default `RuntimeArtifacts` passes `Tenants` and stops only at `Memories` `CS0103`, run direct xUnit v3 Release suites (`Ci.Tests` 3 targeted classes, `Contracts`, `Mcp`, `Client`, `Server`, `AdminPortal`, `Authentication`, `Aspire`, `Parties.Tests` catalog/version classes), G12 pack/validate scripts in `/tmp` (clean up), and warning/CRLF checks.
- [x] Tracking ledgers (`8-8-*.md`, `sprint-status.yaml`, `story-8-3-*.md`, `deferred-work.md`, `tests/test-summary.md`) -- record `3ec2ac29` revalidation, `5.0.2` pin, and `Memories` `CS0103` blocker; keep `8-8`/`8-7` `blocked`, `DW-98` `open`, `epic-8` `done`.

**Acceptance Criteria:**
- Given `3ec2ac29` + `Directory.Packages.props:27` `5.0.2`, when package-mode `Standalone.slnx` Release build runs, then it exits `0` (`0/0`) with `HexalithMcpCliVersion=5.0.2`.
- Given the 11 packed Release `.nupkg` files in `/tmp`, when `validate-nuget-packages.py` and `validate-consumer-package-references.py` run, then both exit `0` on `McpCli 5.0.2`.
- Given all targeted Release suites, `scripts/check-no-warning-override.sh`, and CRLF `git diff --check` run, then all exit `0`, zero submodules or retained Story 8.8 files change, and ledgers record the `Memories` `782660b4` `CS0103` blocker.

## Implementation Notes

- Aligned `Directory.Packages.props:27` `HexalithMcpCliVersion` (`5.0.0 -> 5.0.2`) and updated `StandaloneSolutionTests.cs` (`"90.5.1"`, plus non-collision, `_PartiesRuntimeBuildProperties`, and `HexalithSourceMappingMode=package` override assertions), `AspireRuntimePreparationTests.cs:720,743,765` (`"5.0.2"` / mock `"5.0.3"`), and `PackageCatalogFallbackTests.cs:18` (`"5.0.2"`).
- Package-mode `Hexalith.Parties.Standalone.slnx` Release build (`-p:HexalithSourceMappingMode=package -m:1`) exited `0` (`0` warnings, `0` errors; `HexalithMcpCliVersion=5.0.2`, `HexalithCommonsVersion=3.0.5`).
- Default `Hexalith.Parties.Standalone.slnx` Release build (`-m:1`, no mapping override) passed `Tenants` (`e45bffcc`) `5.0.2` guard and built all owned Parties projects cleanly (`0` warnings; `Commons 3.0.4`, `McpCli 5.0.2`), stopping solely at upstream `Memories` `782660b4`: `references/Hexalith.Memories/src/Hexalith.Memories.Server/Hosting/MemoriesServerServiceCollectionExtensions.cs(393,39): error CS0103: The name 'RedisClusterTopologyReader' does not exist in the current context [references/Hexalith.Memories/src/Hexalith.Memories.Server/Hexalith.Memories.Server.csproj]`.
- Direct xUnit v3 Release suites passed `1,703/1,703` (`0` errors, `0` failed, `0` skipped) on both package-mode (`Commons 3.0.5`) and default-cohort (`Commons 3.0.4`) Release builds (`Ci.Tests` 3 targeted classes `158`, `Contracts` `271`, `Mcp` `94`, `Client` `347`, `Server` `315`, `AdminPortal` `362`, `Authentication` `12`, `Aspire` `9`, `Parties.Tests` catalog/version `11`, `Parties.Tests` `HealthChecks` `-failSkips` `124`).
- G12 pack/validate/consumer scripts passed (`11` `.nupkg` artifacts built on the `McpCli 5.0.2` / `Commons 3.0.4` cohort at `0.0.0-g12-verify`; `ClientConsumer` 41 routes / 41 schemas / 28 adapters and `PortalConsumer` `0/0`; `/tmp` cleaned), while `ContractsPackageTests` verified `Hexalith.McpCli.Abstractions` in the fresh-pack `.nuspec`. Note: running `pack-release-packages.py` (`--no-build`) immediately after `-p:HexalithSourceMappingMode=package` fails `validate-nuget-packages.py` (`Commons 3.0.5` vs `3.0.4`) unless the library projects are built on the default cohort first.
- Zero submodules, retained Story 8.8 local files (`22/22` byte-identical), or `tests/story-8-8-2026-12-01-761655e8/` files were modified. `8-8`/`8-7` remain `blocked`, `DW-98` remains `open`, `epic-8` remains `done`.

## Spec Change Log

## Review Triage Log

| ID | Layer | Location | Verdict | Route | Evidence |
| --- | --- | --- | --- | --- | --- |
| VG-1 | verification-gap | `scripts/validate-nuget-packages.py:367-372`, `scripts/validate-consumer-package-references.py:500-513` | `medium` | `defer` | Pre-verified: G12 scripts check `Commons`/`EventStore`/`FrontComposer`/`Tenants` but never resolve `HexalithMcpCliVersion` or assert `Hexalith.McpCli.Abstractions` in `--no-build` `.nupkg`/assets; pre-existing omission outside Option A pin alignment (`ContractsPackageTests` covers fresh pack). |
| VG-2 | verification-gap | `tests/Hexalith.Parties.Tests/FitnessTests/PackageCatalogFallbackTests.cs:18` | `low` | `reject` | Verified: `Fallback` tuple element is unused across lines `14-18`; edit matched approved spec verbatim, `5.0.2` fallback is tested by `AspireRuntimePreparationTests.cs:720,765` and `StandaloneSolutionTests.cs:169-244`, and editing this spec is rejected per review rules. |
| BH-1 | blind-hunter | `tests/Hexalith.Parties.Tests/FitnessTests/PackageCatalogFallbackTests.cs:18` | `low` | `reject` | Same root cause as VG-2: pre-existing unused tuple element across lines `14-18`; adding a new all-catalogs-absent test adds out-of-scope complexity while actual `5.0.2` fallback is covered by `Ci.Tests`. |
| BH-2 | blind-hunter | `tests/Hexalith.Parties.Ci.Tests/StandaloneSolutionTests.cs:248-327` | `medium` | `patch` | Verified: `CallerOverrideAndAlternateCatalogWinOverDefaultMcpCliPin` lacks non-collision assertions against the evaluated default (`5.0.2`) and omits `_PartiesRuntimeBuildProperties` and `HexalithSourceMappingMode=package` override checks. |
| BH-3 | blind-hunter | `tests/Hexalith.Parties.Ci.Tests/AspireRuntimePreparationTests.cs:743` | `low` | `patch` | Verified: `DefaultToolCatalogEmptyConditionKeepsSignedOwnerVersions` claims a "newer" mock catalog but uses `5.0.1` (`< 5.0.2`); trivial 1-char update to `5.0.3`. |
| BH-4 | blind-hunter | `8-8-*.md`, `sprint-status.yaml`, `story-8-3-*.md`, `deferred-work.md`, `test-summary.md` | `medium` | `patch` | Verified: receipts overstate G12 scripts as validating `McpCli 5.0.2` directly when only `ContractsPackageTests` inspects `Hexalith.McpCli.Abstractions`; narrow receipt wording (spec-edit portion rejected per review rules). |
| BH-5 | blind-hunter | `_bmad-output/implementation-artifacts/tests/test-summary.md:3148-3162` | `medium` | `patch` | Verified: `test-summary.md` omits the exact default-cohort build command used before default-cohort test runs and `--no-build` G12 packing; add reproducible command (spec-edit portion rejected per review rules). |
| BH-6 | blind-hunter | `spec-8-8-client-mcp-apphost-build-and-deploy-cleanup-3.md:57,83` | `low` | `reject` | Rejected per review rules: fix is solely to edit this build's spec. |
| BH-7 | blind-hunter | `_bmad-output/implementation-artifacts/8-8-client-mcp-apphost-build-and-deploy-cleanup.md:11-35` | `medium` | `patch` | Verified: YAML frontmatter still records `761655e8` and pre-sync SHAs for all 8 updated submodules, contradicting the `3ec2ac29` revalidation body below. |
| BH-8 | blind-hunter | `_bmad-output/implementation-artifacts/8-8-client-mcp-apphost-build-and-deploy-cleanup.md:426,537` | `low` | `patch` | Verified: `spec-8-8-...-3.md` is listed under `Modified` instead of `Created` and omitted from `### References`; trivial doc fix. |
| BH-9 | blind-hunter | `_bmad-output/implementation-artifacts/story-8-3-platform-api-prerequisite-matrix.md:1952-1960` | `medium` | `patch` | Verified: `Builds shared props/targets` and sibling 8.8 matrix rows stop at `761655e8`/`post-cdd7691f` without reflecting `Builds a22f775d` or the new `Memories 782660b4` `CS0103` default-mode breakage; append concise `3ec2ac29` cross-references. |
| BH-10 | blind-hunter | `_bmad-output/implementation-artifacts/deferred-work.md` | `medium` | `defer` | Verified: upstream `Memories 782660b4` `CS0103` default-build blocker has no dedicated structured tracking item outside comments/DW-98; record as a deferred-work entry. |
| BH-11 | blind-hunter | `8-8-*.md:78`, `story-8-3-*.md:1881`, `test-summary.md:3151` | `low` | `patch` | Verified: verbatim error lines embed `/home/administrator/projects/hexalith/parties/references/Hexalith.Memories/...`; normalize to repo-relative `references/Hexalith.Memories/...` (spec-edit portion rejected per review rules). |
| BH-12 | blind-hunter | `.gitattributes` / `_bmad-output/implementation-artifacts/sprint-status.yaml` | `low` | `defer` | Verified: pre-existing `.gitattributes` omission causes plain `git diff --check` (without `-c core.whitespace=...,cr-at-eol`) to flag CRLF lines in `sprint-status.yaml`; pre-existing config gap not introduced by this story. |

## Verification

**Commands:**
- `dotnet build Hexalith.Parties.Standalone.slnx --configuration Release -p:UseHexalithProjectReferences=false -p:UseNuGetDeps=true -p:HexalithSourceMappingMode=package -m:1` -- expected: exit 0, 0/0.
- `dotnet build Hexalith.Parties.Standalone.slnx --configuration Release -p:UseHexalithProjectReferences=false -p:UseNuGetDeps=true -m:1` -- expected: passes `Tenants` guard; stops only at `Memories.Server` `CS0103`.
- Direct xUnit v3 Release runs: `Ci.Tests` (3 targeted classes), `Contracts`, `Mcp`, `Client`, `Server`, `AdminPortal`, `Authentication`, `Aspire`, `Parties.Tests` (catalog/version classes) -- expected: 0 failures.
- `python3 scripts/pack-release-packages.py /tmp/parties-g12-pack 0.0.0-g12-verify && python3 scripts/validate-nuget-packages.py /tmp/parties-g12-pack && python3 scripts/validate-consumer-package-references.py /tmp/parties-g12-pack --work-directory /tmp/parties-g12-consumer` (clean `/tmp` after) -- expected: exit 0.
- `bash scripts/check-no-warning-override.sh && git -c core.whitespace=blank-at-eol,blank-at-eof,space-before-tab,cr-at-eol diff --check` -- expected: exit 0.
