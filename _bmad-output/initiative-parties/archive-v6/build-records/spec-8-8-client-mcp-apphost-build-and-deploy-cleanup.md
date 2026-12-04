---
title: '8.8 Client, MCP, AppHost, build, and runtime-boundary cleanup'
type: 'refactor'
created: '2026-07-07T00:00:00+02:00'
planned: '2026-12-01'
status: 'done'
route: 'dispatch'
review_loop_iteration: 0
baseline_commit: '761655e80c89334f97defccf92e5a9ea40c63d9b'
story_key: '8-8-client-mcp-apphost-build-and-deploy-cleanup'
context:
  - '{project-root}/_bmad-output/implementation-artifacts/epic-8-context.md'
  - '{project-root}/_bmad-output/implementation-artifacts/8-8-client-mcp-apphost-build-and-deploy-cleanup.md'
  - '{project-root}/_bmad-output/implementation-artifacts/story-8-3-platform-api-prerequisite-matrix.md'
warnings:
  - blocked-prerequisite
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Shared runtime plumbing remains in Parties pending owner delivery and parity.

**Approach:** Adopt proven owner surfaces per slice, retaining compatibility and exercised rollback. Parties owns workloads, CI and immutable images; an approved platform AppHost owns integrated local topology; external operations owns deployment. G12 publication remains resolved.

## Boundaries & Constraints

**Always:** Apply the current spine, matrix and detailed implementation packet, reconciled by the readiness report. Production migration requires Story 8.7 closure or approved resequencing, plus named approvals, exact consumed identities, public/package inventory, producer/consumer parity and exercised rollback per gate. Refresh available Commons HTTP/Builds rows before consumption. Retain G1/G2 pending an explicit adoption/deferral disposition.

Preserve public Client/Contracts/RCL shapes, self-scope, domain behavior, freshness, error bounds, secret safety and the current deny-default/EventStore-only ACL tuples. Preserve the five existing MCP operations and soft-delete behavior until approved McpCli replacement/withdrawal; no get_party_name_at. Follow approved McpCli ownership rather than extending obsolete proprietary MCP plumbing. Keep .slnx, CPM and warning gates.

**Never:** Edit producer repositories/gitlinks or package versions under this consumer spec; migrate projection/query, crypto or G4 UI; add production manifests; trust tool/header identity; pass inbound MCP tokens/API keys downstream; disclose credentials, raw identity or downstream health/error details; delete unproven rollback paths. AppHost retirement also requires dependent deferrals to pass or be re-approved against its successor.

## I/O & Edge-Case Matrix

| Scenario | Required behavior | Failure outcome |
| --- | --- | --- |
| Client command/query | Compatible envelopes, paging, six freshness states including 200/304, route-ID authority and customizers | Bounded typed errors; fail closed |
| MCP outbound identity | Server-authoritative context, approved credential provider, single CR/LF-free replace-not-append headers; mandatory authorization gates | Missing/ambiguous context or credentials prevents downstream calls; no secrets |
| Admin link | Absolute HTTP/HTTPS base without user-info; preserve path/query; encode once | Blank/unsafe configuration returns typed unavailable |
| Named health probe | Timeout/cancellation/byte/depth bounds; Available/LocalOnly/Degraded mapping | Missing/wrong-type/malformed/oversized/disabled/non-success fails safely; cancellation propagates |
| Topology handoff | Healthy EventStore/Parties/Tenants; approved MCP/UI, optional-resource and Docker/Kubernetes/ACA map | Keep Parties AppHost until security/publish/continuity/rollback proof passes |

**Accepted decisions — 2026-10-08:** `do recommended` keeps 8.8 consumer-only with separate owner prerequisite planning. Require predecessor key-ring/cursor/payload compatibility, restart and switch-back proof; preserve identities/purposes/formats until 8.7 proves replacements. No invalidation is selected. Record the shared 8.7/8.8 continuity decision through I20 before activation; delivery/parity/release approval remains separate.

**Accepted decision — 2026-12-01 (Option A):** Revalidate Story 8.8 on the `2026-12-01` cohort (`761655e8`, `EventStore 5.8.0`/`72f56708a`, clean root submodules) and keep Story 8.8 `blocked`, `DW-98` `open`, and `epic-8` `done`. Run a reproducible structural/provenance audit and standalone package-mode Release retained test suites strictly credited to pinned packages, then record dated closed-gate receipts with zero edits to production code, package pins, build config, or submodule gitlinks.

