---
story_key: 8-8-client-mcp-apphost-build-and-deploy-cleanup
story_id: "8.8"
epic: "8"
created: 2026-07-16T04:07:47+02:00
revalidated: 2026-12-01
previous_revalidation: 2026-11-27
source_status: backlog
target_status: blocked
baseline_commit_at_story_start: 8644b1b1a50d2f1ab7f1cdad8dc00a88314080e2
baseline_commit_at_revalidation: edef0bc0cc4fd286858605d79496de1e3752a316
ai_tools_root_pin_at_revalidation: cf31b84df92786c37593b6d3d31a27cde1366cf7
ai_tools_checkout_at_revalidation: cf31b84df92786c37593b6d3d31a27cde1366cf7
builds_root_pin_at_revalidation: dd4b4864bc44cdde05e9273b1654eeaef56befde
builds_checkout_at_revalidation: dd4b4864bc44cdde05e9273b1654eeaef56befde
commons_root_pin_at_revalidation: 15c616edc7b0a3f7d4360fff3456f6e92445a081
commons_checkout_at_revalidation: 15c616edc7b0a3f7d4360fff3456f6e92445a081
eventstore_root_pin_at_revalidation: d118c1f86b53b1bc723fcecb7107335b993f5951
eventstore_checkout_at_revalidation: d118c1f86b53b1bc723fcecb7107335b993f5951
eventstore_owner_approved_source: fa2d1c9910f8976553adb33dcdb1c9ff2ea75594
eventstore_owner_approved_proof_package: 999.1.20-proof.fa2d1c9910f8
frontcomposer_root_pin_at_revalidation: 51e91eb68ecb33d44d1bdc6d37f4596f8395205b
frontcomposer_checkout_at_revalidation: 51e91eb68ecb33d44d1bdc6d37f4596f8395205b
memories_root_pin_at_revalidation: 782660b4ffbeda110551ac7e8847928be948e4e0
memories_checkout_at_revalidation: 782660b4ffbeda110551ac7e8847928be948e4e0
polymorphic_serializations_root_pin_at_revalidation: 225b7ddfea73b69be5f168c58544d615f20b3776
polymorphic_serializations_checkout_at_revalidation: 225b7ddfea73b69be5f168c58544d615f20b3776
tenants_root_pin_at_revalidation: e45bffccef3e8d3471cd668025641b33fa20063b
tenants_checkout_at_revalidation: e45bffccef3e8d3471cd668025641b33fa20063b
mcpcli_root_pin_at_revalidation: 07b52cd0e66efe83a56b1fdeec802927a7136e05
mcpcli_checkout_at_revalidation: 07b52cd0e66efe83a56b1fdeec802927a7136e05
platform_root_pin_at_revalidation: 2fb7672e5568d8031a50e462ae0e38b9e8f7ecf6
platform_checkout_at_revalidation: 2fb7672e5568d8031a50e462ae0e38b9e8f7ecf6
cicd_root_pin_at_revalidation: 6eb831c785e818caec050a75995019d75b2f8733
cicd_checkout_at_revalidation: 6eb831c785e818caec050a75995019d75b2f8733
---

# Story 8.8: Client, MCP, AppHost, build, and runtime-boundary cleanup

Status: blocked

<!-- The implementation packet is complete enough for workflow intake. Parties production migration is hard-gated by the authoritative Epic 8 sequence and by the independently governed Story 8.3 G6, G7/G9, G8, G11, Commons HTTP, and Builds rows. -->

## G8-C topology decision needed

