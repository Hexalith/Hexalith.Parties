---
title: '8.8 Post-sync cohort alignment and revalidation (3ec2ac29)'
type: 'bugfix'
created: '2026-12-01'
status: 'in-progress'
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
- [ ] `Directory.Packages.props` -- bump `:27` `HexalithMcpCliVersion` `5.0.0 -> 5.0.2` -- aligns default cohort with `Tenants` (`e45bffcc`) and `Builds` (`a22f775d`).
- [ ] `tests/Hexalith.Parties.Ci.Tests/{StandaloneSolutionTests.cs,AspireRuntimePreparationTests.cs}` & `tests/Hexalith.Parties.Tests/FitnessTests/PackageCatalogFallbackTests.cs` -- update `:279` -> `"90.5.1"` and `:720,:765,:18` -> `"5.0.2"` -- restores regression coverage without sentinel collision.
- [ ] Validation -- run package-mode `Standalone.slnx` Release build (`0/0`), confirm default `RuntimeArtifacts` passes `Tenants` and stops only at `Memories` `CS0103`, run direct xUnit v3 Release suites (`Ci.Tests` 3 targeted classes, `Contracts`, `Mcp`, `Client`, `Server`, `AdminPortal`, `Authentication`, `Aspire`, `Parties.Tests` catalog/version classes), G12 pack/validate scripts in `/tmp` (clean up), and warning/CRLF checks.
- [ ] Tracking ledgers (`8-8-*.md`, `sprint-status.yaml`, `story-8-3-*.md`, `deferred-work.md`, `tests/test-summary.md`) -- record `3ec2ac29` revalidation, `5.0.2` pin, and `Memories` `CS0103` blocker; keep `8-8`/`8-7` `blocked`, `DW-98` `open`, `epic-8` `done`.

**Acceptance Criteria:**
- Given `3ec2ac29` + `Directory.Packages.props:27` `5.0.2`, when package-mode `Standalone.slnx` Release build runs, then it exits `0` (`0/0`) with `HexalithMcpCliVersion=5.0.2`.
- Given the 11 packed Release `.nupkg` files in `/tmp`, when `validate-nuget-packages.py` and `validate-consumer-package-references.py` run, then both exit `0` on `McpCli 5.0.2`.
- Given all targeted Release suites, `scripts/check-no-warning-override.sh`, and CRLF `git diff --check` run, then all exit `0`, zero submodules or retained Story 8.8 files change, and ledgers record the `Memories` `782660b4` `CS0103` blocker.

## Implementation Notes

## Spec Change Log

## Review Triage Log

## Verification

**Commands:**
- `dotnet build Hexalith.Parties.Standalone.slnx --configuration Release -p:UseHexalithProjectReferences=false -p:UseNuGetDeps=true -p:HexalithSourceMappingMode=package -m:1` -- expected: exit 0, 0/0.
- `dotnet build Hexalith.Parties.Standalone.slnx --configuration Release -p:UseHexalithProjectReferences=false -p:UseNuGetDeps=true -m:1` -- expected: passes `Tenants` guard; stops only at `Memories.Server` `CS0103`.
- Direct xUnit v3 Release runs: `Ci.Tests` (3 targeted classes), `Contracts`, `Mcp`, `Client`, `Server`, `AdminPortal`, `Authentication`, `Aspire`, `Parties.Tests` (catalog/version classes) -- expected: 0 failures.
- `python3 scripts/pack-release-packages.py /tmp/parties-g12-pack 0.0.0-g12-verify && python3 scripts/validate-nuget-packages.py /tmp/parties-g12-pack && python3 scripts/validate-consumer-package-references.py /tmp/parties-g12-pack --work-directory /tmp/parties-g12-consumer` (clean `/tmp` after) -- expected: exit 0.
- `bash scripts/check-no-warning-override.sh && git -c core.whitespace=blank-at-eol,blank-at-eof,space-before-tab,cr-at-eol diff --check` -- expected: exit 0.