</frozen-after-approval>

## Code Map

- `Directory.Packages.props:22-65`, `Directory.Build.{props,targets}`, `.config/dotnet-tools.json` -- `net11.0`/SDK `11.0.100`, Aspire `17.0.0`, `hexalith-module 6.9.1`; pins `EventStore 5.8.0`, `Commons 3.0.4`, `Tenants 8.1.1`, `FrontComposer 6.2.0`, `Memories 4.1.4`. Builds `6d560cb3` (`v6.12.2`) lacks local root probing, cohort `DefineConstants`, `Microsoft.Gen.Logging` removal, and full provenance checks.
- `_bmad-output/implementation-artifacts/story-8-3-platform-api-prerequisite-matrix.md:1833-1957` & `deferred-work.md:815-824` -- 8.8 last rechecked `2026-11-27` (`5.6.0`, `DW-98` open); G5 revalidated `needs-additive-api` `2026-12-01` (`72f56708a`/`5.8.0`, 8.7 `blocked`); G1/G2, G6, G7/G9, G8, G11 still `needs-additive-api`; I20 entries `Pending`.
- `_bmad-output/implementation-artifacts/tests/story-8-7-g5-2026-12-01-72f56708/audit.py` -- reference audit pattern (use `.gitmodules` discovery, anchored YAML checks, read-only default with `--write`, CRLF, no `.strip()` on porcelain status, `stderr=subprocess.PIPE`).
- `src/Hexalith.Parties.Client/{HttpPartiesCommandClient,HttpPartiesQueryClient,Extensions/PartiesClientServiceCollectionExtensions}.cs` -- `EventStore.Client 5.8.0` lacks `requestCustomizer`/redaction; `Commons.Http 3.0.4/3.0.5` `BoundedProblemDetailsReader` uses unbounded `JsonDocument.ParseAsync` and `HttpCorrelation` uses `Guid.TryParse`.
- `src/Hexalith.Parties.Mcp/{Program,McpContextForwardingHandler,Tools/PartiesMcpTools}.cs` -- `Hexalith.McpCli` `4dea2534` (`v5.0.1`) enrolls `Parties.Contracts` (7 ops) but keeps PS05 `retirement-blocked` (`docs/release/migration-status.md:37-41`, SM-3 `2027-02-05`); no G11-A handler.
- `src/Hexalith.Parties.AdminPortal/Services/{AdminPortalEventStoreAdminLinks,PartiesAdminPortalApiClient}.cs` -- G11-B/C absent in `FrontComposer` (`b75bcdf5`, `v6.4.0`) and `Platform` (`e1be7961`, `v2.15.0`).
- `src/Hexalith.Parties.Authentication/PartiesClaimsTransformation.cs` -- G7/G9 unclosed (no `EventStore.Authentication` pkg, internal `TenantClaimType`, no `AggregateIdentity.IsValid(string)` or `UniqueIdHelper.IsValidUlid(string)`).
- `src/Hexalith.Parties.AppHost/Program.cs` -- G8-A `WithEventStoreJwtAuthentication` in `5.8.0` emits `Authentication__JwtBearer__ValidAudiences__0` vs Parties' `TokenValidationParameters__ValidAudiences__0`; G8-C unclosed (`FrontComposer.AppHost`/`Platform` omit `parties-mcp`, standalone `parties-ui`, `accesscontrol.parties.yaml`, `PUBLISH_TARGET`).
- `src/Hexalith.Parties/{Program,HealthChecks/PartiesHealthCheckExtensions,Middleware/DegradedResponseMiddleware}.cs` -- G1/G2 unclosed (EventStore `5.8.0` lacks sidecar/pubsub checks in `DomainService` and degraded GET middleware).

## Tasks & Acceptance