Story 8.8 remains blocked by [Story 8.7](8-7-data-protection-extraction.md)
and the independent gates in the [Story 8.3 matrix](story-8-3-platform-api-prerequisite-matrix.md#g8-c-platform-topology-and-parties-mcp).
Acceptance criterion 9 and the topology checklist still call for starting
`parties-mcp` in the integrated host. Platform AD-11 excludes this legacy
surface from Platform compositions. The Parties owner approved a
`retirement-blocked` verdict for the legacy host. AD-11 limits temporary
compatibility use to environments outside Platform under the PS05
migration record and removal gate. The Parties and Platform owners need
to agree on revised G8-C acceptance criteria and identify the canonical
host to qualify. The criteria need to specify which McpCli operations
qualify for integrated coverage and how to verify the retained
compatibility path. Retain the Parties AppHost for rollback until the
owners approve the topology decision and verify integrated topology
and switch-back.

## Platform v2.16.0 / Builds v6.12.1 / CLI 6.12.4 adoption, G12 McpCli hardening, and revalidation — 2026-12-01 (74e9b5a1 / edef0bc0)

**Status remains blocked (`DW-98` open, `epic-8` done, Story 8.7 blocked).**
Completed adoption of commit `74e9b5a171d377464d307eb0fb9fc284f96cc840`
(`hexalith.builds.module.cli` `6.12.4`, `references/Hexalith.Platform`
`2fb7672e5568d8031a50e462ae0e38b9e8f7ecf6` / `v2.16.0`, `references/Hexalith.Builds`
`dd4b4864bc44cdde05e9273b1654eeaef56befde` / `v6.12.1`) and concurrent `HEAD`
`edef0bc0cc4fd286858605d79496de1e3752a316` (deferring standalone family defaults
to the pinned `Builds v6.12.1` catalog in `HexalithSourceMappingMode=package`),
closed Parties-owned Story 8.8 deferrals `VG-1` and `BH-12`, and revalidated with
zero edits to submodules, the 22 retained Story 8.8 local files, or
`tests/story-8-8-2026-12-01-761655e8/`. All 11 root-declared `.gitmodules`
submodules match committed `HEAD` gitlinks with clean checkouts and zero
initialized nested submodules. All upstream Story 8.8 deletion gates (G5/8.7,
G1/G2, G6, G7/G9, G8-A/B/C, G11-A/B/C & PS05 `retirement-blocked`, Commons HTTP,
Builds parity) remain closed.

- **Adoption & fitness (`74e9b5a1`):** Updated `README.md:47` and
  `docs/getting-started.md:24,47` (`6.9.1 -> 6.12.4`, checksum permalink
  `91cb7cba -> dd4b4864bc44cdde05e9273b1654eeaef56befde`), appended
  `jpiquot`-authorized `validated-advance` sign-off rows for `Builds v6.12.1@dd4b4864...`
  and `Platform v2.16.0@2fb7672e...` to `.gitlink-signoff.tsv`, and updated
  `AppHostTenantsTopologyTests.LocalModuleToolMatchesSignedBuildsRelease` to
  require matching `HEAD` `Builds` SHA and compatible patch CLI (`Major`/`Minor`
  equal, `>= signedVersion`). `AppHostTenantsTopologyTests` + `DocumentationFitnessTests`
  passed (`35/35`) and `scripts/gitlink-rc-gate.sh` (`--worktree` + `--push-range d32170d8...`)
  exited `0`.
- **Deferral `VG-1` closed (G12 `McpCli` validation):** Added
  `resolve_hexalith_mcp_cli_version` (`HexalithMcpCliVersion`) in
  `scripts/msbuild_properties.py`, enforced exact `Hexalith.McpCli.Abstractions`
  on `Hexalith.Parties.Contracts` (and any declaring package) in
  `scripts/validate-nuget-packages.py` and `scripts/verify-release-publication.py`,
  enforced `MCP_CLI_REQUIRED_PACKAGE_IDS` via `validate_family_assets(..., "McpCli")`
  for both `ClientConsumer` and `PortalConsumer` in
  `scripts/validate-consumer-package-references.py`, and added positive/negative
  (`missing`, `wrong-version`, `empty`, case-variant, `project`-typed,
  resolution-failure) regression tests across `CommonsHttpRestoreRoutingTests.cs`,
  `consumer_validation_cases.py`, `release_artifact_cases.py`, and
  `ReleaseArtifactVerificationTests.cs`.
- **Deferral `BH-12` closed (`.gitattributes` CRLF):** Added
  `whitespace=blank-at-eol,blank-at-eof,space-before-tab,cr-at-eol` for
  `_bmad-output/implementation-artifacts/sprint-status.yaml` (and
  `scripts/msbuild_properties.py`) in `.gitattributes`; plain `git diff --check`
  exits `0` with CRLF edits to `sprint-status.yaml`.
- **Package-mode vs default-cohort builds & suites (`edef0bc0`):** Aligned
  package-mode tests for `edef0bc0` (`EditMyProfilePageTests.cs` static
  `RegisterFeedback` when `HFC_SHARED_UI` is undefined under `FrontComposer 6.4.0`,
  `CommonsHttpRestoreRoutingTests.cs` `Commons 3.0.5`, `StandaloneSolutionTests.cs`
  `Builds v6.12.1` `McpCli 5.0.1`). Package-mode `Standalone.slnx` Release build
  passed (`0` warnings, `0` errors); default `Standalone.slnx` Release build
  passed `Tenants` (`e45bffcc`) `5.0.2` guard and all owned Parties projects,
  stopping solely at upstream `Memories` `782660b4` `CS0103`
  (`RedisClusterTopologyReader`). Direct xUnit v3 Release suites passed with `0`
  failures and `0` skips (`Ci.Tests` 5 classes `284`, `Parties.Tests` fitness/catalog
  `46` + `HealthChecks` `-failSkips` `124`, `Contracts` `271`, `Mcp` `94`, `Client`
  `347`, `Server` `315`, `AdminPortal` `357` package-mode / `362` default-cohort,
  `Authentication` `12`, `Aspire` `9`, `ConsumerPortal` `129` package-mode / `141`
  default-cohort), plus Python `consumer_validation_cases.py` (`8/8`) and default-cohort
  11-package G12 pack/validate/consumer scripts (`0/0`, `/tmp` cleaned). See
  [Story 8.3 74e9b5a1/edef0bc0 recheck](story-8-3-platform-api-prerequisite-matrix.md#story-88-platform-v2160--builds-v6121--cli-6124-adoption-and-recheck--2026-12-01-74e9b5a1--edef0bc0)
  and [test-summary.md](tests/test-summary.md#story-88-platform-v2160--builds-v6121--cli-6124-adoption-g12-mcpcli-hardening-and-revalidation--2026-12-01-parties-74e9b5a1--edef0bc0).

## Post-sync cohort alignment and revalidation — 2026-12-01 (3ec2ac29)

**Status remains blocked (`DW-98` open, `epic-8` done, Story 8.7 blocked).**
Revalidated after submodule sync `3ec2ac29d6dc78e4d25e706e964176ae071a8f8b`
(Option A: align `Directory.Packages.props:27` `HexalithMcpCliVersion` `5.0.0 -> 5.0.2`
and regression tests, with zero edits to submodules, the 22 retained Story 8.8
local files, or `tests/story-8-8-2026-12-01-761655e8/`). All 11 root-declared
`.gitmodules` submodules match committed `HEAD` gitlinks with clean checkouts
and zero initialized nested submodules (`Builds a22f775d`, `CiCd 6eb831c7`,
`EventStore d118c1f86`, `FrontComposer 51e91eb6`, `McpCli 07b52cd0`,
`Memories 782660b4`, `Platform 1fe5be5e`, `Tenants e45bffcc`, plus unchanged
`AI.Tools cf31b84d`, `Commons 15c616ed`, `PolymorphicSerializations 225b7ddf`).
All upstream Story 8.8 deletion gates (G5/8.7, G1/G2, G6, G7/G9, G8-A/B/C,
G11-A/B/C & PS05 `retirement-blocked`, Commons HTTP, Builds parity) remain
closed.

- **Cohort alignment:** `Directory.Packages.props:27` pins `HexalithMcpCliVersion=5.0.2`
  under `$(_PartiesUsesDefaultCatalog) == 'true'` alongside `Commons 3.0.4`
  (or `3.0.5` under `HexalithSourceMappingMode=package`), `EventStore 5.8.0`,
  `Tenants 8.1.2`, `FrontComposer 6.2.0`, and `Memories 4.1.4`, preserving caller
  (`-p:HexalithMcpCliVersion`) and alternate-catalog (`Hexalith1BuildPackageProps`)
  precedence. Updated `StandaloneSolutionTests.cs:279` (`"5.0.2" -> "90.5.1"`),
  `AspireRuntimePreparationTests.cs:720,765` (`"5.0.0" -> "5.0.2"`), and
  `PackageCatalogFallbackTests.cs:18` (`"5.0.0" -> "5.0.2"`).
- **Package-mode build & G12:** `Hexalith.Parties.Standalone.slnx` Release build
  with `-p:HexalithSourceMappingMode=package -m:1` succeeds (`0` warnings, `0`
  errors). On the default cohort (`Commons 3.0.4`, `McpCli 5.0.2`), all 11
  Release `.nupkg` artifacts built on the `McpCli 5.0.2` cohort packed and
  passed `validate-nuget-packages.py` and `validate-consumer-package-references.py`
  (`ClientConsumer` 41 routes / 41 schemas / 28 adapters and `PortalConsumer`,
  `0/0`), while `ContractsPackageTests` verified `Hexalith.McpCli.Abstractions`
  in the fresh-pack `.nuspec`.
- **Default `RuntimeArtifacts` upstream blocker:** Default `Standalone.slnx`
  Release build (no mapping override) passes `Tenants` (`e45bffcc`) `5.0.2` guard
  and builds all owned Parties projects cleanly (`0` warnings), stopping solely at
  upstream `Memories` `782660b4` (`v4.1.5-102`) under `MemoriesPublishedHostedTestProfile=true`:
  `references/Hexalith.Memories/src/Hexalith.Memories.Server/Hosting/MemoriesServerServiceCollectionExtensions.cs(393,39): error CS0103: The name 'RedisClusterTopologyReader' does not exist in the current context [references/Hexalith.Memories/src/Hexalith.Memories.Server/Hexalith.Memories.Server.csproj]`.
- **Direct xUnit v3 Release suites:** All targeted suites passed on both
  package-mode (`Commons 3.0.5`) and default-cohort (`Commons 3.0.4`) Release
  builds with `McpCli 5.0.2` (`1,703/1,703`, `0` errors, `0` failed, `0` skipped:
  `Ci.Tests` 3 targeted classes `158`, `Contracts` `271`, `Mcp` `94`, `Client`
  `347`, `Server` `315`, `AdminPortal` `362`, `Authentication` `12`, `Aspire`
  `9`, `Parties.Tests` catalog/version `11`, `Parties.Tests` `HealthChecks`
  `-failSkips` `124`), credited strictly to pinned NuGet packages. See the
  [Story 8.3 3ec2ac29 recheck](story-8-3-platform-api-prerequisite-matrix.md#story-88-post-sync-cohort-alignment-and-recheck--2026-12-01-3ec2ac29)
  and [test-summary.md](tests/test-summary.md#story-88-post-sync-cohort-alignment-and-revalidation--2026-12-01-parties-3ec2ac29).

## Runtime-boundary requalification — 2026-12-01

**Status remains blocked (`DW-98` open, `epic-8` done, Story 8.7 blocked).**
Revalidated on Parties baseline `761655e80c89334f97defccf92e5a9ea40c63d9b`
(Option A: zero edits to production code, package pins, build config, or
submodule gitlinks). All 11 root-declared `.gitmodules` submodules match their
committed `HEAD` gitlinks with clean checkouts and zero initialized or
populated nested submodules. Evaluated Release package-mode MSBuild properties
select `net11.0` (SDK `11.0.100`), `EventStore 5.8.0` (`CatalogEventStore
5.8.0`), `Commons 3.0.4`, `Tenants 8.1.1`, `FrontComposer 6.2.0`, `Memories
4.1.4`, `McpCli 5.0.1`, `Aspire 17.0.0`, `hexalith-module 6.9.1`, and empty
`*FromSource` selectors. See the
[Story 8.3 recheck](story-8-3-platform-api-prerequisite-matrix.md#story-88-runtime-boundary-recheck--2026-12-01)
and the [reproducible 2026-12-01 receipt](tests/story-8-8-2026-12-01-761655e8/README.md).

- **G5 / Story 8.7 sequence gate:** Revalidated `needs-additive-api` on `2026-12-01` at EventStore `72f56708a` / `5.8.0`; `PayloadProtection` remains `<IsPackable>false</IsPackable>`, no owner Story 8.11 closure packet exists, I2/I19a remains `Pending`, and Story 8.7 remains `blocked`.
- **G1/G2:** EventStore `DomainService` (`5.8.0`/`72f56708a`) still lacks degraded GET response middleware (`DegradedResponseMiddleware`/`X-Service-Degraded`) and sidecar/pubsub checks (only `AddEventStoreDomainStateStoreHealthCheck` exists).
- **G6 & Commons HTTP:** `EventStore.Client` (`5.8.0`/`72f56708a`) lacks `requestCustomizer` and payload redaction; `Commons.Http` (`3.0.4`/`3.0.5` at `15c616ed`) `BoundedProblemDetailsReader` still calls unbounded `JsonDocument.ParseAsync`, and `HttpCorrelation` still uses `Guid.TryParse`.
- **G7/G9:** No `Hexalith.EventStore.Authentication` project/package exists; `EventStoreClaimsTransformation.TenantClaimType` remains `internal`; `AggregateIdentity.IsValid(string)` and `UniqueIdHelper.IsValidUlid(string)` remain absent.
- **G8-A/B/C:** `WithEventStoreJwtAuthentication` (`5.8.0`/`72f56708a`) emits `Authentication__JwtBearer__ValidAudiences__0` vs Parties AppHost's `Authentication__JwtBearer__TokenValidationParameters__ValidAudiences__0`; `EventStore.Client` exposes generic gateway registration without granular module command/query/GDPR registrations; `FrontComposer.AppHost` (`b75bcdf5`) and `Platform` (`e1be7961`, `v2.15.0`) omit `parties-mcp`, standalone `parties-ui`, `accesscontrol.parties.yaml`, and `PUBLISH_TARGET`.
- **G11-A/B/C & PS05:** `Hexalith.McpCli` (`4dea2534`, `v5.0.1`) enrolls `Hexalith.Parties.Contracts` but keeps `PS05` (`Hexalith.Parties.Mcp` / `parties-mcp`) `retirement-blocked` by G01–G06 and the destructive-classification/exposure conflict (SM-3 deadline `2027-02-05`); `FrontComposer.Mcp` lacks an outbound relay handler; `FrontComposer` and `Platform` lack EventStore Admin link builders and bounded named-health capability probes.
- **Builds & broad-gate cohort observation:** `Hexalith.Builds` (`6d560cb3`, `v6.12.2-3`) `Hexalith.Build.props` lacks local root probing (`Hexalith1BuildPackageProps`) and cohort `DefineConstants` (`HEXALITH_EVENTSTORE_CATALOG_API`) and neither `Hexalith.Build.props` nor `Props/Directory.Packages.props` imports `Props/ContainerProvenance.targets`. `Props/ContainerProvenance.targets` defines `ValidateContainerProvenanceCreated`/`RebindContainerProvenanceLabels` but omits Parties' `ValidateContainerProvenanceInputs` SHA/SemVer/tag/HTTPS-URL rules, and `Props/Logging.Build.targets` removes `Microsoft.Extensions.Logging.Generators` (the opposite of Parties' `Directory.Build.props` removing `Microsoft.Gen.Logging`). Additionally, default `dotnet build Hexalith.Parties.Standalone.slnx -c Release -p:UseHexalithProjectReferences=false -p:UseNuGetDeps=true -m:1` fails during restore because `tests/Hexalith.Parties.RuntimeArtifacts/Hexalith.Parties.RuntimeArtifacts.csproj:8` includes `references/Hexalith.Tenants/src/Hexalith.Tenants/Hexalith.Tenants.csproj` whenever `'$(HexalithSourceMappingMode)' != 'package'`, and `Tenants/Directory.Build.targets(53,5)` rejects `Builds`' default `HexalithMcpCliVersion=5.0.1` (requiring `5.0.0`; captured in `build-standalone-release.txt`). Passing `-p:HexalithSourceMappingMode=package` builds the entire `Hexalith.Parties.Standalone.slnx` cleanly (`0` warnings, `0` errors; `build-standalone-package-mode-release.txt`), evaluating `HexalithCommonsVersion=3.0.5` vs `3.0.4` default (`msbuild-release-package-mode.properties.json`). On the exact default cohort (`Commons 3.0.4`), all 7 retained test projects plus `src/Hexalith.Parties.AppHost` built cleanly (`0` warnings, `0` errors; `build-projects-release.txt`) and all 7 retained xUnit v3 suites ran directly. Expected in-memory test-host diagnostic warnings in `Hexalith.Parties.Tests.HealthChecks.txt` (`EventId: 1662199085` missing `[EventStoreDomain]` on query handlers and `EventId: 5531` Development host without `APP_API_TOKEN`) are triaged in `README.md`.

All 7 retained suites passed (`1,263/1,263`, `0` failed, `0` skipped), credited **strictly to the pinned NuGet packages** (`EventStore 5.8.0`, `Commons 3.0.4`, `Tenants 8.1.1`, `FrontComposer 6.2.0`, `Memories 4.1.4`) and **not** to root source gitlinks, replacement surfaces, deployed topologies, or switch-back parity:

| Suite | Retained coverage | Result (pinned packages) |
| --- | --- | --- |
| `Hexalith.Parties.Server.Tests` | Aggregate identity, actor authorization, lifecycle and domain behavior | 315/315 passed (`0` failed, `0` skipped) |
| `Hexalith.Parties.Mcp.Tests` | Five tool contracts, dispatch, result mapping, legacy host composition | 94/94 passed (`0` failed, `0` skipped) |
| `Hexalith.Parties.Aspire.Tests` | Server resource, sidecar and ACL composition | 9/9 passed (`0` failed, `0` skipped) |
| `Hexalith.Parties.Client.Tests` | Typed command/query clients, freshness, customizers, bounded errors, DI | 347/347 passed (`0` failed, `0` skipped) |
| `Hexalith.Parties.Authentication.Tests` | Retained `PartiesClaimsTransformation` normalization and idempotence | 12/12 passed (`0` failed, `0` skipped) |
| `Hexalith.Parties.AdminPortal.Tests` | Retained EventStore Admin deep links, rich-search capability probe, portal | 362/362 passed (`0` failed, `0` skipped) |
| `Hexalith.Parties.Tests` (`HealthChecks`, `-failSkips`) | Retained G1/G2 degraded-response middleware and named Dapr health checks | 124/124 passed (`0` failed, `0` skipped) |

## Runtime-boundary requalification — 2026-11-27

**Status remains blocked.** Cohort adoption
`2d52234ae52f64266ea257baf9e66030841df942` and inspected Parties baseline
`37f23c6e52dc2f3b730b639f3487acd4b59108a6` select EventStore `5.6.0` and
Tenants `8.1.1` packages and the Platform `v2.9.0` / Builds `v6.9.1` cohort.
The [Story 8.3 recheck](story-8-3-platform-api-prerequisite-matrix.md#story-88-runtime-boundary-recheck--2026-11-27)
binds package provenance independently of the root source gitlinks.

- G1 has no shared successor for the degraded/stale GET response and already-started response handling. G2 has Gateway health registration and a DomainService state-store helper. Parties owns the policy that leaves degraded pub/sub, Memories search and read-model health outside readiness.
- G7/G9 has a Gateway transformation reused by the Tenants 8.1.1 host. The lightweight package, approved public claim and identifier APIs, host/UI parity and rollback remain required.
- G8-A's mode-aware JWT helper is in the selected Aspire package. G8-B requires independent typed-client registration. G8-C requires an accepted integrated topology, security, publish and switch-back receipt.
- Builds v6.9.1 provides the pinned catalog and module CLI. The local selectors and build rules remain in use pending replacement parity. The MCP retirement verdict stays `retirement-blocked` under G01–G06 and the separate classification/exposure conflict.

The retained suites ran from the standalone package-mode Release build.

```bash
flags=(-p:UseHexalithProjectReferences=false -p:UseNuGetDeps=true -m:1)
run-with-temp dotnet restore Hexalith.Parties.Standalone.slnx -p:Configuration=Release "${flags[@]}"
run-with-temp dotnet build Hexalith.Parties.Standalone.slnx -c Release --no-restore "${flags[@]}"
results="$PWD/TestResults/dw-168-100-58-99-98-2026-11-27"
mkdir -p "$results/dotnet"
for suffix in Server Mcp Aspire; do
    suite="Hexalith.Parties.$suffix.Tests"
    run-with-temp dotnet "tests/$suite/bin/Release/net11.0/$suite.dll" -result-xml "$results/dotnet/$suite.xml"
done
run-with-temp dotnet tests/Hexalith.Parties.Tests/bin/Release/net11.0/Hexalith.Parties.Tests.dll \
    -namespace Hexalith.Parties.Tests.HealthChecks -failSkips -result-xml "$results/health.xml"
```

Replacement, deployed and switch-back parity have independent acceptance gates.

| Suite | Retained coverage | Result |
| --- | --- | --- |
| `Hexalith.Parties.Server.Tests` | Aggregate identity, actor authorization, lifecycle and domain behavior | 315/315 passed |
| `Hexalith.Parties.Mcp.Tests` | Tool contracts and dispatch, result mapping, legacy host composition | 94/94 passed |
| `Hexalith.Parties.Aspire.Tests` | Server resource, sidecar and ACL composition | 9/9 passed |

The G1/G2 middleware and named health controls live under
`tests/Hexalith.Parties.Tests/HealthChecks` and passed 124/124 in Release.
[Local xUnit receipts](../../TestResults/dw-168-100-58-99-98-2026-11-27/)
The July 2026 checklist and log below retain their original observation
scope. The authoritative story sequence remains `8.6 -> 8.7 -> 8.8` and
Story 8.7 remains `blocked`.

## Story

As a maintainer,
I want remaining non-domain plumbing to move to the appropriate shared surface,
so that Parties packages and runtime-boundary assets describe only Parties-owned behavior.

## Acceptance Criteria

1. Given Story 8.6 is `done` and Story 8.7 remains `blocked` in the authoritative `8.6 -> 8.7 -> 8.8` sequence, when Story 8.8 is prepared or owner-side prerequisite work proceeds, then no Parties production migration or deletion begins until 8.7 completes (or an approved architecture/product artifact explicitly changes the sequence) and each 8.8 slice’s Story 8.3 row is consumable.
2. Given Story 8.8 contains independently owned slices, when a slice starts, then its Story 8.3 row records the named owner approval, exact selected release or root-declared gitlink, public API/package inventory, producer and Parties consumer evidence, rollback instructions, and behavior parity. An `available` label, a checked-out source file, a routing proposal, or success in a different slice does not authorize consumption or deletion.
3. Given the Commons HTTP row records `Hexalith.Commons.Http` `2.28.1` and root pin `b03469b...` while the current catalog/root select `2.29.0` and `f2b5f1b...`, when Parties adopts shared registration, correlation, or bounded ProblemDetails mechanics, then the matrix first records the exact selected identity and preserves absolute HTTP/HTTPS endpoint validation, tenant validation, independent typed clients, cancellation, correlation, genuinely bounded error reads, safe public messages, and current command/query routes and contracts.
4. Given the G6 and G8-B EventStore client surfaces become consumable, when local client transport mechanics are replaced, then command envelopes, correlation and payload semantics, route-ID authority, paging and `ProjectionFreshnessMetadata`, projection actor compatibility fields, request customization, typed error codes, and fail-closed response-ID validation remain compatible. This story does not move the projection/query domain semantics owned by Story 8.6 and does not introduce a non-additive public `Client` or `Contracts` break.
5. Given the G11 MCP relay surface becomes consumable, when MCP context/result plumbing is replaced, then tenant and user context come only from the authenticated server principal, outbound identity headers are CR/LF-free single values with replace-not-append behavior, and diagnostics contain no raw identity or credentials. The MCP server validates its own token audience and never forwards the inbound MCP bearer token or reuses a FrontComposer MCP API key downstream; an approved downstream credential provider is used or the call fails closed.
6. Given MCP infrastructure moves, when the Parties MCP server is exercised, then exactly `create_party`, `get_party`, `find_parties`, `update_party`, and `delete_party` remain exposed with compatible names, schemas, bounded validation, cancellation, status/category/code/message/correlation result semantics, and domain behavior. Tool definitions remain Parties-owned, `delete_party` remains the existing soft-delete operation rather than GDPR erasure, and no temporal-name tool or new product behavior is added.
7. Given the G11 deep-link and capability surfaces become consumable, when local AdminPortal plumbing is replaced, then EventStore aggregate/stream and correlation links accept only absolute HTTP/HTTPS base URIs without user-info, preserve configured base path/query, encode each value once, and return a typed unavailable outcome. Rich-search capability probing has explicit timeout/cancellation and response-size/JSON-depth bounds, extracts the configured named health result, maps only to `Available`, `LocalOnly`, or `Degraded`, and exposes no downstream body or exception detail.
8. Given the approved G7/G9 tenant-claims APIs become consumable, when `Hexalith.Parties.Authentication` is considered for retirement, then the exact EventStore/Commons package or root-pin identities, claim constant, transformation, identifier validation, idempotence, registration ordering, host/UI parity, and rollback are proven first. Only then are project, solution, package, CI, fitness, host, and UI references removed; ownership approval without delivered APIs does not authorize deletion.
9. Given the complete G8 AppHost packet becomes consumable, when reusable AppHost helpers or canonical topology move, then EventStore.Aspire supplies an approved audience-aware JWT surface, EventStore.Client supplies granular typed-client registration, and the approved platform AppHost proves the explicit `parties-mcp` resource, standalone `parties-ui` versus `frontcomposer-ui` disposition, Dapr dependencies and deny-by-default ACL behavior, audience/security configuration, health behavior, Docker/Kubernetes/ACA publish targets, exact producer/consumer identities, and exercised rollback.
10. Given canonical integrated topology is proven, when runtime ownership is cleaned up, then runtime deployment orchestration remains external while Parties retains workload source, GitHub Actions CI, and Parties-owned container publication. `Hexalith.Parties.AppHost` remains a functional migration/rollback surface until topology, security, publish, operator-documentation, and rollback parity are green; this story creates no production manifests and does not absorb Stories 8.12 or 8.13.
11. Given the Builds row records `v4.18.5`/`ed75ae3...` while the revalidated root gitlink and checkout are `b529b66...` (`v4.23.0-18-gb529b66`), when build-root probing is considered for removal, then the matrix is first refreshed and revalidated against the exact selected release or root gitlink. Adoption preserves .NET 10/`.slnx`, Central Package Management, source/package modes, the current semantic-release-to-`HexalithPartiesPackageVersion` version path, sequential `-m:1` release builds, warnings-as-errors, test inventory, CI/release behavior, and no-warning-override gates; it does not reintroduce the removed local MinVer setup to satisfy stale documentation.
12. Given Epic 8 is Class C post-MVP maintenance with zero new PRD functional coverage, when any 8.8 slice completes, then public packages, the five MCP tools, topology, gateway routes, self-scoped authorization, UI behavior, operator documentation, logging/telemetry privacy, and rollback remain stable or are intentionally versioned. Exact commands and results are recorded in the prerequisite matrix and `_bmad-output/implementation-artifacts/tests/test-summary.md` before corresponding local code is deleted.

## Tasks / Subtasks

- [ ] Clear the story and slice start gates before production edits (AC: 1, 2, 12)
  - [x] Confirm Stories 8.6 and 8.7 are `blocked` and keep 8.8 blocked under the authoritative sequence.
  - [x] 2026-09-06: Story 8.6 is `done`; keep 8.8 `blocked` on Story 8.7 plus each slice’s Story 8.3 row.
  - [x] Inventory the G6, G7/G9, G8, G11, Commons HTTP, Builds, and G12 rows plus the current root gitlinks and live checkouts.
  - [x] Confirm the Commons HTTP row's `2.28.1`/`b03469b...` identity does not match the current `2.29.0`/`f2b5f1b...` selection; halt that slice until the row is refreshed or the older exact package is deliberately selected.
  - [x] Confirm the Builds row does not match the revalidated root/checkout `b529b66...` identity; its only delta from the prior `e85a319...` snapshot is a Builds-internal implementation-artifact edit, not new shared build-surface or consumer-parity evidence; halt the build slice.
  - [x] Confirm EventStore Story 1.20 delivers and authorizes G6 only at exact source `fa2d1c9...` or its proof artifacts; the current `v3.86.0`/`e4618d9...` identity has no relevant G6 source delta and is publicly packaged, but the packet forbids identity substitution. Obtain explicit descendant/release acceptance or select the approved identity, then complete Parties parity; do not request another additive G6 API.
  - [x] Confirm all eight root-declared submodule checkouts match their root gitlinks and are clean; do not treat synchronization alone as owner approval or consumer parity.
  - [x] Run `npx --no-install commitlint --last --verbose` against baseline `ed007f8...` and record its failure (`type-empty`, `subject-empty`, and `body-max-line-length`) as a release-policy blocker; do not rewrite pushed `main` from this story.
  - [ ] Before resuming, re-read the matrix and root pins because concurrent repository synchronization can invalidate this snapshot.
  - [ ] Complete Story 8.7 or record an approved sequence change (Story 8.6 is `done`).

- [ ] Adopt Commons HTTP and owner-delivered EventStore client mechanics without duplicating them (AC: 2-4, 12)
  - [ ] Validate the selected `Hexalith.Commons.Http` package/root identity through restore, public API inventory, producer tests, and Parties consumer tests before changing local helpers.
  - [ ] Treat the current `BoundedProblemDetailsReader` as unbounded for 8.8: it parses the response stream without byte, JSON-depth, or string-length limits. Keep the Parties bounded adapter or require an additive owner API; the class name is not parity evidence.
  - [ ] Replace only proven registration, correlation, endpoint-validation, and bounded ProblemDetails mechanics; keep Parties command/query route construction, domain request selection, and compatibility adapters.
  - [ ] Consume the approved G6 command/query envelope, paging/freshness, and typed-error APIs only after their exact EventStore.Client identity is recorded; do not guess owner API names or recreate them locally.
  - [ ] Preserve `api/v1/commands` and `api/v1/queries` behavior, correlation IDs, enriched command payloads, server-authoritative IDs, query actor fields, request customizers, cancellation, and bounded error mapping.
  - [ ] Preserve fail-fast absolute HTTP/HTTPS `BaseUrl` and tenant validation at registration and deterministic composition with granular EventStore client registrations.
  - [ ] Keep public `PartiesCommandResult<T>` and other published Client/Contracts shapes behind compatibility adapters unless an ADR and intentional version plan approve a break.
  - [ ] Delete `PartiesPagedResultAdapter`, local envelopes, scrubbers, or registration validation only one-for-one after their individual parity and rollback evidence is green.

- [ ] Adopt the G11 MCP relay/result infrastructure while keeping Parties tool semantics (AC: 2, 5, 6, 12)
  - [ ] Require the approved FrontComposer.Mcp/Commons HTTP relay to derive tenant/user from the authenticated server context, reject CR/LF and multi-value identity input, and replace rather than append outbound headers.
  - [ ] Remove trust in client-supplied tenant/user headers and raw `Authorization` only after the replacement is wired and its negative security tests pass.
  - [ ] Use a separately issued, audience-correct downstream credential or explicit host credential provider. Never transit the inbound MCP token, reuse the MCP API key, or fall back to an unvalidated raw header.
  - [ ] Preserve the exact five tool names, schemas, size/page limits, correlation/result envelope, soft-delete meaning, authorization gates, cancellation, and typed client calls.
  - [ ] Keep `PartiesMcpTools` and all domain mapping/validation in Parties. Move only generic context forwarding and result plumbing that the approved owner surface actually replaces.
  - [ ] Add adversarial tests for forged tool arguments/headers, duplicate headers, CR/LF, wrong audience, missing downstream credentials, API-key calls, token/identity log leakage, cancellation, and bounded downstream errors.

- [ ] Adopt G11 AdminPortal link and health-capability plumbing independently (AC: 2, 7, 12)
  - [ ] Consume the approved EventStore Admin link builder only after exact FrontComposer/Commons identities and public APIs are recorded.
  - [ ] Prove scheme/user-info rejection, base-path/query preservation, fragment handling, aggregate/stream/correlation single encoding, and typed unavailable outcomes.
  - [ ] Consume the approved bounded named-health/capability result independently; delivery of the link builder does not authorize deletion of the health probe or vice versa.
  - [ ] Preserve Parties/Memories rich-search behavior and `Available`/`LocalOnly`/`Degraded` UI semantics while adding explicit timeout, cancellation, response-size, JSON-depth, and named-result bounds.
  - [ ] Ensure downstream response bodies, exception types/messages, tokens, headers, tenant IDs, and user IDs never enter user-facing text, logs, traces, or metrics.

- [ ] Retire local tenant-claims plumbing only after G7/G9 delivery and parity (AC: 2, 8, 12)
  - [ ] Record exact packages/pins for the public EventStore tenant claim constant, `AggregateIdentity.IsValid(string)`, reusable EventStore claims transformation, and Commons `UniqueIdHelper.IsValidUlid(string)`.
  - [ ] Prove `tenants`, `tenant_id`, and `tid` normalization, malformed/multiple claims, idempotence, existing canonical claims, registration lifetimes/order, and host/UI authorization parity.
  - [ ] Keep `Hexalith.Parties.Authentication` and all registrations/tests as the rollback path until both host and UI run green on the shared path and a switch-back is exercised.
  - [ ] After proof, remove the project from `Hexalith.Parties.slnx`, project/package references, `scripts/test.ps1`, CI inventory, fitness rules, and obsolete tests in the same reviewed change.

- [ ] Move reusable AppHost mechanics and prove the canonical platform topology (AC: 2, 9, 10, 12)
  - [ ] Record the exact G8-A audience-aware EventStore.Aspire security API and prove issuer, audience, development-secret handling, Keycloak/local behavior, and no secret disclosure.
  - [ ] Record the exact G8-B granular EventStore.Client registration API and prove module clients coexist without duplicate or order-dependent registrations.
  - [ ] Record the G8-C platform AppHost owner, reusable-library identity, FrontComposer host identity, producer tests, Parties consumer tests, operator evidence, and rollback.
  - [ ] Prove parity for EventStore/admin resources, Parties and Tenants Dapr resources/dependencies, `parties-mcp` explicit startup, standalone `parties-ui` versus `frontcomposer-ui`, optional Memories/sample branches, health, audiences, ACLs, Docker, Kubernetes, and ACA publish behavior.
  - [ ] Retain `src/Hexalith.Parties.AppHost` until the approved integrated host passes topology/security/publish proof and a rollback to the Parties AppHost is exercised.
  - [ ] Keep runtime deployment application outside Parties. Do not create or retire production deployment manifests here; Stories 8.12 and 8.13 remain separate.
  - [ ] After parity, update `README.md`, `docs/deployment-guide.md`, `docs/getting-started.md`, `docs/development-guide.md`, `docs/ci.md`, `docs/component-inventory.md`, `docs/source-tree-analysis.md`, and `docs/api-contracts.md` to name the canonical AppHost, retained rollback path, five-tool boundary, external deployment owner, and supported publish targets without claiming unproven runtime delivery.

- [ ] Adopt the exact approved Builds surface without weakening repository gates (AC: 2, 11, 12)
  - [ ] Refresh the Story 8.3 Builds row against the exact selected release or root gitlink; a dirty/newer checkout is not consumable identity proof.
  - [ ] Compare shared props/targets with `Directory.Build.props`, `Directory.Build.targets`, and `Directory.Packages.props` line by line for SDK/framework, CPM, source/package mode, versioning, analyzers, warnings, and repository-root behavior.
  - [ ] Stage imports/adapters first and retain local probes until Debug source-mode restore/build/test parity, Release package-mode restore/build/test/pack/release parity, and rollback pass.
  - [ ] Preserve the root-only submodule rule, `global.json` SDK pin, `net10.0`, C# settings, `.slnx`, semantic-release version injection through `HexalithPartiesPackageVersion`, warnings-as-errors, sequential `-m:1` builds, and the complete test-project inventory.
  - [ ] Reconcile stale MinVer references in scripts and documentation with the already-removed local MinVer configuration; do not re-add local MinVer ownership or change release semantics as an incidental cleanup.
  - [ ] Preserve Parties-owned GitHub CI and container publication. Shared workflow use does not transfer product image ownership or authorize deployment.
  - [ ] Delete only build rules proven redundant; never mask warnings or use a broad package/toolchain upgrade to make the migration pass.

- [ ] Disposition the G1/G2 degraded-response and DAPR-health planning overlap without broadening scope (AC: 2, 12)
  - [ ] Reconcile the Story 8.3 matrix/router assignment of G1/G2 to 8.8 with the draft 8.8 spec, which omits those rows from its start gates and file map; require an explicit architecture/product decision before adoption or deferral.
  - [ ] If retained in 8.8, select an exact EventStore identity and prove full middleware/header, check-name/tag, state-store/pub-sub/config-store, failure-status, timeout, and rollback parity. The visible `AddEventStoreDaprHealthChecks` API alone is insufficient.
  - [ ] If reassigned, record the approved owner/story in the matrix and explicitly exclude G1/G2 deletion from this story.

- [ ] Validate, document, and close each deletion proof independently (AC: 3-12)
  - [ ] Run the exact focused direct xUnit v3 assemblies and source/package builds in Testing and Validation Guidance; do not rely on a filtered command that can execute zero tests.
  - [ ] Run `unit`, `integration`, `topology`, and `ci` lanes plus package/public API, no-warning-override, topology/security, and container-publication fitness.
  - [ ] Manually inspect the five MCP tools, forged-context failures, credential separation, links, capability degradation, topology resource names, publish output, and rollback.
  - [ ] Treat Docker, registry, credentials, network, or external-host limitations as unproven gates rather than passes.
  - [ ] Update the corresponding matrix row and `_bmad-output/implementation-artifacts/tests/test-summary.md` with exact owner, release/root identity, commands, results, environment limits, deletion list, and exercised rollback before deleting local code.
  - [ ] Run `git diff --check` and update sprint status only to the state the evidence supports.

## Dev Notes

### Story Classification and July 2026 Baseline

- Epic 8 is Class C post-MVP maintenance with zero new PRD functional coverage. Story 8.8 changes ownership and plumbing, not product features. [Source: `_bmad-output/planning-artifacts/epics.md#Story-8.8-Client-MCP-AppHost-build-and-runtime-boundary-cleanup`]
- The approved sequence remains `8.6 -> 8.7 -> 8.8`. Story 8.6 is `done`; Story 8.7 remains `blocked`, so owner work may proceed but Parties source consumption remains sequence-gated.
- The July root and `origin/main` selected baseline `ed007f8...`, whose message failed `npx --no-install commitlint --last --verbose` with `type-empty`, `subject-empty`, and `body-max-line-length`. This is an owner-governed release-policy blocker: do not amend or force-rewrite pushed `main` in this story, and do not tag/release until the repository's approved Git governance dispositions it and direct-main protection is verified.
- The draft 8.8 spec is explicitly `blocked-prerequisite` and recommends a split or hard gates. Treat Commons HTTP, G6 EventStore client, G11 MCP relay, G11 Admin links, G11 named-health capability, G7/G9 authentication, G8-A security, G8-B client registration, G8-C topology, Builds, G1/G2 runtime health, and G12 package-only parity as independent evidence gates. Proof for one gate never authorizes another gate's activation or deletion.
- EventStore Story 1.20 is now `done` with an owner-approved `available` packet dated 2026-07-26. It authorizes migration only to exact source `fa2d1c9...`, proof package `999.1.20-proof.fa2d1c9910f8`, or the digest-pinned container recorded there. The current Parties EventStore root/checkout `e4618d9...` (`v3.86.0`) is a descendant and has no source delta from `fa2d1c9...` across the relevant G6 gateway/client/contracts files, but it is not an approved exact identity. Story 8.6 is `done`; Story 8.8 stays sequence-gated on 8.7, and G6 consumption still requires selected-identity acceptance.
- G6 API delivery is complete at the exact approved Story 1.20 identity: typed command/query results, all six lifecycle states, `200`/`304` metadata, typed gateway failures, and gateway/DAPR registration exist with producer tests. Reclassify the stale matrix row from `needs-additive-api` to available-at-approved-identity before consumption; the remaining work is selected-identity acceptance, Parties adapter parity, and rollback, not another additive owner API. G7/G9 delivery remains absent: the tenant claim constant is not in the approved public Contracts surface, and `AggregateIdentity.IsValid(string)` and `UniqueIdHelper.IsValidUlid(string)` do not exist at the current pins.
- G8 is partial but unclosed: EventStore has audience-aware `WithJwtBearerSecurity`, generic `AddEventStoreGatewayClient`, and DAPR service-invocation wiring, but no owner-approved publish/no-secret parity and no independently selectable command/query/GDPR module clients. The current FrontComposer AppHost composes EventStore, Tenants, Parties, and `frontcomposer-ui`. Memories exposes the candidate `AddHexalithMemoriesSearchIndexServer(...)` Aspire helper, but FrontComposer does not consume it. No owner-approved packet yet proves explicit `parties-mcp`, standalone `parties-ui` disposition, optional Memories/sample parity, supported publish targets, or rollback.
- G11 remains unclosed. Current FrontComposer MCP resolves authenticated server context, but no approved outbound relay/downstream-credential surface, EventStore Admin deep-link builder, or bounded named-health capability primitive replaces the Parties-local paths.
- Commons HTTP and Builds no longer match the historical `available` identities in the matrix: current selections are Commons `2.29.0`/`f2b5f1b...` and Builds `b529b66...` (`v4.23.0-18-gb529b66`). The latest Builds delta changes only its Story 6.1 preservation-contract record; it does not refresh the 8.8 API receipt or consumer proof. Each row must be refreshed or its older exact identity deliberately selected before consumption.
- G12 publication selection is resolved, and the selected Commons `2.29.0` and Tenants `5.3.0` packages are published. Its recorded package-only Parties proof still used Commons `2.28.0` and Tenants `2.4.2`; the current Tenants root/checkout is `2cd7edf...` (`v5.3.0-3-g2cd7edf5`). That delta contains tenant UI/query lifecycle, accessibility/localization, tests, and submodule-pointer work, not a new G7/G9 receipt or current-version Parties parity. Rerun package-only restore/build and consumer parity before deletion without reopening the publication decision merely because versions advanced.

### Architecture and Scope Guardrails

- I1/I1a: keep the EventStore gateway-to-`/process` boundary and deny-by-default Dapr access control. The Parties AppHost is temporary rollback infrastructure until a platform AppHost proves parity.
- I3/I4: retain rollback code until parity and switch-back are exercised; consume only an owner-approved release or root-declared gitlink.
- I5/I6: preserve public Client, Contracts, Picker, AdminPortal, and ConsumerPortal compatibility plus `aggregateId == party_id` self-scope.
- I7/I8: preserve GDPR policy, protected-payload behavior, exports, processing records, certificates, and no-leak diagnostics even though Stories 8.7 and 8.9 own adjacent implementation.
- I12: preserve .NET 10, `.slnx`, Central Package Management, warnings-as-errors, xUnit v3/Microsoft Testing Platform, Shouldly, NSubstitute, bUnit, the current semantic-release/version-injection path, and root-declared submodules only.
- Do not absorb Story 8.6 projection/query mechanics, Story 8.7 crypto, Story 8.9 visible UI consolidation, Story 8.12 Zot publication, or Story 8.13 deployment-artifact retirement.
- The Story 8.3 G1/G2 degraded-response/Dapr-health row and owner router assign the work to 8.8, but the draft 8.8 spec does not include that row in its start gates or file map. Keep `DegradedResponseMiddleware` and Parties Dapr health checks local until architecture/product owners explicitly reconcile adoption versus deferral; do not silently delete them under “platform runtime concerns.”
- G2 has partial packaged delivery at EventStore 3.86.0 through `AddEventStoreDaprHealthChecks` and five public Dapr checks. It still differs from Parties check names/tags, failure statuses, optional checks, and product-specific readiness composition. G1 remains absent: EventStore has no replacement for the Parties GET-only degraded/stale response headers. Keep both local until the matrix records a narrow adapter/owner disposition plus exact parity.

### Current Implementation Facts to Preserve

- `HttpPartiesCommandClient` posts to `api/v1/commands`, generates Commons ULIDs, uses the server route ID as authority, validates enriched payload IDs fail-closed, propagates correlation, and reads bounded ProblemDetails. Shared envelopes must preserve those semantics.
- `HttpPartiesQueryClient` posts EventStore `SubmitQueryRequest` to `api/v1/queries`, preserves projection actor compatibility fields and request customization, and returns paging plus `ProjectionFreshnessMetadata`. Transport cleanup must not become Story 8.6 query-domain migration.
- Current EventStore `IEventStoreGatewayClient`, `EventStoreQueryResult<T>.Metadata`, `EventStoreGatewayException`, `AddEventStoreGatewayClient`, and `AddEventStoreDaprServiceInvocation` are candidate owner surfaces, not automatic replacements. Prove Parties' six freshness states across both `200` and `304`, typed outcomes, handler order, and fail-closed DAPR routing before adoption.
- Current Commons HTTP registration, correlation, and paging primitives are viable candidates, but `BoundedProblemDetailsReader` performs an unbounded stream parse with default JSON limits. Do not delete Parties byte/depth/string bounds unless an additive owner surface or a retained compatibility adapter proves the same limits.
- `PartiesClientServiceCollectionExtensions` validates an absolute HTTP/HTTPS base URL and tenant at registration and creates independent typed clients. Granular owner registration must compose deterministically with these module clients.
- `McpContextForwardingHandler` currently uses `TryAddWithoutValidation` and can append tenant/user values; `PartiesMcpRequestContext` can read raw headers and authorization. These are retained rollback files, not the target security model.
- `PartiesMcpTools` owns exactly five domain tools and extensive validation/mapping. Only generic context/result infrastructure may move; tool definitions and domain behavior stay.
- `AdminPortalEventStoreAdminLinks` preserves configured base paths and queries, but the replacement must add explicit scheme/user-info safety and typed unavailable outcomes.
- `PartiesAdminPortalApiClient.GetRichSearchCapabilityAsync` directly parses a `/health` response and currently can disclose exception type in degraded text. The replacement must bound transport/JSON, extract the named result, and return safe typed states without changing search behavior.
- `Hexalith.Parties.AppHost/Program.cs` currently models EventStore/admin, Parties/Tenants Dapr resources, explicit `parties-mcp`, standalone `parties-ui`, optional Memories/sample resources, local security, and Docker/Kubernetes/ACA publish targets. Its project, DAPR/Keycloak assets, launch settings, `aspire.config.json`, topology tests, and release-script coupling remain the rollback oracle until approved integrated-host parity.
- `Hexalith.Parties.Authentication` normalizes `tenants`, `tenant_id`, and `tid` to the EventStore tenant claim and is referenced by host, UI, solution, test, and CI inventory. Delete it only as one coherent, reversible G7/G9 migration.
- Root package authority has already moved to Builds and local MinVer/package-version duplication has been removed. `Directory.Build.props` still owns root discovery, source/package switches, warnings/package metadata, and analyzer filtering; `Directory.Build.targets` still carries narrow FrontComposer warning exceptions; `Directory.Packages.props` is the required import shim. A shared Builds import is not proof that every local rule is redundant.

### File Ownership and Change Boundaries

KEEP as Parties-owned behavior:

- `src/Hexalith.Parties.Client/HttpPartiesCommandClient.cs` and `HttpPartiesQueryClient.cs` domain routing/mapping portions
- `src/Hexalith.Parties.Mcp/Tools/PartiesMcpTools.cs` and the five tool contracts
- Parties `Contracts`, typed domain clients, domain UI, samples, workload source, GitHub CI, and container publication
- `src/Hexalith.Parties.AppHost` until integrated topology and rollback parity are proven

CONDITIONAL UPDATE/DELETE only after the named slice gate:

- Client: `Paging/PartiesPagedResultAdapter.cs`, `Abstractions/PartiesCommandResult.cs`, `PartiesClientException.cs`, local command/query envelope and error plumbing, `PartiesClientOptions.cs`, `Extensions/PartiesClientServiceCollectionExtensions.cs`, and the Client project dependency graph
- MCP: `McpContextForwardingHandler.cs`, `PartiesMcpRequestContext.cs`, `Program.cs`, `PartiesMcpHttpClientNames.cs`, `PartiesMcpOptions.cs`, the MCP project dependency graph, and generic portions of `Tools/PartiesMcpToolResult.cs`
- AdminPortal: `Services/AdminPortalEventStoreAdminLinks.cs`, only the capability-probe plumbing in `Services/PartiesAdminPortalApiClient.cs`, the public capability result/interface compatibility adapters, options/validation/registration, and the AdminPortal project dependency graph
- Authentication: `src/Hexalith.Parties.Authentication/**` plus Parties host/UI registrations, project/solution references, CI/package inventories, fitness rules, and replacement tests
- AppHost: `src/Hexalith.Parties.AppHost/**`, `aspire.config.json`, topology tests, and AppHost-dependent release scripting; retire them only after complete G8-C proof
- Build: `Directory.Build.props`, `Directory.Build.targets`, and `Directory.Packages.props` rules proven redundant against the exact Builds identity

Additional update/retirement inventory that must move atomically with its slice includes `Hexalith.Parties.slnx`, per-project `.csproj` references, `.github/workflows/ci.yml`, `.github/workflows/release.yml`, `scripts/test.ps1`, package validation/packing scripts, `scripts/publish-parties-containers.ps1`, `tests/README.md`, `RELEASE-CHECKLIST.md`, and the affected architecture/build/deployment documentation. The removed root `deploy/` tree belongs to completed Story 8.13 and is not recreated here.

Use this exact execution map when a gate becomes consumable. Every listed target is conditional; re-run `rg` for references immediately before editing and add any newly discovered companion to the same reviewed change.

| Independent gate | Exact Parties UPDATE candidates | KEEP / replacement boundary | Minimum isolated proof before deletion |
|---|---|---|---|
| Commons HTTP | `src/Hexalith.Parties.Client/Extensions/PartiesClientServiceCollectionExtensions.cs`, `PartiesClientOptions.cs`, `PartiesClientException.cs`, `Hexalith.Parties.Client.csproj`; the matching dependency-injection, exception, package, and fitness tests under `tests/Hexalith.Parties.Client.Tests` | Keep Parties routes, domain mapping, public interfaces, typed command/query clients, and the truly bounded error adapter; replace only selected registration, endpoint validation, correlation, and paging mechanics until Commons supplies equivalent byte/depth/string bounds | Exact Commons identity/API inventory, producer tests, source/package consumer builds, invalid URI/tenant cases, independent typed-client composition, cancellation, correlation, adversarial oversized/deep/long error input, and rollback |
| G6 EventStore client | `src/Hexalith.Parties.Client/HttpPartiesCommandClient.cs`, `HttpPartiesQueryClient.cs`, `Paging/PartiesPagedResultAdapter.cs`, `Abstractions/PartiesCommandResult.cs`, client project references; `HttpPartiesCommandClientTests.cs`, `HttpPartiesQueryClientTests.cs`, `DependencyInjectionTests.cs`, `ClientArchitecturalFitnessTests.cs`, and `ClientPackageTests.cs` | Keep `api/v1/commands`, `api/v1/queries`, domain request selection, public compatibility shapes, route-ID authority, and projection/query semantics owned by Story 8.6 | Exact EventStore identity/API inventory, six freshness states over `200` and `304`, paging, compatibility fields, request customizers, typed errors, handler order, source/package builds, real-call switch-back |
| G11 MCP relay | `src/Hexalith.Parties.Mcp/McpContextForwardingHandler.cs`, `PartiesMcpRequestContext.cs`, `PartiesMcpHttpClientNames.cs`, `PartiesMcpOptions.cs`, `Program.cs`, `Hexalith.Parties.Mcp.csproj`, and generic result plumbing in `Tools/PartiesMcpToolResult.cs`; matching MCP contract, dispatch, fitness, and project tests | Keep `Tools/PartiesMcpTools.cs`, `Tools/PartiesMcpToolNames.cs`, exactly five tool contracts, and all Parties validation/domain mapping | Exact relay and downstream-credential APIs, authenticated-principal sourcing, audience rejection, no token/API-key passthrough, replace-not-append headers, CR/LF/duplicate defenses, safe bounded failures/logs, cancellation, rollback |
| G11 Admin links | `src/Hexalith.Parties.AdminPortal/Services/AdminPortalEventStoreAdminLinks.cs`, related options/validator/registration in `Services/PartiesAdminPortalOptions.cs`, `PartiesAdminPortalOptionsValidator.cs`, and `Extensions/PartiesAdminPortalServiceCollectionExtensions.cs`; matching AdminPortal service and packaging tests | Keep Parties navigation semantics and typed unavailable compatibility; do not couple this deletion to health-capability delivery | Exact link-builder identity/API, scheme/user-info rejection, base-path/query and fragment behavior, single encoding for aggregate/stream/correlation values, typed unavailable outcome, rollback |
| G11 named-health capability | Capability-probe portions of `src/Hexalith.Parties.AdminPortal/Services/PartiesAdminPortalApiClient.cs`, `IPartiesAdminPortalApiClient.cs`, `AdminPortalRichSearchCapability.cs`, options/registration/project references; `PartiesAdminPortalApiClientTests.cs`, service-collection tests, and affected component tests | Keep Parties/Memories rich-search decisions and the three product states `Available`, `LocalOnly`, and `Degraded`; do not expose raw health payloads | Exact capability API, timeout/cancellation, response byte and JSON-depth limits, configured named-result extraction, malformed/oversized/failure cases, safe diagnostics, rollback |
| G7/G9 authentication | `src/Hexalith.Parties.Authentication/Hexalith.Parties.Authentication.csproj` and `PartiesClaimsTransformation.cs`; `src/Hexalith.Parties/Hexalith.Parties.csproj`, host registration in `Extensions/PartiesServiceCollectionExtensions.cs`, `src/Hexalith.Parties.UI/Hexalith.Parties.UI.csproj`, `Authentication/PartiesUiAuthorization.cs`, solution/CI/test inventory; authentication, host-composition, UI-composition, resolver, package, and fitness tests | Keep the complete local project and registrations as rollback until the public claim constant, transformation, aggregate-ID validation, and ULID validation are all delivered and host/UI parity is green | Exact EventStore/Commons identities and public APIs, all legacy/canonical claim combinations, malformed/multiple/idempotent cases, DI lifetime/order, host/UI authorization parity, public/package fitness, exercised switch-back |
| G8-A security | Security configuration in `src/Hexalith.Parties.AppHost/Program.cs`, `KeycloakRealms/hexalith-realm.json`, `Properties/launchSettings.json`, and affected host/UI authentication topology tests | Keep local audience, issuer, development-secret, Keycloak, ACL, and rollback configuration until the approved EventStore.Aspire surface proves parity | Exact owner identity/API, issuer/audience success and failure, local/Keycloak behavior, secret non-disclosure, deny-by-default ACLs, topology test, rollback |
| G8-B granular client registration | EventStore-client registration portions of `src/Hexalith.Parties.AppHost/Program.cs`; Parties Client/AdminPortal/MCP `.csproj` and registration files already named above; their DI and project-fitness tests | Keep independently selectable command, query, GDPR/admin, and MCP client registrations; never accept an all-or-nothing helper that creates duplicate or order-dependent registrations | Exact EventStore.Client API, every subset and combined-module registration, handler-chain order, duplicate/order tests, source/package builds, rollback |
| G8-C canonical topology | `src/Hexalith.Parties.AppHost/Program.cs`, `Hexalith.Parties.AppHost.csproj`, `DaprComponents/**`, `KeycloakRealms/hexalith-realm.json`, `Properties/launchSettings.json`, root `aspire.config.json`; `tests/Hexalith.Parties.IntegrationTests/HealthChecks/PartiesAspireTopologyCollection.cs`, `PartiesAspireTopologyFixture.cs`, `HealthEndpointE2ETests.cs`, all `tests/Hexalith.Parties.IntegrationTests/Topology/**`, and `tests/Hexalith.Parties.Tests/FitnessTests/AppHostTenantsTopologyTests.cs` | Keep the whole local AppHost as the rollback oracle until explicit `parties-mcp`, UI disposition, optional Memories/sample branches, dependencies, health, security, and publish targets are proven in the approved platform host | Exact owner/host identities, producer and Parties topology/security tests, Docker/Kubernetes/ACA publish output, operator evidence, real startup, switch-back; no production manifest creation or runtime deployment application |
| Builds | `Directory.Build.props`, `Directory.Build.targets`, `Directory.Packages.props`, `global.json`, `Hexalith.Parties.slnx`; `.github/workflows/ci.yml`, `.github/workflows/release.yml`, `.github/workflows/rc-gate.yml`; `scripts/test.ps1`, `check-no-warning-override.sh`, `gitlink-rc-gate.sh`, `msbuild_properties.py`, `pack-release-packages.py`, `validate-consumer-package-references.py`, `validate-nuget-packages.py`; `tests/Directory.Build.props`, `tests/README.md`, `RELEASE-CHECKLIST.md` | Keep every local rule that is not proven identical to the exact Builds selection. Builds supplies catalog/import/workflow primitives, but its generic props do not preserve Parties warnings-as-errors, exact semantic-release injection, source-mode/root probing, or every test rule | Line-by-line props/targets comparison, Debug source-mode restore/build/test, Release package-mode restore/build/test/pack/release, public/package and warning gates, CI/release dry proof, exact version propagation, rollback without warning suppression |
| G1/G2 runtime health | `src/Hexalith.Parties/Middleware/DegradedResponseMiddleware.cs`; `src/Hexalith.Parties/HealthChecks/DaprSidecarHealthCheck.cs`, `DaprStateStoreHealthCheck.cs`, `DaprPubSubHealthCheck.cs`, `PartiesHealthCheckExtensions.cs`; corresponding middleware/health tests and `tests/Hexalith.Parties.IntegrationTests/HealthChecks/HealthEndpointE2ETests.cs` | Keep all local middleware/checks unless the matrix explicitly assigns this consumption to 8.8 and an exact owner surface proves the complete contract | Owner/story disposition plus exact identity; degraded header/middleware, names/tags, state/pub-sub/config coverage, statuses, timeouts, end-to-end health, privacy, rollback |
| G12 package-only parity | `scripts/validate-consumer-package-references.py`, `scripts/validate-nuget-packages.py`, `scripts/pack-release-packages.py`, affected package project files, package tests, CI/release inventory | Keep the resolved publication decision and all current validation until the present Commons/Tenants/EventStore selection passes; this gate does not authorize another slice's deletion | Current-version package-only restore/build/test/pack, including Tenants 5.3.0's declared EventStore 3.85.1 dependency under CPM/transitive selection of 3.86.0; consumer dependency closure, package contents/public API, exact command/results in the matrix and test summary |
| Documentation and metadata companions | `_bmad-output/implementation-artifacts/story-8-3-platform-api-prerequisite-matrix.md`, `_bmad-output/implementation-artifacts/tests/test-summary.md`, `_bmad-output/project-context.md`, `README.md`, `docs/index.md`, `docs/project-overview.md`, `docs/architecture.md`, `docs/project-scan-report.json`, `docs/source-tree-analysis.md`, `docs/development-guide.md`, `docs/ci.md`, `docs/build-gate.md`, `docs/getting-started.md`, `docs/deployment-guide.md`, `docs/component-inventory.md`, `docs/api-contracts.md` | Preserve historical evidence while correcting stale MinVer/AppHost ownership claims; document only proven canonical surfaces and rollback paths | Same-change review with each activated gate, link/reference validation, no unsupported deployment claim, exact owner/version/commands/results/rollback recorded |

Never delete a whole file merely because it contains some generic code. Split or retain a compatibility adapter when the same file also owns Parties routing, public contracts, domain mapping, or rollback.

### Rollout and Rollback Design

For every slice, use the same order:

1. Owner approval, additive API, exact release/root pin, public API inventory, and producer tests land.
2. Parties consumes the shared path behind a compatibility adapter while the local path remains registered and testable.
3. Run local-versus-shared parity, negative security/bounds tests, package/public API tests, and the relevant topology or CI lane.
4. Switch the default, exercise real calls, then switch back to the retained path and prove rollback.
5. Restore forward, record evidence in the matrix and test summary, and delete only the individually proven local mechanics.

Do not combine first activation and deletion. Do not edit submodules in this story without explicit approval; producer changes belong in their owner repository and need their own reviewed delivery.

### Technical and Security Guidance

- Repository pins win. Use SDK `10.0.302`, `net10.0`, C# 14, current Central Package Management, warnings-as-errors, `-m:1`, and `HexalithPartiesPackageVersion` where a deterministic package version is required. Do not bundle framework, Aspire, MCP SDK, EventStore, or test-library upgrades into this cleanup.
- `TryAddWithoutValidation` explicitly bypasses header-value validation. The adopted relay must validate and replace identity headers rather than copy arbitrary input. [Microsoft `HttpHeaders.TryAddWithoutValidation`](https://learn.microsoft.com/en-us/dotnet/api/system.net.http.headers.httpheaders.tryaddwithoutvalidation?view=net-10.0)
- The MCP 2025-11-25 authorization specification requires resource indicators and server-side intended-audience validation; the current 2026-07-28 security guidance explicitly forbids token passthrough. Use a distinct downstream token/credential path; never pass through the inbound MCP token. [MCP authorization specification](https://modelcontextprotocol.io/specification/2025-11-25/basic/authorization), [MCP security best practices](https://modelcontextprotocol.io/docs/2026-07-28/tutorials/security/security_best_practices)
- ASP.NET Core health checks distinguish `Healthy`, `Degraded`, and `Unhealthy` and are designed for bounded external monitoring. Preserve the product's typed capability mapping, but do not expose raw health payloads or assume HTTP 200 means the named dependency is available. [ASP.NET Core health checks](https://learn.microsoft.com/en-us/aspnet/core/host-and-deploy/health-checks?view=aspnetcore-10.0)
- Current Aspire publishing is driven by AppHost model resources and registered pipeline steps; `aspire publish` emits target artifacts as a one-way handoff, while `aspire deploy` can remain a separate owner concern. Prove Docker/Kubernetes/ACA model parity in the approved platform AppHost rather than recreating the retired production manifests in Parties. [Aspire deployment model](https://aspire.dev/deployment/), [`aspire publish` reference](https://aspire.dev/reference/cli/commands/aspire-publish/)
- xUnit v3 projects are standalone Microsoft Testing Platform executables. Keep direct assembly execution for focused proof because a filtered solution command can silently provide incomplete evidence. [xUnit v3/MTP guidance](https://xunit.net/docs/getting-started/v3/microsoft-testing-platform)

### Previous Story and Git Intelligence

- Story 8.7 established the correct deletion discipline: routing or visible owner code is not approval; record exact provenance, halt at the gate, and keep the entire local rollback path.
- Recent root history centralized package authority in Builds, removed local MinVer/package-version duplication, expanded the Client package dependency allowlist, and synchronized submodules. Preserve those accepted changes; none independently closes G6/G8/G11/G7-G9.
- At final revalidation the root worktree was clean and all eight root-declared submodule checkouts were clean and matched their root gitlinks. Relative to the prior snapshot, only Builds (`b529b66...`) and Tenants (`2cd7edf...`) moved; EventStore, Commons, FrontComposer, and Memories did not. Revalidate immediately before implementation because synchronization alone neither selects the EventStore proof identity nor supplies owner/consumer parity.
- EventStore review history exposes two extra migration hazards: inbound bearer forwarding can append/conflict rather than replace, and DAPR routing is a separate opt-in handler. Require real handler-chain tests for conflicting existing headers, duplicates, CR/LF/whitespace credentials, missing registration, credential rotation/reload, and no sensitive logs.
- Only root-declared submodules may be initialized or updated. Never recurse into nested submodules.

### Testing and Validation Guidance

Build sequentially. Use `Debug` for source/project-reference validation and `Release` for package/CI validation. Run the relevant direct xUnit v3 executables after each build, then the repository lanes:

```bash
git ls-tree HEAD references/Hexalith.AI.Tools references/Hexalith.Builds references/Hexalith.Commons references/Hexalith.EventStore references/Hexalith.FrontComposer references/Hexalith.Memories references/Hexalith.PolymorphicSerializations references/Hexalith.Tenants
git submodule status -- references/Hexalith.AI.Tools references/Hexalith.Builds references/Hexalith.Commons references/Hexalith.EventStore references/Hexalith.FrontComposer references/Hexalith.Memories references/Hexalith.PolymorphicSerializations references/Hexalith.Tenants
rg -n "Client command/query|Tenant claims|Aspire|Commons HTTP|MCP, deep-link|Builds shared|Package publishing" _bmad-output/implementation-artifacts/story-8-3-platform-api-prerequisite-matrix.md

dotnet build Hexalith.Parties.slnx -c Debug -m:1 -p:UseHexalithProjectReferences=true -p:UseNuGetDeps=false -p:NuGetAudit=false -p:HexalithPartiesPackageVersion=1.0.0 --verbosity minimal
dotnet ./tests/Hexalith.Parties.Client.Tests/bin/Debug/net10.0/Hexalith.Parties.Client.Tests.dll
dotnet ./tests/Hexalith.Parties.Mcp.Tests/bin/Debug/net10.0/Hexalith.Parties.Mcp.Tests.dll
dotnet ./tests/Hexalith.Parties.AdminPortal.Tests/bin/Debug/net10.0/Hexalith.Parties.AdminPortal.Tests.dll
dotnet ./tests/Hexalith.Parties.Authentication.Tests/bin/Debug/net10.0/Hexalith.Parties.Authentication.Tests.dll
dotnet ./tests/Hexalith.Parties.Tests/bin/Debug/net10.0/Hexalith.Parties.Tests.dll
dotnet ./tests/Hexalith.Parties.Ci.Tests/bin/Debug/net10.0/Hexalith.Parties.Ci.Tests.dll

dotnet build Hexalith.Parties.slnx -c Release -m:1 -p:UseHexalithProjectReferences=false -p:UseNuGetDeps=true -p:NuGetAudit=false -p:HexalithPartiesPackageVersion=1.0.0 --verbosity minimal
dotnet ./tests/Hexalith.Parties.Client.Tests/bin/Release/net10.0/Hexalith.Parties.Client.Tests.dll
dotnet ./tests/Hexalith.Parties.Mcp.Tests/bin/Release/net10.0/Hexalith.Parties.Mcp.Tests.dll
dotnet ./tests/Hexalith.Parties.AdminPortal.Tests/bin/Release/net10.0/Hexalith.Parties.AdminPortal.Tests.dll
dotnet ./tests/Hexalith.Parties.Authentication.Tests/bin/Release/net10.0/Hexalith.Parties.Authentication.Tests.dll
dotnet ./tests/Hexalith.Parties.Tests/bin/Release/net10.0/Hexalith.Parties.Tests.dll
dotnet ./tests/Hexalith.Parties.Ci.Tests/bin/Release/net10.0/Hexalith.Parties.Ci.Tests.dll
python3 scripts/pack-release-packages.py artifacts/packages 1.0.0
python3 scripts/validate-nuget-packages.py artifacts/packages
python3 scripts/validate-consumer-package-references.py artifacts/packages --work-directory artifacts/consumer-package-smoke
pwsh scripts/test.ps1 -Lane unit
pwsh scripts/test.ps1 -Lane integration
pwsh scripts/test.ps1 -Lane topology
pwsh scripts/test.ps1 -Lane ci
bash scripts/check-no-warning-override.sh
npx --no-install commitlint --last --verbose
git diff --check
```

Add focused class runs for `HttpPartiesCommandClientTests`, `HttpPartiesQueryClientTests`, `DependencyInjectionTests`, MCP tool contract/dispatch/fitness, AdminPortal link/capability tests, claims transformation/composition, AppHost topology, platform prerequisite fitness, package/public API snapshots, and container-publication workflow. Run the full executable whenever class names or runner syntax change.

Manual/runtime evidence must cover all five MCP tools, malicious/duplicate identity headers, wrong token audience, missing downstream credential, no credential/identity logging, deep links, rich-search degradation, all six freshness/lifecycle states under both `200` and `304`, explicit `parties-mcp` and UI resource dispositions, security audiences, Dapr ACLs, and each supported publish target. Environment-limited lanes stay open.

### Project Structure Notes

- The only authorized consuming-repository edits are in Parties. Required producer APIs belong to Hexalith.EventStore, Hexalith.Commons, Hexalith.FrontComposer, or Hexalith.Builds and must arrive through separately reviewed owner work plus a root-declared gitlink or released package; this story authorizes no submodule source edits.
- The root architecture's older Parties-owned AppHost/deployment tree is a historical implementation baseline. The later Epic 8 spine governs 8.8: keep the Parties AppHost as rollback, move canonical orchestration to the approved platform owner, and keep production deployment application external.
- No UX artifact adds behavior for this story. Preserve the browser-to-BFF-to-EventStore boundary and existing UI states; visible FrontComposer/Fluent work belongs to 8.9.
- Planning currently contains Stories 8.12 and 8.13 despite the older `8.1-8.10` sequence statement. Do not broaden 8.8; leave sequence reconciliation to planning/8.10.

### References

- [Source: `_bmad-output/planning-artifacts/epics.md#Story-8.8-Client-MCP-AppHost-build-and-runtime-boundary-cleanup`]
- [Source: `_bmad-output/implementation-artifacts/spec-8-8-client-mcp-apphost-build-and-deploy-cleanup.md`]
- [Source: `_bmad-output/implementation-artifacts/spec-8-8-client-mcp-apphost-build-and-deploy-cleanup-3.md`]
- [Source: `_bmad-output/implementation-artifacts/spec-8-8-client-mcp-apphost-build-and-deploy-cleanup-4.md`]
- [Source: `_bmad-output/implementation-artifacts/epic-8-context.md`]
- [Source: `_bmad-output/implementation-artifacts/story-8-3-platform-api-prerequisite-matrix.md`]
- [Source: `_bmad-output/planning-artifacts/architecture/epic-8-domain-focus-2026-07-06/ARCHITECTURE-SPINE.md`]
- [Source: `_bmad-output/planning-artifacts/sprint-change-proposal-2026-07-16-g4-g11-frontcomposer-shared-primitives-routing.md`]
- [Source: `_bmad-output/planning-artifacts/sprint-change-proposal-2026-07-16-g7-g9-tenant-claims-ownership.md`]
- [Source: `_bmad-output/planning-artifacts/sprint-change-proposal-2026-07-16-g8-aspire-publish-helper-routing.md`]
- [Source: `_bmad-output/implementation-artifacts/8-7-data-protection-extraction.md`]
- [Source: `references/Hexalith.EventStore/_bmad-output/implementation-artifacts/1-20-owner-approved-parity-closure-proof-packet.md`]
- [Source: `references/Hexalith.EventStore/src/Hexalith.EventStore.Client/Registration/EventStoreServiceCollectionExtensions.cs`]
- [Source: `references/Hexalith.EventStore/src/Hexalith.EventStore.Aspire/HexalithEventStoreSecurityExtensions.cs`]
- [Source: `references/Hexalith.FrontComposer/src/Hexalith.FrontComposer.AppHost/Program.cs`]
- [Source: `_bmad-output/project-context.md`]
- [Source: `src/Hexalith.Parties.Client/HttpPartiesCommandClient.cs`]
- [Source: `src/Hexalith.Parties.Client/HttpPartiesQueryClient.cs`]
- [Source: `src/Hexalith.Parties.Client/Extensions/PartiesClientServiceCollectionExtensions.cs`]
- [Source: `src/Hexalith.Parties.Mcp/McpContextForwardingHandler.cs`]
- [Source: `src/Hexalith.Parties.Mcp/PartiesMcpRequestContext.cs`]
- [Source: `src/Hexalith.Parties.Mcp/Tools/PartiesMcpTools.cs`]
- [Source: `src/Hexalith.Parties.AdminPortal/Services/AdminPortalEventStoreAdminLinks.cs`]
- [Source: `src/Hexalith.Parties.AdminPortal/Services/PartiesAdminPortalApiClient.cs`]
- [Source: `src/Hexalith.Parties.AppHost/Program.cs`]
- [Source: `src/Hexalith.Parties.Authentication/PartiesClaimsTransformation.cs`]
- [Source: `Directory.Build.props`; `Directory.Build.targets`; `Directory.Packages.props`]

## Validation Summary

- Loaded the complete Epic 8 requirements, whole PRD and architecture, Epic 8 spine/context, draft 8.8 spec, Story 8.3 matrix, predecessor Story 8.7, EventStore Story 1.20 closure packet, persistent project contexts, current implementation/test surfaces, recent Git history, and current official MCP, ASP.NET Core, .NET HTTP, Aspire, and xUnit guidance.
- Checklist corrections applied and revalidated on 2026-07-31: kept the story honestly blocked; refreshed the root baseline and all eight root-declared gitlink/checkout identities after the latest synchronization; distinguished the exact approved EventStore identity from its unchanged current descendant; recorded the baseline commit-message policy failure without rewriting pushed history; split the work into twelve independent evidence gates; added an exact per-gate change/retention/proof map; prevented synchronized gitlinks or visible APIs from authorizing deletion; preserved tool/domain and full AppHost rollback ownership; added MCP token-passthrough/header-chain defenses and `200`/`304` lifecycle parity; reconciled the current semantic-release version path and Story 8.6 status metadata; expanded atomic retirement inventory; and required post-switch rollback plus exact evidence per deletion.
- No dependency upgrade, product feature, UI consolidation, production manifest, or submodule edit is authorized by this story.

## Dev Agent Record

### Agent Model Used

GPT-5 Codex

### Debug Log References

- 2026-07-16T04:07:47+02:00 - Selected requested story `8-8-client-mcp-apphost-build-and-deploy-cleanup` from sprint status (`backlog`).
- 2026-07-16T04:07:47+02:00 - Recorded root baseline `8644b1b1...` and exact root gitlinks for Builds, Commons, EventStore, FrontComposer, Memories, and Tenants.
- 2026-07-16T04:07:47+02:00 - Observed unrelated modified Builds, Memories, and Tenants checkouts; preserved them and used root gitlinks as approval provenance.
- 2026-07-16T04:07:47+02:00 - Confirmed Commons HTTP matches its available row, Builds does not, and G6/G8/G11/G7-G9 remain without consumable closure packets.
- 2026-07-16T04:07:47+02:00 - Confirmed Stories 8.6 and 8.7 remain blocked and halted before production, dependency, build-rule, or submodule edits.
- 2026-07-16T04:15:47+02:00 - Revalidated after concurrent root synchronization at `a8428bb3...`: Builds now root-pins `v4.18.7`/`87d76ba...` but still mismatches its matrix row; Tenants checkout drift remains user-owned.
- 2026-07-31T08:59:12+02:00 - Revalidated clean root `b592fb5d...`; Builds, Commons, EventStore, FrontComposer, Memories, and Tenants checkouts all exactly match their root gitlinks.
- 2026-07-31T08:59:12+02:00 - Confirmed EventStore Story 1.20 is owner-approved `available` only for exact source `fa2d1c9...` or its recorded proof artifacts; current Parties selection `v3.86.0`/`e4618d9...` does not match that identity.
- 2026-07-31T08:59:12+02:00 - Confirmed G5, G7/G9, G8, and G11 remain unclosed, and the Commons/Builds/G12 evidence rows are stale against current selections. No production, dependency, submodule, or build-rule edit was authorized.
- 2026-07-31T08:59:12+02:00 - Reconciled Story 8.6 automation metadata with its blocked body/sprint state and added the exact per-gate file, replacement, proof, and companion-document execution map requested by final quality review.
- 2026-07-31T15:30:00+02:00 - Revalidated root `ed007f8...` after the latest submodule synchronization: all eight root-declared checkouts are clean and match their gitlinks; Builds advanced to `b529b66...` and Tenants to `2cd7edf...`, while EventStore, Commons, FrontComposer, and Memories are unchanged. The new Builds/Tenants deltas do not deliver or approve the open 8.8 owner surfaces.
- 2026-07-31T15:30:00+02:00 - Reclassified G6 as delivered/available only at the exact Story 1.20 identity, recorded packaged partial G2 delivery, retained G1, G5, G7/G9, G8, and G11 gates, and rejected the current Commons `BoundedProblemDetailsReader` as true byte/depth/string-bound parity.
- 2026-07-31T15:45:08+02:00 - `npx --no-install commitlint --last --verbose` failed for baseline `ed007f8...` with `type-empty`, `subject-empty`, and `body-max-line-length`; recorded the pushed-main release-policy blocker for owner-governed disposition without amending history.
- 2026-09-06T16:34:00+02:00 - Course correction: Story 8.6 is `done`. Story 8.8 stays `blocked` on Story 8.7 plus each slice’s Story 8.3 row. Frozen key remains `8-8-client-mcp-apphost-build-and-deploy-cleanup`.
- 2026-12-01 - Revalidated Story 8.8 under Option A at Parties baseline `761655e80c89334f97defccf92e5a9ea40c63d9b` (zero edits to production code, package pins, build config, or submodule gitlinks). Authored and executed `_bmad-output/implementation-artifacts/tests/story-8-8-2026-12-01-761655e8/audit.py` (`--write` emits deterministic `audit.json`; bare read-only run verifies on-disk `audit.json` and exits `0`): verified all 11 clean `.gitmodules` pins matching `HEAD`, zero nested submodules (`--recursive` + all nested `.gitmodules` paths), evaluated MSBuild cohort properties (`msbuild-release.properties.json` and `msbuild-release-package-mode.properties.json`), CLI `6.9.1`, `net11.0`/SDK `11.0.100`, all 9 `Pending;` I20 rows, all 8.8 upstream gaps (G1/G2, G5/8.7 including `AzureKeyVault`/`release-packages.json`/owner `sprint-status.yaml`, G6, Commons HTTP unbounded `ReadAsStreamAsync`->`JsonDocument.ParseAsync` + `Guid.TryParse`, G7/G9, G8-A/B/C, G11-A/B/C across FrontComposer/Platform/Commons.Http, scoped PS05 `retirement-blocked` SM-3 `2027-02-05`, Builds parity deltas across `Hexalith.Build.props`, `Props/Directory.Packages.props`, `Props/ContainerProvenance.targets`, and `Props/Logging.Build.targets`), all 22 retained local files byte-identical to `761655e8`, and clean working tree plus zero diff since `761655e8` across all 12 protected paths. Recorded default `Hexalith.Parties.Standalone.slnx` failure (`RuntimeArtifacts:8` `'$(HexalithSourceMappingMode)' != 'package'` -> `Tenants/Directory.Build.targets(53,5)` rejecting `HexalithMcpCliVersion=5.0.1` vs `5.0.0`), full `Standalone.slnx` clean build under `-p:HexalithSourceMappingMode=package` (`0` warnings, `0` errors; `HexalithCommonsVersion=3.0.5` vs `3.0.4` default), clean default-cohort Release builds of all 7 retained test projects plus `src/Hexalith.Parties.AppHost` (`0` warnings, `0` errors), and all 7 direct xUnit v3 Release suites (`1,263/1,263`, `0` failed, `0` skipped: Server `315`, Mcp `94`, Aspire `9`, Client `347`, Authentication `12`, AdminPortal `362`, HealthChecks `124`), credited strictly to pinned packages. Kept `8-8: blocked`, `DW-98: open`, and `epic-8: done`.

- 2026-12-01 - Post-sync `3ec2ac29` cohort alignment and revalidation (Option A): bumped `Directory.Packages.props:27` `HexalithMcpCliVersion` `5.0.0 -> 5.0.2` and updated `StandaloneSolutionTests.cs` (`"90.5.1"`, non-collision/runtime-property/package-mode override assertions), `AspireRuntimePreparationTests.cs:720,743,765` (`"5.0.2"` / mock `"5.0.3"`), and `PackageCatalogFallbackTests.cs:18` (`"5.0.2"`). Verified all 11 clean root submodules matching `HEAD` with zero nested submodules, all 22 retained Story 8.8 files byte-identical, and all upstream 8.8 deletion gates still closed. Package-mode `Standalone.slnx` Release build passed `0/0`; default `Standalone.slnx` Release build passed `Tenants` (`e45bffcc`) `5.0.2` guard and stopped solely at upstream `Memories` `782660b4` `references/Hexalith.Memories/src/Hexalith.Memories.Server/Hosting/MemoriesServerServiceCollectionExtensions.cs(393,39): error CS0103: The name 'RedisClusterTopologyReader' does not exist in the current context`. Direct xUnit v3 Release suites passed `1,703/1,703` (`0` failed, `0` skipped) on both package-mode and default-cohort builds; the 11 packed `.nupkg` artifacts built on the `McpCli 5.0.2` cohort (`Commons 3.0.4`, `0.0.0-g12-verify`) passed the G12 pack/validate/consumer scripts while `ContractsPackageTests` verified `Hexalith.McpCli.Abstractions` in the fresh-pack `.nuspec`; `check-no-warning-override.sh` and CRLF `git diff --check` passed. Kept `8-8`/`8-7` `blocked`, `DW-98` `open`, `epic-8` `done`.
- 2026-12-01 - `74e9b5a1` / `edef0bc0` adoption (`Platform v2.16.0`, `Builds v6.12.1`, CLI `6.12.4`), `VG-1` & `BH-12` closure, and revalidation (Option B): updated `README.md:47` and `docs/getting-started.md:24,47` (`6.9.1 -> 6.12.4`, checksum permalink `91cb7cba -> dd4b4864bc44cdde05e9273b1654eeaef56befde`), appended `jpiquot`-authorized `validated-advance` sign-off rows for `Builds v6.12.1@dd4b4864...` and `Platform v2.16.0@2fb7672e...` in `.gitlink-signoff.tsv`, and updated `AppHostTenantsTopologyTests.LocalModuleToolMatchesSignedBuildsRelease` for compatible patch CLI (`Major`/`Minor` equal, `>= signedVersion`) with matching `HEAD` `Builds` SHA. Closed `VG-1` (`resolve_hexalith_mcp_cli_version` in `scripts/msbuild_properties.py`, exact `Hexalith.McpCli.Abstractions` validation in `scripts/validate-nuget-packages.py`, `scripts/verify-release-publication.py`, and `scripts/validate-consumer-package-references.py` with positive/negative C#/Python regressions) and `BH-12` (`.gitattributes` CRLF rule for `sprint-status.yaml` and `scripts/msbuild_properties.py`), and aligned 3 tests for concurrent `HEAD` `edef0bc0` (`EditMyProfilePageTests.cs`, `CommonsHttpRestoreRoutingTests.cs:151`, `StandaloneSolutionTests.cs`). Verified `AppHostTenantsTopologyTests` + `DocumentationFitnessTests` (`35/35`), `gitlink-rc-gate.sh` (`--worktree` + `--push-range d32170d8...`), `consumer_validation_cases.py` (`8/8`), package-mode `Standalone.slnx` Release build (`0/0`), direct xUnit v3 Release suites (`Ci.Tests` 5 classes `284`, `Parties.Tests` fitness/catalog `46` + `HealthChecks` `-failSkips` `124`, `Contracts` `271`, `Mcp` `94`, `Client` `347`, `Server` `315`, `AdminPortal` `357` pkg / `362` default, `Authentication` `12`, `Aspire` `9`, `ConsumerPortal` `129` pkg / `141` default), default-cohort 11-package G12 pack/validate/consumer scripts (`/tmp` cleaned), `check-no-warning-override.sh`, and plain `git diff --check`; default `Standalone.slnx` passes `Tenants` `5.0.2` and stops solely at upstream `Memories` `782660b4` `CS0103`. Kept `8-8`/`8-7` `blocked`, `DW-98` `open`, `epic-8` `done`.

### Completion Notes List

- Story 8.8 is context-complete as a guarded packet but remains blocked for production work by Story 8.7 and slice-specific owner/identity/parity prerequisites. Story 8.6 is `done`.
- EventStore G6 owner delivery is approved, but its exact approved identity is not selected by Parties; Commons HTTP and Builds also require matrix refresh against current identities and facet-level consumer parity.
- G5, G7/G9, G8, and G11 still require delivered/approved surfaces plus exact identities, Parties parity, and exercised rollback. Updating every root submodule removed checkout drift but did not close those evidence gates.
- The July documentation-only revalidation ran without product tests. YAML/front-matter, repository-state, Markdown integrity, link, File List, and diff checks are the applicable validation; the baseline commitlint gate is explicitly failing as recorded above.
- **2026-12-01 (Option A revalidation at `761655e8`):** Deterministic tamper-checked audit (`audit.py` / `audit.json`), evaluated MSBuild cohort properties (`msbuild-release.properties.json`, `msbuild-release-package-mode.properties.json`), verbatim default `Standalone.slnx` failure (`build-standalone-release.txt`) and `-p:HexalithSourceMappingMode=package` clean build (`build-standalone-package-mode-release.txt`, `0/0`, `Commons 3.0.5`), per-project default-cohort Release builds including `AppHost` (`build-projects-release.txt`, `0/0`), all 7 direct xUnit v3 Release suites (`1,263/1,263` passed, `0` failed, `0` skipped, XML + text outputs, credited strictly to pinned packages; expected HealthChecks test-host warnings triaged in `README.md`), and hygiene/Story 8.7 cross-checks (`check-no-warning-override.sh`, CRLF-aware `git diff --check`, untracked receipt whitespace check, Story 8.7 `audit.py`) recorded under `_bmad-output/implementation-artifacts/tests/story-8-8-2026-12-01-761655e8/`. Zero production, package-pin, build-config, or submodule-gitlink edits made; `8-8` stays `blocked`, `DW-98` stays `open`, `epic-8` stays `done`. Per-file EOL hygiene: new receipt files and existing CRLF tracking files use CRLF; pre-existing LF-only `8-8` and `deferred-work.md` preserve LF; xUnit `.xml` files are verbatim.

- **2026-12-01 (Post-sync `3ec2ac29` Option A alignment & revalidation):** Aligned `Directory.Packages.props:27` `HexalithMcpCliVersion` `5.0.0 -> 5.0.2` with `Tenants` `e45bffcc` (`v8.1.3-10`) and `Builds` `a22f775d` (`v6.12.3-8`) plus 3 test files (`StandaloneSolutionTests.cs`, `AspireRuntimePreparationTests.cs:720,743,765`, `PackageCatalogFallbackTests.cs:18`). Package-mode `Standalone.slnx` Release build `0/0`, direct xUnit v3 Release suites `1,703/1,703` (`0` failed, `0` skipped), 11 `.nupkg` artifacts built on the `McpCli 5.0.2` cohort (`Commons 3.0.4`) passing the G12 pack/validate/consumer scripts (with `ContractsPackageTests` verifying `Hexalith.McpCli.Abstractions` in the fresh-pack `.nuspec`), and `check-no-warning-override.sh` + CRLF `git diff --check` all exited `0`. Default `Standalone.slnx` passes `Tenants` `5.0.2` and stops only at upstream `Memories` `782660b4` `CS0103` (`RedisClusterTopologyReader`). Zero submodules, retained Story 8.8 files, or `tests/story-8-8-2026-12-01-761655e8/` modified; `8-8`/`8-7` stay `blocked`, `DW-98` stays `open`, `epic-8` stays `done`.
- **2026-12-01 (`74e9b5a1` / `edef0bc0` Option B adoption, `VG-1`/`BH-12` closure & revalidation):** Completed `Platform v2.16.0` / `Builds v6.12.1` / CLI `6.12.4` adoption across `README.md`, `docs/getting-started.md`, `jpiquot`-authorized `.gitlink-signoff.tsv` rows, and `AppHostTenantsTopologyTests.cs`; closed Parties-owned deferrals `VG-1` (enforcing `HexalithMcpCliVersion` / `Hexalith.McpCli.Abstractions` in `msbuild_properties.py`, `validate-nuget-packages.py`, `verify-release-publication.py`, and `validate-consumer-package-references.py` + C#/Python regressions) and `BH-12` (`.gitattributes` CRLF rule for `sprint-status.yaml`); and aligned 3 tests for `edef0bc0` (`EditMyProfilePageTests.cs`, `CommonsHttpRestoreRoutingTests.cs:151`, `StandaloneSolutionTests.cs`). All builds, fitness/RC-gate checks, Python/xUnit v3 suites, default-cohort 11-package G12 scripts, `check-no-warning-override.sh`, and plain `git diff --check` exited `0`; default `Standalone.slnx` stops solely at upstream `Memories` `782660b4` `CS0103`. Zero submodules, retained Story 8.8 local files, or `tests/story-8-8-2026-12-01-761655e8/` modified; `8-8`/`8-7` stay `blocked`, `DW-98` stays `open`, `epic-8` stays `done`.

### File List

**Created (2026-12-01 revalidation receipt)**

- `_bmad-output/implementation-artifacts/tests/story-8-8-2026-12-01-761655e8/audit.py`
- `_bmad-output/implementation-artifacts/tests/story-8-8-2026-12-01-761655e8/audit.json`
- `_bmad-output/implementation-artifacts/tests/story-8-8-2026-12-01-761655e8/README.md`
- `_bmad-output/implementation-artifacts/tests/story-8-8-2026-12-01-761655e8/msbuild-release.properties.json`
- `_bmad-output/implementation-artifacts/tests/story-8-8-2026-12-01-761655e8/msbuild-release-package-mode.properties.json`
- `_bmad-output/implementation-artifacts/tests/story-8-8-2026-12-01-761655e8/build-standalone-release.txt`
- `_bmad-output/implementation-artifacts/tests/story-8-8-2026-12-01-761655e8/build-standalone-package-mode-release.txt`
- `_bmad-output/implementation-artifacts/tests/story-8-8-2026-12-01-761655e8/build-projects-release.txt`
- `_bmad-output/implementation-artifacts/tests/story-8-8-2026-12-01-761655e8/check-no-warning-override.txt`
- `_bmad-output/implementation-artifacts/tests/story-8-8-2026-12-01-761655e8/git-diff-check.txt`
- `_bmad-output/implementation-artifacts/tests/story-8-8-2026-12-01-761655e8/dotnet/Hexalith.Parties.Server.Tests.xml`
- `_bmad-output/implementation-artifacts/tests/story-8-8-2026-12-01-761655e8/dotnet/Hexalith.Parties.Server.Tests.txt`
- `_bmad-output/implementation-artifacts/tests/story-8-8-2026-12-01-761655e8/dotnet/Hexalith.Parties.Mcp.Tests.xml`
- `_bmad-output/implementation-artifacts/tests/story-8-8-2026-12-01-761655e8/dotnet/Hexalith.Parties.Mcp.Tests.txt`
- `_bmad-output/implementation-artifacts/tests/story-8-8-2026-12-01-761655e8/dotnet/Hexalith.Parties.Aspire.Tests.xml`
- `_bmad-output/implementation-artifacts/tests/story-8-8-2026-12-01-761655e8/dotnet/Hexalith.Parties.Aspire.Tests.txt`
- `_bmad-output/implementation-artifacts/tests/story-8-8-2026-12-01-761655e8/dotnet/Hexalith.Parties.Client.Tests.xml`
- `_bmad-output/implementation-artifacts/tests/story-8-8-2026-12-01-761655e8/dotnet/Hexalith.Parties.Client.Tests.txt`
- `_bmad-output/implementation-artifacts/tests/story-8-8-2026-12-01-761655e8/dotnet/Hexalith.Parties.Authentication.Tests.xml`
- `_bmad-output/implementation-artifacts/tests/story-8-8-2026-12-01-761655e8/dotnet/Hexalith.Parties.Authentication.Tests.txt`
- `_bmad-output/implementation-artifacts/tests/story-8-8-2026-12-01-761655e8/dotnet/Hexalith.Parties.AdminPortal.Tests.xml`
- `_bmad-output/implementation-artifacts/tests/story-8-8-2026-12-01-761655e8/dotnet/Hexalith.Parties.AdminPortal.Tests.txt`
- `_bmad-output/implementation-artifacts/tests/story-8-8-2026-12-01-761655e8/dotnet/Hexalith.Parties.Tests.HealthChecks.xml`
- `_bmad-output/implementation-artifacts/tests/story-8-8-2026-12-01-761655e8/dotnet/Hexalith.Parties.Tests.HealthChecks.txt`

**Modified**

- `_bmad-output/implementation-artifacts/spec-8-8-client-mcp-apphost-build-and-deploy-cleanup.md`
- `_bmad-output/implementation-artifacts/8-8-client-mcp-apphost-build-and-deploy-cleanup.md`
- `_bmad-output/implementation-artifacts/story-8-3-platform-api-prerequisite-matrix.md`
- `_bmad-output/implementation-artifacts/deferred-work.md`
- `_bmad-output/implementation-artifacts/sprint-status.yaml`
- `_bmad-output/implementation-artifacts/tests/test-summary.md`

**Created (2026-12-01 post-sync `3ec2ac29` cohort alignment)**

- `_bmad-output/implementation-artifacts/spec-8-8-client-mcp-apphost-build-and-deploy-cleanup-3.md`

**Modified (2026-12-01 post-sync `3ec2ac29` cohort alignment)**

- `Directory.Packages.props`
- `tests/Hexalith.Parties.Ci.Tests/StandaloneSolutionTests.cs`
- `tests/Hexalith.Parties.Ci.Tests/AspireRuntimePreparationTests.cs`
- `tests/Hexalith.Parties.Tests/FitnessTests/PackageCatalogFallbackTests.cs`
- `_bmad-output/implementation-artifacts/8-8-client-mcp-apphost-build-and-deploy-cleanup.md`
- `_bmad-output/implementation-artifacts/story-8-3-platform-api-prerequisite-matrix.md`
- `_bmad-output/implementation-artifacts/deferred-work.md`
- `_bmad-output/implementation-artifacts/sprint-status.yaml`
- `_bmad-output/implementation-artifacts/tests/test-summary.md`

**Created (2026-12-01 `74e9b5a1` / `edef0bc0` adoption & `VG-1`/`BH-12` closure)**

- `_bmad-output/implementation-artifacts/spec-8-8-client-mcp-apphost-build-and-deploy-cleanup-4.md`

**Modified (2026-12-01 `74e9b5a1` / `edef0bc0` adoption & `VG-1`/`BH-12` closure)**

- `.gitattributes`
- `.gitlink-signoff.tsv`
- `README.md`
- `docs/getting-started.md`
- `scripts/msbuild_properties.py`
- `scripts/validate-nuget-packages.py`
- `scripts/verify-release-publication.py`
- `scripts/validate-consumer-package-references.py`
- `tests/Hexalith.Parties.Tests/FitnessTests/AppHostTenantsTopologyTests.cs`
- `tests/Hexalith.Parties.Ci.Tests/CommonsHttpRestoreRoutingTests.cs`
- `tests/Hexalith.Parties.Ci.Tests/ReleaseArtifactVerificationTests.cs`
- `tests/Hexalith.Parties.Ci.Tests/StandaloneSolutionTests.cs`
- `tests/Hexalith.Parties.Ci.Tests/consumer_validation_cases.py`
- `tests/Hexalith.Parties.Ci.Tests/release_artifact_cases.py`
- `tests/Hexalith.Parties.ConsumerPortal.Tests/Components/EditMyProfilePageTests.cs`
- `_bmad-output/implementation-artifacts/8-8-client-mcp-apphost-build-and-deploy-cleanup.md`
- `_bmad-output/implementation-artifacts/story-8-3-platform-api-prerequisite-matrix.md`
- `_bmad-output/implementation-artifacts/deferred-work.md`
- `_bmad-output/implementation-artifacts/sprint-status.yaml`
- `_bmad-output/implementation-artifacts/tests/test-summary.md`
