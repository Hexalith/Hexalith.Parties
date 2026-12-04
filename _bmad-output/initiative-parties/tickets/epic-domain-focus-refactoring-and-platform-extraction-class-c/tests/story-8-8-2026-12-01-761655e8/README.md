# Story 8.8 runtime-boundary receipt — 2026-12-01 (`761655e8`)

Story 8.8 remains `blocked`, `DW-98` remains `open`, Story 8.7 remains `blocked`,
`DW-97` remains `open`, and `epic-8` remains `done`. This receipt records
provenance/structural prerequisite audits and retained local runtime-boundary
Release test suites on pinned packages only; it grants no slice adoption,
replacement parity, deployed topology, or rollback-deletion authority.

The committed Parties baseline is `761655e80c89334f97defccf92e5a9ea40c63d9b`.
All 11 root-declared `.gitmodules` submodules match their committed `HEAD`
gitlinks with clean checkouts and zero initialized or populated nested
submodules (`git submodule status --recursive` plus all nested `.gitmodules`
paths). Evaluated Release package-mode MSBuild properties (default
`HexalithSourceMappingMode` unset) select `TargetFramework=net11.0` (SDK
`11.0.100`), `HexalithEventStoreVersion=5.8.0`
(`HexalithCatalogEventStoreVersion=5.8.0`), `HexalithCommonsVersion=3.0.4`,
`HexalithTenantsVersion=8.1.1`, `HexalithFrontComposerVersion=6.2.0`,
`HexalithMemoriesVersion=4.1.4`, `HexalithMcpCliVersion=5.0.1`,
`HexalithAspireAppHostSdkVersion=17.0.0`, and empty `*FromSource` selectors
(`UseHexalithProjectReferences=false`, `UseNuGetDeps=true`); `.config/dotnet-tools.json`
pins `hexalith.builds.module.cli` `6.9.1` (`rollForward: false`).

All executable test runs below are credited **strictly to the pinned NuGet
packages** (`EventStore 5.8.0`, `Commons 3.0.4`, `Tenants 8.1.1`,
`FrontComposer 6.2.0`, `Memories 4.1.4`). They are **not** credited to the
checked-out root source gitlinks (e.g., `EventStore 72f56708a`, `Commons
15c616ed`, `FrontComposer b75bcdf5`, `Platform e1be7961`, `McpCli 4dea2534`),
and they do **not** establish shared-surface replacement, integrated publish, or
exercised switch-back parity.

## Broad-Gate Build & Builds Parity Observations

- **Default `Standalone.slnx` Release failure (`RuntimeArtifacts:8`):** Running
  `dotnet build Hexalith.Parties.Standalone.slnx -c Release -p:UseHexalithProjectReferences=false -p:UseNuGetDeps=true -m:1 --verbosity minimal`
  fails during restore in `references/Hexalith.Tenants/Directory.Build.targets(53,5)`
  because `tests/Hexalith.Parties.RuntimeArtifacts/Hexalith.Parties.RuntimeArtifacts.csproj:8`
  includes nonpackable source `ProjectReference`s (including
  `references/Hexalith.Tenants/src/Hexalith.Tenants/Hexalith.Tenants.csproj`)
  whenever `'$(HexalithSourceMappingMode)' != 'package'`. `references/Hexalith.Builds`
  (`6d560cb3`, `v6.12.2-3`) defaults `HexalithMcpCliVersion=5.0.1`, whereas
  `references/Hexalith.Tenants` (`a8a1c272`, `v8.1.2-1`) strictly rejects any
  `HexalithMcpCliVersion != 5.0.0` in package mode (`build-standalone-release.txt`).