**Execution:**
- [x] `_bmad-output/implementation-artifacts/tests/story-8-8-2026-12-01-761655e8/audit.py` -- author read-only-by-default (`--write` to emit `audit.json`) provenance/structural audit covering all 11 `.gitmodules` pins, zero nested submodules, evaluated cohort pins, all 8.8 upstream gap assertions (G1/G2, G6, G7/G9, G8-A/B/C, G11-A/B/C, PS05 `retirement-blocked`, Commons HTTP, Builds, G5/8.7 blocked), retained local files, and unchanged `src/`/`Directory.*`/`.config/dotnet-tools.json`; run `--write` then bare read-only check -- reproducible, tamper-checked evidence.
- [x] `_bmad-output/implementation-artifacts/tests/story-8-8-2026-12-01-761655e8/` -- run Release package-mode build (`Hexalith.Parties.Standalone.slnx`), capture evaluated MSBuild cohort properties (`msbuild-release.properties.json`), and run direct xUnit v3 Release suites (`Server`, `Mcp`, `Aspire`, `Client`, `Authentication`, `AdminPortal`, `Tests -namespace Hexalith.Parties.Tests.HealthChecks -failSkips`) with `-nocolor`, XML + text outputs, and `README.md` -- prove retained runtime boundaries green on pinned packages (`EventStore 5.8.0`).
- [x] `_bmad-output/implementation-artifacts/{8-8-client-mcp-apphost-build-and-deploy-cleanup.md,story-8-3-platform-api-prerequisite-matrix.md,deferred-work.md,sprint-status.yaml,tests/test-summary.md}` -- add `2026-12-01` closed-gate receipts (including `8-8` Dev Agent Record/File List), keeping `8-8: blocked`, `DW-98: open`, `epic-8: done`, and CRLF line endings -- keep all tracking artifacts synchronized.
- [x] `_bmad-output/implementation-artifacts/tests/story-8-8-2026-12-01-761655e8/git-diff-check.txt` -- run `bash scripts/check-no-warning-override.sh` and `git -c core.whitespace=blank-at-eol,blank-at-eof,space-before-tab,cr-at-eol diff --check` and capture verbatim output -- confirm hygiene and zero unintended edits.

**Acceptance Criteria:**
- Given `761655e8` (`EventStore 5.8.0`/`72f56708a`) and all 11 clean root submodules, when `audit.py` runs (bare and `--write`), then it exits 0, confirms zero nested submodules, verifies every blocked 8.8 gate and retained file, and asserts zero modifications to `src/`, `Directory.*`, `.config/dotnet-tools.json`, or submodule gitlinks.
- Given standalone package-mode Release build and direct xUnit v3 runs on pinned packages, when the 7 retained test suites run, then all pass with 0 failures and 0 skipped required checks, strictly credited to pinned package versions (never crediting unrun replacement or switch-back parity).
- Given all tracking receipts are updated, when inspected, then `8-8` stays `blocked`, `DW-98` stays `open`, `epic-8` stays `done`, CRLF/whitespace checks pass, and every claim matches captured command output.

## Implementation Notes

- Authored and ran `_bmad-output/implementation-artifacts/tests/story-8-8-2026-12-01-761655e8/audit.py` (`--write` emits deterministic CRLF `audit.json` without volatile working-tree fields; bare read-only run loads and compares on-disk `audit.json`, exiting `0`). Verified all 11 `.gitmodules` pins match `HEAD` with clean checkouts, zero nested submodules (`--recursive` + all nested `.gitmodules` paths), evaluated MSBuild cohort properties (`msbuild-release.properties.json` and `msbuild-release-package-mode.properties.json`), CLI `6.9.1`, `net11.0`/SDK `11.0.100`, all 9 `Pending;` I20 rows, every open 8.8 upstream gap (G1/G2, G5/8.7 including `AzureKeyVault`/`release-packages.json`/owner `sprint-status.yaml`, G6, Commons HTTP unbounded `ReadAsStreamAsync`->`JsonDocument.ParseAsync` + `Guid.TryParse`, G7/G9, G8-A/B/C, G11-A/B/C across FrontComposer/Platform/Commons.Http, scoped PS05 `retirement-blocked` SM-3 `2027-02-05`, Builds parity deltas across `Hexalith.Build.props`, `Props/Directory.Packages.props`, `Props/ContainerProvenance.targets`, and `Props/Logging.Build.targets`), all 22 retained local files byte-identical to `761655e8`, and clean working tree plus zero diff since `761655e8` across all 12 protected paths (`src`, `tests`, `scripts`, `.slnx`, `.gitmodules`, `Directory.*`, `.config/dotnet-tools.json`, `global.json`).
- Captured evaluated MSBuild properties (`msbuild-release.properties.json` and `msbuild-release-package-mode.properties.json`) and verbatim Release build outputs: default `Standalone.slnx` fails during restore in `tests/Hexalith.Parties.RuntimeArtifacts/Hexalith.Parties.RuntimeArtifacts.csproj:8` (`'$(HexalithSourceMappingMode)' != 'package'`) -> `references/Hexalith.Tenants/Directory.Build.targets(53,5)` because `Builds` defaults `HexalithMcpCliVersion=5.0.1` while `Tenants` requires `5.0.0` (`build-standalone-release.txt`); passing `-p:HexalithSourceMappingMode=package` builds the full `Standalone.slnx` cleanly (`0` warnings, `0` errors, evaluating `HexalithCommonsVersion=3.0.5` vs `3.0.4` default; `build-standalone-package-mode-release.txt`). On the exact default cohort (`Commons 3.0.4`), all 7 retained test projects plus `src/Hexalith.Parties.AppHost` built cleanly (`0` warnings, `0` errors; `build-projects-release.txt`) and all 7 direct xUnit v3 Release suites passed (`1,263/1,263` total, `0` failed, `0` skipped, `-nocolor`, XML + text, credited strictly to pinned packages; expected test-host warnings in `HealthChecks.txt` triaged in `README.md`).
- Recorded synchronized `2026-12-01` closed-gate receipts across `8-8-client-mcp-apphost-build-and-deploy-cleanup.md` (with expanded concrete File List), `story-8-3-platform-api-prerequisite-matrix.md`, `deferred-work.md`, `sprint-status.yaml`, `tests/test-summary.md`, and `tests/story-8-8-2026-12-01-761655e8/README.md`, keeping `8-8: blocked`, `DW-98: open`, and `epic-8: done`, with accurate per-file EOL preservation (CRLF on new receipt files and existing CRLF tracking files; LF preserved on pre-existing LF-only `8-8` and `deferred-work.md`). Verified `scripts/check-no-warning-override.sh`, CRLF-aware `git diff --check`, untracked receipt whitespace/trailing-newline checks, and Story 8.7 `audit.py` all exit `0` (captured in `git-diff-check.txt`).

## Spec Change Log

## Review Triage Log

| ID | Layer | Location | Verdict | Route | Evidence |
| --- | --- | --- | --- | --- | --- |
| VG-1 | verification-gap | `tests/story-8-8-2026-12-01-761655e8/audit.py:360-368` & receipts | `medium` | `patch` | Pre-verified: `audit.py` only inspects `Hexalith.Build.props`, missing `Props/ContainerProvenance.targets` (`ValidateContainerProvenanceCreated`/`RebindContainerProvenanceLabels`) and `Props/Logging.Build.targets` (handles `Microsoft.Gen.Logging` in opposite direction); receipts overstate total absence in Builds. |
| VG-2 | verification-gap | `tests/story-8-8-2026-12-01-761655e8/audit.py:285-293` | `medium` | `patch` | Pre-verified: `assert "JsonDocument.ParseAsync(" in bounded_reader` cannot distinguish bounded from unbounded parsing; tighten to assert raw `response.Content.ReadAsStreamAsync(` passed to `JsonDocument.ParseAsync(` without `JsonDocumentOptions`/`MaxDepth`. |
| VG-3 | verification-gap | `spec-8-8-client-mcp-apphost-build-and-deploy-cleanup.md:90` | `low` | `reject` | Fix is solely to edit this build's spec (rejected per review rules); also resolved empirically once `-p:HexalithSourceMappingMode=package` Standalone.slnx build proof is recorded under BH-5. |
| BH-1 | blind-hunter | `tests/story-8-8-2026-12-01-761655e8/audit.py:360-368` & receipts | `medium` | `patch` | Same root cause as VG-1: check `Props/ContainerProvenance.targets`, `Props/Logging.Build.targets`, and `Props/Directory.Packages.props` for the real parity deltas and align receipt prose. |
| BH-2 | blind-hunter | `spec-8-8-client-mcp-apphost-build-and-deploy-cleanup.md` | `low` | `reject` | Fix is solely to edit this build's spec (rejected per review rules); `<frozen-after-approval>` preserved the 2026-10-08 intent verbatim and recorded the user's explicit 2026-12-01 Option A decision. |
| BH-3 | blind-hunter | `spec-8-8-client-mcp-apphost-build-and-deploy-cleanup.md:90` | `low` | `reject` | Same as VG-3; fix is solely to edit this build's spec (rejected per review rules). |
| BH-4 | blind-hunter | `tests/story-8-8-2026-12-01-761655e8/build-projects-release.txt` | `medium` | `patch` | Verified: `src/Hexalith.Parties.AppHost/Hexalith.Parties.AppHost.csproj` was not built by the 7 test projects; verified it builds cleanly (`0` warnings/`0` errors) directly and via `-p:HexalithSourceMappingMode=package` `Standalone.slnx`. Capture `AppHost` and package-mode solution build receipts. |
| BH-5 | blind-hunter | `tests/story-8-8-2026-12-01-761655e8/build-standalone-release.txt` & receipts | `medium` | `patch` | Verified: `Hexalith.Parties.RuntimeArtifacts.csproj:8` gates source edges on `'$(HexalithSourceMappingMode)' != 'package'`, and running `Standalone.slnx` with `-p:HexalithSourceMappingMode=package` exits `0` (`0` warnings/`0` errors). Record both default-mode failure cause and `-p:HexalithSourceMappingMode=package` build + evaluated MSBuild properties. |
| BH-6 | blind-hunter | `tests/story-8-8-2026-12-01-761655e8/audit.py:471-475` & `audit.json` | `medium` | `patch` | Verified: bare `audit.py` never compares against on-disk `audit.json`, and `audit.json` embeds mutable `working_tree_status`/`parties_commit` without verifying deterministic facts. Have bare mode verify deterministic payload fields against on-disk `audit.json` and fail on tampering/drift. |
| BH-7 | blind-hunter | `tests/story-8-8-2026-12-01-761655e8/audit.py:76-84` | `low` | `patch` | Verified: `protected_paths` omits `tests`, `scripts`, `Hexalith.Parties.slnx`, `Hexalith.Parties.Standalone.slnx`, and `.gitmodules`; trivial list addition. |
| BH-8 | blind-hunter | `tests/story-8-8-2026-12-01-761655e8/audit.py` | `medium` | `patch` | Verified: validate `msbuild-release.properties.json` (and empty `*FromSource`), add `AzureKeyVault.csproj` + `tools/release-packages.json` + EventStore `sprint-status.yaml` to G5 check, add `Hexalith.Commons.Http` to G11-B/C check, scope `PS05` `2027-02-05` check, scan nested `.gitmodules` + `--recursive`, and bound `### I20 approval table` cleanly. |
| BH-9 | blind-hunter | `tests/story-8-8-2026-12-01-761655e8/git-diff-check.txt` & receipts | `medium` | `patch` | Verified: `git diff --check` skipped untracked receipt files, `8-8`/`deferred-work.md` are LF-only, `test-summary.md` is mixed, and `.xml` files lack trailing newlines. Run whitespace check covering new files (e.g., via `audit.py` / python check without mutating git index) and state exact per-file EOL facts accurately. |
| BH-10 | blind-hunter | `tests/story-8-8-2026-12-01-761655e8/dotnet/*.xml` | `low` | `reject` | Repo already commits raw xUnit `-result-xml` receipts under `_bmad-output/implementation-artifacts/tests/` and approved Task 2 explicitly requires XML + text outputs; rejecting avoids contradicting Task 2 or adding unnecessary `.gitattributes` churn. |
| BH-11 | blind-hunter | `tests/story-8-8-2026-12-01-761655e8/{README.md,git-diff-check.txt}` | `low` | `patch` | Verified: Story 8.7 `audit.py` exit 0 was claimed in Implementation Notes without a captured command receipt; capture it in `git-diff-check.txt` and `README.md`. |
| BH-12 | blind-hunter | `tests/story-8-8-2026-12-01-761655e8/README.md:66-108` | `low` | `patch` | Verified: `## Reproducible Commands` omits output redirection matching the captured receipt files; add explicit redirects/commands. |
| BH-13 | blind-hunter | `8-8-client-mcp-apphost-build-and-deploy-cleanup.md:449-460` | `low` | `patch` | Verified: File List uses shell brace syntax (`{xml,txt}`) instead of literal paths; expand to concrete paths. |
| BH-14 | blind-hunter | `tests/story-8-8-2026-12-01-761655e8/README.md` | `low` | `patch` | Verified: `Hexalith.Parties.Tests.HealthChecks.txt` logs `EventId: 1662199085` / `5531` test-host warnings; add brief triage note in `README.md` / `test-summary.md` distinguishing expected test-host diagnostics from passing assertions. |
| EC-1 | edge-case-hunter | `tests/story-8-8-2026-12-01-761655e8/audit.py:375-379` | `low` | `patch` | Verified: `find(".//IsPackable").text` raises `AttributeError` if element removed; direct 1-line fix using `first_prop(...) == "false"`. |
| EC-2 | edge-case-hunter | `tests/story-8-8-2026-12-01-761655e8/audit.py:360-368` | `medium` | `patch` | Same root cause as VG-1 / BH-1. |
| EC-3 | edge-case-hunter | `tests/story-8-8-2026-12-01-761655e8/audit.py:402-410` | `low` | `patch` | Verified: checking `git diff --name-only baseline_commit -- *protected_paths` in addition to `git status --porcelain` catches committed edits after baseline; direct 1-line addition. |
| EC-4 | edge-case-hunter | `tests/story-8-8-2026-12-01-761655e8/audit.py:422-425` | `low` | `patch` | Verified: `(?=^### DW-|\Z)` could bleed into non-DW headings; direct 1-line regex tightening `(?=^#{2,3}\s|\Z)`. |
| EC-5 | edge-case-hunter | `tests/story-8-8-2026-12-01-761655e8/audit.py:153-166` | `low` | `reject` | `.gitmodules` has 11 unique submodule names with clean checkouts; merge-conflict stage guards protect undemonstrated state and are unlikely in everyday use. |
| EC-6 | edge-case-hunter | `tests/story-8-8-2026-12-01-761655e8/audit.py:127-140` | `low` | `patch` | Same root cause as BH-8: bound `### I20 approval table` at next heading and replace opaque `StopIteration` with explicit assertion. |
| EC-7 | edge-case-hunter | `tests/story-8-8-2026-12-01-761655e8/audit.py:95-113` | `medium` | `patch` | Same root cause as BH-8 / EC-11: validate evaluated `msbuild-release.properties.json` and check last unconditional `PropertyGroup` value. |
| EC-8 | edge-case-hunter | `tests/story-8-8-2026-12-01-761655e8/audit.py:259-268` | `medium` | `patch` | Verified at `story-8-3:1992-1995`: 4 additional `Pending;` I20 rows (`I17`, `I18`, `I19`, `§2`) exist and should be asserted in `audit.py`. |
| EC-9 | edge-case-hunter | `tests/story-8-8-2026-12-01-761655e8/audit.py:187-204` | `low` | `patch` | Same root cause as BH-8: pass `--recursive` to `submodule status` and check all nested `.gitmodules` paths inside each submodule. |
| EC-10 | edge-case-hunter | `spec-8-8-client-mcp-apphost-build-and-deploy-cleanup.md` | `low` | `reject` | Fix is solely to edit this build's spec (rejected per review rules); `<frozen-after-approval>` retains the exact consumption gates. |
| EC-11 | edge-case-hunter | `tests/story-8-8-2026-12-01-761655e8/audit.py:221-232` | `medium` | `patch` | Same root cause as BH-8 / EC-7: validate `msbuild-release.properties.json` and empty `*FromSource` inside `audit.py`. |
| EC-12 | edge-case-hunter | `tests/story-8-8-2026-12-01-761655e8/audit.py:471-475` | `medium` | `patch` | Same root cause as BH-6: have bare `audit.py` compare deterministic payload fields against on-disk `audit.json`. |
| EC-13 | edge-case-hunter | `8-8-client-mcp-apphost-build-and-deploy-cleanup.md:65` | `medium` | `patch` | Same root cause as VG-1 / BH-1 / EC-2. |
| EC-14 | edge-case-hunter | `spec-8-8-client-mcp-apphost-build-and-deploy-cleanup.md` | `low` | `reject` | Spec-edit portion rejected per review rules; empirical `Standalone.slnx` package-mode build proof addressed via BH-5. |

## Verification

**Commands:**
- `python3 _bmad-output/implementation-artifacts/tests/story-8-8-2026-12-01-761655e8/audit.py` -- expected: exit 0 without modifying tracked files.
- `dotnet build Hexalith.Parties.Standalone.slnx -c Release -p:UseHexalithProjectReferences=false -p:UseNuGetDeps=true -m:1` -- expected: 0 errors, 0 warnings.
- Direct xUnit v3 Release runs (`Server`, `Mcp`, `Aspire`, `Client`, `Authentication`, `AdminPortal`, `Tests -namespace Hexalith.Parties.Tests.HealthChecks -failSkips` with `-nocolor`) -- expected: 0 failures, 0 skips.
- `bash scripts/check-no-warning-override.sh && git -c core.whitespace=blank-at-eol,blank-at-eof,space-before-tab,cr-at-eol diff --check` -- expected: exit 0.