- **Full `Standalone.slnx` under `-p:HexalithSourceMappingMode=package`:**
  Passing `-p:HexalithSourceMappingMode=package` omits the nonpackable
  `RuntimeArtifacts` source edges and builds the entire `Hexalith.Parties.Standalone.slnx`
  cleanly (`0` warnings, `0` errors; `build-standalone-package-mode-release.txt`).
  Evaluated properties (`msbuild-release-package-mode.properties.json`) show
  `HexalithCommonsVersion=3.0.5` (from Builds' default catalog) versus `3.0.4`
  under the default unset `HexalithSourceMappingMode`, with all other cohort
  pins unchanged (`EventStore 5.8.0`, `Tenants 8.1.1`, `FrontComposer 6.2.0`,
  `Memories 4.1.4`, `McpCli 5.0.1`, `Aspire 17.0.0`, empty `*FromSource`).
- **Focused per-project builds on exact default cohort (`Commons 3.0.4`):**
  All 7 retained test projects plus `src/Hexalith.Parties.AppHost/Hexalith.Parties.AppHost.csproj`
  built cleanly in Release package mode (`0` warnings, `0` errors;
  `build-projects-release.txt`), and all 7 retained xUnit v3 suites ran directly
  against those exact pinned-package builds.
- **`Hexalith.Builds` (`6d560cb3`, `v6.12.2-3`) parity deltas:**
  `Hexalith.Build.props` lacks local root probing (`Hexalith1BuildPackageProps`)
  and cohort `DefineConstants` (`HEXALITH_EVENTSTORE_CATALOG_API`) and neither
  `Hexalith.Build.props` nor `Props/Directory.Packages.props` imports
  `Props/ContainerProvenance.targets`. `Props/ContainerProvenance.targets`
  defines `ValidateContainerProvenanceCreated` and `RebindContainerProvenanceLabels`,
  but omits Parties' `ValidateContainerProvenanceInputs` SHA/SemVer/tag/HTTPS-URL
  rules. `Props/Logging.Build.targets` removes `Microsoft.Extensions.Logging.Generators`
  when `Microsoft.Gen.Logging` is present—the opposite of Parties'
  `Directory.Build.props`, which removes `Microsoft.Gen.Logging`.

## Test-Host Diagnostic Warning Triage (`HealthChecks.txt`)

`dotnet/Hexalith.Parties.Tests.HealthChecks.txt` passes `124/124` (`0` errors,
`0` failed, `0` skipped) and includes two expected in-memory `WebApplicationFactory`
test-host warning categories from `Hexalith.EventStore.DomainService`:
- `EventId: 1662199085` (156 lines, `DomainHandlerTelemetryDiagnostics`): notes
  Parties query handlers without `[EventStoreDomain]` for telemetry discovery
  during repeated test-host startups.
- `EventId: 5531` (12 lines, `EventStoreDomainServiceSecurityStartupValidator`):
  notes that the Development test host omits `APP_API_TOKEN` so unverified
  protected requests are denied fail-closed.

## Line-Ending Hygiene

New receipt `.py`, `.json`, `.md`, and `.txt` files under
`story-8-8-2026-12-01-761655e8/`, plus `story-8-3-platform-api-prerequisite-matrix.md`,
`sprint-status.yaml`, `spec-8-8-client-mcp-apphost-build-and-deploy-cleanup.md`,
and appended `test-summary.md` lines use CRLF; pre-existing LF-only tracking
files (`8-8-client-mcp-apphost-build-and-deploy-cleanup.md` and
`deferred-work.md`) preserve LF to avoid unrelated line churn; xUnit `.xml`
results are preserved verbatim as emitted.

## Check Summary

| Check | Result |
| --- | --- |
| `python3 _bmad-output/implementation-artifacts/tests/story-8-8-2026-12-01-761655e8/audit.py` (`--write` emits deterministic `audit.json`; bare run verifies on-disk `audit.json`) | Exit 0 (both `--write` and bare read-only run); verifies all 11 clean `.gitmodules` pins matching `HEAD`, zero nested submodules (`--recursive` + all nested `.gitmodules` paths), evaluated MSBuild properties (default & package-mode) & CLI `6.9.1`, all 9 `Pending;` I20 rows, all 8.8 upstream gaps (G1/G2, G5/8.7 including `AzureKeyVault`/`release-packages.json`/owner `sprint-status.yaml`, G6, Commons HTTP unbounded `ReadAsStreamAsync`->`JsonDocument.ParseAsync` + `Guid.TryParse`, G7/G9, G8-A/B/C, G11-A/B/C across FrontComposer/Platform/Commons.Http, scoped PS05 `retirement-blocked` SM-3 `2027-02-05`, Builds `ContainerProvenance.targets`/`Logging.Build.targets` parity deltas), all 22 retained local files byte-identical to `761655e8`, clean working tree & committed diff since `761655e8` across all 12 protected paths (`src`, `tests`, `scripts`, `.slnx`, `.gitmodules`, `Directory.*`, `.config/dotnet-tools.json`, `global.json`), and `8-8: blocked` / `DW-98: open` / `epic-8: done`. Output: `audit.json`. |
| `dotnet msbuild src/Hexalith.Parties/Hexalith.Parties.csproj -p:Configuration=Release -p:UseHexalithProjectReferences=false -p:UseNuGetDeps=true -getProperty:...` | Exit 0; `net11.0`, EventStore `5.8.0`, CatalogEventStore `5.8.0`, Commons `3.0.4`, Tenants `8.1.1`, FrontComposer `6.2.0`, Memories `4.1.4`, McpCli `5.0.1`, Aspire `17.0.0`; all `*FromSource` empty. Captured: `msbuild-release.properties.json`. |
| `dotnet msbuild src/Hexalith.Parties/Hexalith.Parties.csproj -p:Configuration=Release -p:UseHexalithProjectReferences=false -p:UseNuGetDeps=true -p:HexalithSourceMappingMode=package -getProperty:...` | Exit 0; same cohort except `HexalithCommonsVersion=3.0.5` (Builds catalog) vs `3.0.4` default; all `*FromSource` empty. Captured: `msbuild-release-package-mode.properties.json`. |
| `dotnet build Hexalith.Parties.Standalone.slnx -c Release -p:UseHexalithProjectReferences=false -p:UseNuGetDeps=true -m:1 --verbosity minimal` | Exit 1 (default-mode `RuntimeArtifacts:8` cohort blocker): `Hexalith.Parties.RuntimeArtifacts` compiles `references/Hexalith.Tenants/src/Hexalith.Tenants/Hexalith.Tenants.csproj` when `HexalithSourceMappingMode != 'package'`, rejecting Builds' default `HexalithMcpCliVersion=5.0.1` (`Tenants/Directory.Build.targets(53,5)` requires `5.0.0`). Captured verbatim: `build-standalone-release.txt`. |
| `dotnet build Hexalith.Parties.Standalone.slnx -c Release -p:UseHexalithProjectReferences=false -p:UseNuGetDeps=true -p:HexalithSourceMappingMode=package -m:1 --verbosity minimal` | Exit 0; full solution builds cleanly with `0` warnings, `0` errors (`HexalithCommonsVersion=3.0.5`). Captured verbatim: `build-standalone-package-mode-release.txt`. |
| Per-project Release package-mode builds (`Server`, `Mcp`, `Aspire`, `Client`, `Authentication`, `AdminPortal`, `Tests`, plus `src/Hexalith.Parties.AppHost`) with `-c Release -p:UseHexalithProjectReferences=false -p:UseNuGetDeps=true -m:1` | Exit 0 across all 8 projects; `0` warnings, `0` errors on exact default cohort (`Commons 3.0.4`). Captured: `build-projects-release.txt`. |
| `dotnet tests/Hexalith.Parties.Server.Tests/bin/Release/net11.0/Hexalith.Parties.Server.Tests.dll -nocolor -result-xml .../dotnet/Hexalith.Parties.Server.Tests.xml` | Exit 0; **315/315** passed, 0 failed, 0 skipped (credited strictly to pinned packages). Captured: `dotnet/Hexalith.Parties.Server.Tests.xml`, `dotnet/Hexalith.Parties.Server.Tests.txt`. |
| `dotnet tests/Hexalith.Parties.Mcp.Tests/bin/Release/net11.0/Hexalith.Parties.Mcp.Tests.dll -nocolor -result-xml .../dotnet/Hexalith.Parties.Mcp.Tests.xml` | Exit 0; **94/94** passed, 0 failed, 0 skipped (credited strictly to pinned packages). Captured: `dotnet/Hexalith.Parties.Mcp.Tests.xml`, `dotnet/Hexalith.Parties.Mcp.Tests.txt`. |
| `dotnet tests/Hexalith.Parties.Aspire.Tests/bin/Release/net11.0/Hexalith.Parties.Aspire.Tests.dll -nocolor -result-xml .../dotnet/Hexalith.Parties.Aspire.Tests.xml` | Exit 0; **9/9** passed, 0 failed, 0 skipped (credited strictly to pinned packages). Captured: `dotnet/Hexalith.Parties.Aspire.Tests.xml`, `dotnet/Hexalith.Parties.Aspire.Tests.txt`. |
| `dotnet tests/Hexalith.Parties.Client.Tests/bin/Release/net11.0/Hexalith.Parties.Client.Tests.dll -nocolor -result-xml .../dotnet/Hexalith.Parties.Client.Tests.xml` | Exit 0; **347/347** passed, 0 failed, 0 skipped (credited strictly to pinned packages). Captured: `dotnet/Hexalith.Parties.Client.Tests.xml`, `dotnet/Hexalith.Parties.Client.Tests.txt`. |
| `dotnet tests/Hexalith.Parties.Authentication.Tests/bin/Release/net11.0/Hexalith.Parties.Authentication.Tests.dll -nocolor -result-xml .../dotnet/Hexalith.Parties.Authentication.Tests.xml` | Exit 0; **12/12** passed, 0 failed, 0 skipped (credited strictly to pinned packages). Captured: `dotnet/Hexalith.Parties.Authentication.Tests.xml`, `dotnet/Hexalith.Parties.Authentication.Tests.txt`. |
| `dotnet tests/Hexalith.Parties.AdminPortal.Tests/bin/Release/net11.0/Hexalith.Parties.AdminPortal.Tests.dll -nocolor -result-xml .../dotnet/Hexalith.Parties.AdminPortal.Tests.xml` | Exit 0; **362/362** passed, 0 failed, 0 skipped (credited strictly to pinned packages). Captured: `dotnet/Hexalith.Parties.AdminPortal.Tests.xml`, `dotnet/Hexalith.Parties.AdminPortal.Tests.txt`. |
| `dotnet tests/Hexalith.Parties.Tests/bin/Release/net11.0/Hexalith.Parties.Tests.dll -namespace Hexalith.Parties.Tests.HealthChecks -failSkips -nocolor -result-xml .../dotnet/Hexalith.Parties.Tests.HealthChecks.xml` | Exit 0; **124/124** passed, 0 failed, 0 skipped (credited strictly to pinned packages; expected test-host warnings triaged above). Captured: `dotnet/Hexalith.Parties.Tests.HealthChecks.xml`, `dotnet/Hexalith.Parties.Tests.HealthChecks.txt`. |
| `python3 _bmad-output/implementation-artifacts/tests/story-8-7-g5-2026-12-01-72f56708/audit.py` | Exit 0 (no regression to Story 8.7 G5 receipt). Captured: `git-diff-check.txt`. |
| `bash scripts/check-no-warning-override.sh`, CRLF-aware `git diff --check`, and untracked receipt whitespace/trailing-newline check | Exit 0 across all checks. Captured: `check-no-warning-override.txt`, `git-diff-check.txt`. |

## Reproducible Commands

Run from the repository root:

```bash
out="_bmad-output/implementation-artifacts/tests/story-8-8-2026-12-01-761655e8"
mkdir -p "$out/dotnet"

# Evaluated MSBuild cohort properties (default & HexalithSourceMappingMode=package)
dotnet msbuild src/Hexalith.Parties/Hexalith.Parties.csproj \
  -p:Configuration=Release \
  -p:UseHexalithProjectReferences=false \
  -p:UseNuGetDeps=true \
  -getProperty:TargetFramework,HexalithEventStoreVersion,HexalithCatalogEventStoreVersion,HexalithCommonsVersion,HexalithTenantsVersion,HexalithFrontComposerVersion,HexalithMemoriesVersion,HexalithMcpCliVersion,HexalithAspireAppHostSdkVersion,HexalithEventStoreFromSource,HexalithCommonsFromSource,HexalithFrontComposerFromSource,HexalithTenantsFromSource,HexalithMemoriesFromSource,UseHexalithProjectReferences,UseNuGetDeps \
  > "$out/msbuild-release.properties.json"

dotnet msbuild src/Hexalith.Parties/Hexalith.Parties.csproj \
  -p:Configuration=Release \
  -p:UseHexalithProjectReferences=false \
  -p:UseNuGetDeps=true \
  -p:HexalithSourceMappingMode=package \
  -getProperty:TargetFramework,HexalithSourceMappingMode,HexalithEventStoreVersion,HexalithCatalogEventStoreVersion,HexalithCommonsVersion,HexalithTenantsVersion,HexalithFrontComposerVersion,HexalithMemoriesVersion,HexalithMcpCliVersion,HexalithAspireAppHostSdkVersion,HexalithEventStoreFromSource,HexalithCommonsFromSource,HexalithFrontComposerFromSource,HexalithTenantsFromSource,HexalithMemoriesFromSource,UseHexalithProjectReferences,UseNuGetDeps \
  > "$out/msbuild-release-package-mode.properties.json"

# Default solution-level build (fails in RuntimeArtifacts:8 -> Tenants on HexalithMcpCliVersion 5.0.1 vs 5.0.0)
dotnet build Hexalith.Parties.Standalone.slnx -c Release -p:UseHexalithProjectReferences=false -p:UseNuGetDeps=true -m:1 --verbosity minimal \
  2>&1 | tee "$out/build-standalone-release.txt" || true

# Full solution-level build under HexalithSourceMappingMode=package (0 warnings, 0 errors; Commons 3.0.5)
dotnet build Hexalith.Parties.Standalone.slnx -c Release -p:UseHexalithProjectReferences=false -p:UseNuGetDeps=true -p:HexalithSourceMappingMode=package -m:1 --verbosity minimal \
  2>&1 | tee "$out/build-standalone-package-mode-release.txt"

# Focused per-project Release package-mode builds on exact default cohort (Commons 3.0.4)
: > "$out/build-projects-release.txt"
for proj in \
  tests/Hexalith.Parties.Server.Tests/Hexalith.Parties.Server.Tests.csproj \
  tests/Hexalith.Parties.Mcp.Tests/Hexalith.Parties.Mcp.Tests.csproj \
  tests/Hexalith.Parties.Aspire.Tests/Hexalith.Parties.Aspire.Tests.csproj \
  tests/Hexalith.Parties.Client.Tests/Hexalith.Parties.Client.Tests.csproj \
  tests/Hexalith.Parties.Authentication.Tests/Hexalith.Parties.Authentication.Tests.csproj \
  tests/Hexalith.Parties.AdminPortal.Tests/Hexalith.Parties.AdminPortal.Tests.csproj \
  tests/Hexalith.Parties.Tests/Hexalith.Parties.Tests.csproj \
  src/Hexalith.Parties.AppHost/Hexalith.Parties.AppHost.csproj; do
  echo "=== Building $proj ===" | tee -a "$out/build-projects-release.txt"
  dotnet build "$proj" -c Release -p:UseHexalithProjectReferences=false -p:UseNuGetDeps=true -m:1 --verbosity minimal \
    2>&1 | tee -a "$out/build-projects-release.txt"
done

# Direct xUnit v3 Release retained suites
for suffix in Server Mcp Aspire Client Authentication AdminPortal; do
  suite="Hexalith.Parties.$suffix.Tests"
  dotnet "tests/$suite/bin/Release/net11.0/$suite.dll" -nocolor -result-xml "$out/dotnet/$suite.xml" \
    2>&1 | tee "$out/dotnet/$suite.txt"
done
dotnet tests/Hexalith.Parties.Tests/bin/Release/net11.0/Hexalith.Parties.Tests.dll \
  -namespace Hexalith.Parties.Tests.HealthChecks -failSkips -nocolor \
  -result-xml "$out/dotnet/Hexalith.Parties.Tests.HealthChecks.xml" \
  2>&1 | tee "$out/dotnet/Hexalith.Parties.Tests.HealthChecks.txt"

# Read-only tamper check against on-disk audit.json (pass --write to regenerate audit.json)
python3 "$out/audit.py" > /dev/null
python3 _bmad-output/implementation-artifacts/tests/story-8-7-g5-2026-12-01-72f56708/audit.py > /dev/null

bash scripts/check-no-warning-override.sh > "$out/check-no-warning-override.txt" 2>&1
git -c core.whitespace=blank-at-eol,blank-at-eof,space-before-tab,cr-at-eol diff --check
```
