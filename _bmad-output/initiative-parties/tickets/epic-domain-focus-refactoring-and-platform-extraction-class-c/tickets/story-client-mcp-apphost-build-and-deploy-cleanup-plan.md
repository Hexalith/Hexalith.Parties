---
ticket: 8
type: "refactor"
title: "Client, MCP, AppHost, build, and runtime-boundary cleanup"
status: "blocked"
baseline_revision: "52e10cd07a437923103a9a7bf931d92645809132"
blocked_reason: "Upstream owner and adoption prerequisites remain open, including Story 8.7, replacement parity and switch-back, and legacy MCP retirement (DW-98)."
created: '2026-12-01'
route: 'oneshot'
review_loop_iteration: 0
baseline_commit: '52e10cd07a437923103a9a7bf931d92645809132'
story_key: '8-8-client-mcp-apphost-build-and-deploy-cleanup'
context:
  - '{project-root}/_bmad-output/initiative-parties/archive-v6/build-records/8-8-client-mcp-apphost-build-and-deploy-cleanup.md'
  - '{project-root}/_bmad-output/initiative-parties/tickets/epic-domain-focus-refactoring-and-platform-extraction-class-c/evidence/story-8-3-platform-api-prerequisite-matrix.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem.** Story 8.8 asks for `parties-mcp` startup in a canonical integrated host. Platform AD-11 excludes legacy proprietary MCP hosts from Platform compositions. The Parties owner has approved the McpCli verdict that blocks retirement of the legacy surface.

**Approach.** Record the conflict and the approvals still needed in the Story 8.8 intake and Story 8.3 matrix. Keep the existing acceptance criteria, deployment boundaries, and rollback paths while Story 8.7 and the independent Story 8.8 gates remain open.

</frozen-after-approval>

## Implementation Notes

- Added a G8-C decision note to the story and prerequisite matrix. Checked Platform AD-11 and McpCli's PS05 verdict at their exact committed gitlinks. Verified the decision references and Markdown anchors.
- The Parties AppHost evaluated to `net11.0`, EventStore 5.8.0 with no EventStore
  source override, Commons 3.0.5, Tenants 8.1.2, FrontComposer 6.4.0, Memories 4.1.5,
  and McpCli 5.0.1 in Release package mode. Runtime parity remains pending.

  ```bash
  dotnet msbuild src/Hexalith.Parties.AppHost/Hexalith.Parties.AppHost.csproj -nologo \
    -p:Configuration=Release -p:UseHexalithProjectReferences=false -p:UseNuGetDeps=true \
    -p:HexalithSourceMappingMode=package \
    -getProperty:TargetFramework,HexalithEventStoreVersion,HexalithEventStoreFromSource,HexalithCommonsVersion,HexalithTenantsVersion,HexalithFrontComposerVersion,HexalithMemoriesVersion,HexalithMcpCliVersion
  ```

- This is a prerequisite record. The production implementation stays gated, and the sprint ledger continues to show Stories 8.7 and 8.8 blocked and DW-98 open. Verified the documentation changes with `git diff --check`.

## Review Triage Log

- Medium, patched. The story now records the scope of the owner verdict and cites the separate AD-11 compatibility conditions through PS05.
- Medium, patched. The matrix records the separate classification and exposure gate and the required evidence on both heads from PS05.
- Medium, patched. The matrix identifies the Platform-owned composition and FrontComposer.AppHost's sample status, and links the old routing proposal to the current decision.
- Low, patched. The receipt includes the exact package-mode MSBuild invocation and the resolved values.

## Acceptance criteria from the v6 epic breakdown

As a maintainer,
I want remaining non-domain plumbing to move to the appropriate shared surface,
so that Parties packages and runtime-boundary assets describe only Parties-owned behavior.

**Given** replacement shared APIs exist
**When** this story completes
**Then** command envelopes, paging/freshness models, ProblemDetails scrubbing,
client registration validation, MCP context/result plumbing, AppHost security/module
helpers, build-root probing, and platform-owned runtime concerns are adopted from
their owning modules.

**And** before Parties-local HTTP or build-root helpers are replaced, the Commons
HTTP and Builds shared props/targets rows record and match the exact package releases
or root gitlinks being consumed.

**And** runtime deployment orchestration remains outside this repository while this
repository retains workload source, GitHub Actions CI, and Parties-owned container
publication support. The current Parties AppHost remains only as a migration and
rollback surface until canonical integrated topology is proven in
FrontComposer.AppHost or an approved platform AppHost; it is then retired.

**And** the G8 AppHost/client slice does not start until EventStore.Aspire owns an
approved audience-aware JWT surface or documented
`WithJwtBearerSecurity(..., audience)` replacement, EventStore.Client owns granular
typed-client registration that preserves module clients, and the platform AppHost
owner records exact reusable-library and FrontComposer source/host identities,
producer/consumer evidence, rollback, and an explicit disposition for
`parties-mcp`, standalone `parties-ui` versus `frontcomposer-ui`, and
Docker/Kubernetes/ACA publish-target behavior.

**And** public package compatibility, MCP tool contracts, AppHost topology, and
operator docs remain stable or intentionally versioned.

## Prior builds

### 8-8-client-mcp-apphost-build-and-deploy-cleanup

[Original record](../../../archive-v6/build-records/8-8-client-mcp-apphost-build-and-deploy-cleanup.md)

```yaml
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
```

# Story 8.8: Client, MCP, AppHost, build, and runtime-boundary cleanup

Status: blocked

<!-- The implementation packet is complete enough for workflow intake. Parties production migration is hard-gated by the authoritative Epic 8 sequence and by the independently governed Story 8.3 G6, G7/G9, G8, G11, Commons HTTP, and Builds rows. -->

## G8-C topology decision needed

Story 8.8 remains blocked by [Story 8.7](../../../archive-v6/build-records/8-7-data-protection-extraction.md)
and the independent gates in the [Story 8.3 matrix](../evidence/story-8-3-platform-api-prerequisite-matrix.md#g8-c-platform-topology-and-parties-mcp).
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
`../tests/story-8-8-2026-12-01-761655e8/`. All 11 root-declared `.gitmodules`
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
  `_bmad-output/initiative-parties/archive-v6/sprint-status.yaml` (and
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
  [Story 8.3 74e9b5a1/edef0bc0 recheck](../evidence/story-8-3-platform-api-prerequisite-matrix.md#story-88-platform-v2160--builds-v6121--cli-6124-adoption-and-recheck--2026-12-01-74e9b5a1--edef0bc0)
  and [test-summary.md](../../../tests/test-summary.md#story-88-platform-v2160--builds-v6121--cli-6124-adoption-g12-mcpcli-hardening-and-revalidation--2026-12-01-parties-74e9b5a1--edef0bc0).

## Post-sync cohort alignment and revalidation — 2026-12-01 (3ec2ac29)

**Status remains blocked (`DW-98` open, `epic-8` done, Story 8.7 blocked).**
Revalidated after submodule sync `3ec2ac29d6dc78e4d25e706e964176ae071a8f8b`
(Option A: align `Directory.Packages.props:27` `HexalithMcpCliVersion` `5.0.0 -> 5.0.2`
and regression tests, with zero edits to submodules, the 22 retained Story 8.8
local files, or `../tests/story-8-8-2026-12-01-761655e8/`). All 11 root-declared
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
  [Story 8.3 3ec2ac29 recheck](../evidence/story-8-3-platform-api-prerequisite-matrix.md#story-88-post-sync-cohort-alignment-and-recheck--2026-12-01-3ec2ac29)
  and [test-summary.md](../../../tests/test-summary.md#story-88-post-sync-cohort-alignment-and-revalidation--2026-12-01-parties-3ec2ac29).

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
[Story 8.3 recheck](../evidence/story-8-3-platform-api-prerequisite-matrix.md#story-88-runtime-boundary-recheck--2026-12-01)
and the [reproducible 2026-12-01 receipt](../tests/story-8-8-2026-12-01-761655e8/README.md).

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
The [Story 8.3 recheck](../evidence/story-8-3-platform-api-prerequisite-matrix.md#story-88-runtime-boundary-recheck--2026-11-27)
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
[Local xUnit receipts](../../../../../TestResults/dw-168-100-58-99-98-2026-11-27/)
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
12. Given Epic 8 is Class C post-MVP maintenance with zero new PRD functional coverage, when any 8.8 slice completes, then public packages, the five MCP tools, topology, gateway routes, self-scoped authorization, UI behavior, operator documentation, logging/telemetry privacy, and rollback remain stable or are intentionally versioned. Exact commands and results are recorded in the prerequisite matrix and `_bmad-output/initiative-parties/tests/test-summary.md` before corresponding local code is deleted.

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
  - [ ] Update the corresponding matrix row and `_bmad-output/initiative-parties/tests/test-summary.md` with exact owner, release/root identity, commands, results, environment limits, deletion list, and exercised rollback before deleting local code.
  - [ ] Run `git diff --check` and update sprint status only to the state the evidence supports.

## Dev Notes

### Story Classification and July 2026 Baseline

- Epic 8 is Class C post-MVP maintenance with zero new PRD functional coverage. Story 8.8 changes ownership and plumbing, not product features. [Source: `_bmad-output/initiative-parties/archive-v6/epics.md#Story-8.8-Client-MCP-AppHost-build-and-runtime-boundary-cleanup`]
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
| Documentation and metadata companions | `_bmad-output/initiative-parties/tickets/epic-domain-focus-refactoring-and-platform-extraction-class-c/evidence/story-8-3-platform-api-prerequisite-matrix.md`, `_bmad-output/initiative-parties/tests/test-summary.md`, `_bmad-output/project-context.md`, `README.md`, `docs/index.md`, `docs/project-overview.md`, `docs/architecture.md`, `docs/project-scan-report.json`, `docs/source-tree-analysis.md`, `docs/development-guide.md`, `docs/ci.md`, `docs/build-gate.md`, `docs/getting-started.md`, `docs/deployment-guide.md`, `docs/component-inventory.md`, `docs/api-contracts.md` | Preserve historical evidence while correcting stale MinVer/AppHost ownership claims; document only proven canonical surfaces and rollback paths | Same-change review with each activated gate, link/reference validation, no unsupported deployment claim, exact owner/version/commands/results/rollback recorded |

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

- [Source: `_bmad-output/initiative-parties/archive-v6/epics.md#Story-8.8-Client-MCP-AppHost-build-and-runtime-boundary-cleanup`]
- [Source: `_bmad-output/initiative-parties/archive-v6/build-records/spec-8-8-client-mcp-apphost-build-and-deploy-cleanup.md`]
- [Source: `_bmad-output/initiative-parties/archive-v6/build-records/spec-8-8-client-mcp-apphost-build-and-deploy-cleanup-3.md`]
- [Source: `_bmad-output/initiative-parties/archive-v6/build-records/spec-8-8-client-mcp-apphost-build-and-deploy-cleanup-4.md`]
- [Source: `_bmad-output/initiative-parties/archive-v6/epic-8-context.md`]
- [Source: `_bmad-output/initiative-parties/tickets/epic-domain-focus-refactoring-and-platform-extraction-class-c/evidence/story-8-3-platform-api-prerequisite-matrix.md`]
- [Source: `_bmad-output/initiative-parties/architecture/epic-8-domain-focus-2026-07-06/epic-8-domain-focus-2026-07-06.md`]
- [Source: `_bmad-output/initiative-parties/sprint-change-proposal-2026-07-16-g4-g11-frontcomposer-shared-primitives-routing/sprint-change-proposal-2026-07-16-g4-g11-frontcomposer-shared-primitives-routing.md`]
- [Source: `_bmad-output/initiative-parties/sprint-change-proposal-2026-07-16-g7-g9-tenant-claims-ownership/sprint-change-proposal-2026-07-16-g7-g9-tenant-claims-ownership.md`]
- [Source: `_bmad-output/initiative-parties/sprint-change-proposal-2026-07-16-g8-aspire-publish-helper-routing/sprint-change-proposal-2026-07-16-g8-aspire-publish-helper-routing.md`]
- [Source: `_bmad-output/initiative-parties/archive-v6/build-records/8-7-data-protection-extraction.md`]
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
- 2026-12-01 - Revalidated Story 8.8 under Option A at Parties baseline `761655e80c89334f97defccf92e5a9ea40c63d9b` (zero edits to production code, package pins, build config, or submodule gitlinks). Authored and executed `_bmad-output/initiative-parties/tickets/epic-domain-focus-refactoring-and-platform-extraction-class-c/tests/story-8-8-2026-12-01-761655e8/audit.py` (`--write` emits deterministic `audit.json`; bare read-only run verifies on-disk `audit.json` and exits `0`): verified all 11 clean `.gitmodules` pins matching `HEAD`, zero nested submodules (`--recursive` + all nested `.gitmodules` paths), evaluated MSBuild cohort properties (`msbuild-release.properties.json` and `msbuild-release-package-mode.properties.json`), CLI `6.9.1`, `net11.0`/SDK `11.0.100`, all 9 `Pending;` I20 rows, all 8.8 upstream gaps (G1/G2, G5/8.7 including `AzureKeyVault`/`release-packages.json`/owner `sprint-status.yaml`, G6, Commons HTTP unbounded `ReadAsStreamAsync`->`JsonDocument.ParseAsync` + `Guid.TryParse`, G7/G9, G8-A/B/C, G11-A/B/C across FrontComposer/Platform/Commons.Http, scoped PS05 `retirement-blocked` SM-3 `2027-02-05`, Builds parity deltas across `Hexalith.Build.props`, `Props/Directory.Packages.props`, `Props/ContainerProvenance.targets`, and `Props/Logging.Build.targets`), all 22 retained local files byte-identical to `761655e8`, and clean working tree plus zero diff since `761655e8` across all 12 protected paths. Recorded default `Hexalith.Parties.Standalone.slnx` failure (`RuntimeArtifacts:8` `'$(HexalithSourceMappingMode)' != 'package'` -> `Tenants/Directory.Build.targets(53,5)` rejecting `HexalithMcpCliVersion=5.0.1` vs `5.0.0`), full `Standalone.slnx` clean build under `-p:HexalithSourceMappingMode=package` (`0` warnings, `0` errors; `HexalithCommonsVersion=3.0.5` vs `3.0.4` default), clean default-cohort Release builds of all 7 retained test projects plus `src/Hexalith.Parties.AppHost` (`0` warnings, `0` errors), and all 7 direct xUnit v3 Release suites (`1,263/1,263`, `0` failed, `0` skipped: Server `315`, Mcp `94`, Aspire `9`, Client `347`, Authentication `12`, AdminPortal `362`, HealthChecks `124`), credited strictly to pinned packages. Kept `8-8: blocked`, `DW-98: open`, and `epic-8: done`.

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

### spec-8-8-client-mcp-apphost-build-and-deploy-cleanup-2

[Original record](../../../archive-v6/build-records/spec-8-8-client-mcp-apphost-build-and-deploy-cleanup-2.md)

```yaml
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
```

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Default package-mode Release restore/build of `Hexalith.Parties.Standalone.slnx` fails in `tests/Hexalith.Parties.RuntimeArtifacts` -> `references/Hexalith.Tenants` (`a8a1c272`, `v8.1.2-1`) on two default-catalog cohort mismatches in `Directory.Packages.props`: (1) `HexalithMcpCliVersion` is omitted, falling through to `Builds`'s `5.0.1` while `Tenants/Directory.Build.targets:53-54` requires `5.0.0`; and (2) `HexalithTenantsVersion` is pinned to `8.1.1` while `Tenants` `v8.1.2-1` references `TenantAccessStateMalformedRejection` from `Hexalith.Tenants.Contracts` `8.1.2` (already published and already `Builds`'s default). In addition, the consumer-only G12 package pack/validate action item (`sprint-status.yaml:341-348`) still references stale `Commons 2.29.0 / Tenants 5.3.0`.

**Approach:** Pin `HexalithMcpCliVersion` to `5.0.0` and align `HexalithTenantsVersion` to `8.1.2` under the default catalog in `Directory.Packages.props` (matching the existing peer-family pin pattern and keeping `validate-aspire-runtime-cohort.py`'s root-vs-host family invariant intact), update the two fallback assertions in `AspireRuntimePreparationTests.cs` (`716`, `759`), add focused regression tests in `StandaloneSolutionTests.cs`, verify the full 48/48 default `Standalone.slnx` Release build plus the existing G12 pack/validate/consumer scripts on the current cohort, and close the open consumer G12 tracker row concisely without creating a new audit bundle.

**Accepted decision — 2026-12-01 (Option B, minimal + Option 1 Tenants alignment):** Fix the consumer-owned default `Standalone.slnx` Release restore/compile cohort (`HexalithMcpCliVersion=5.0.0`, `HexalithTenantsVersion=8.1.2`, zero submodule edits) and refresh consumer-only G12 pack/validate evidence on the current pinned cohort. Keep Story 8.8 `blocked`, `DW-98` `open`, `epic-8` `done`, and all 22 retained local Story 8.8 files untouched.

## Boundaries & Constraints

**Always:** Keep explicit caller properties (`-p:HexalithMcpCliVersion=...`) and alternate caller catalogs (`Hexalith1BuildPackageProps`) authoritative over the default pin. Preserve root-only submodules (zero nested submodule init), `.slnx`, CPM, warning gates (`scripts/check-no-warning-override.sh`), CRLF line endings per `.editorconfig`, and exact cohort attribution in tracker receipts. Keep Story 8.8 `blocked`, `8-7` `blocked`, `DW-98` `open`, and `epic-8` `done`.

**Never:** Edit any submodule checkout, submodule gitlink, upstream repository, or any of the 22 retained Story 8.8 local runtime files (`Client`, `Mcp`, `AdminPortal`, `Authentication`, `AppHost`, `Host G1/G2`). Never weaken `Tenants`'s cohort guard, disable warnings/audits, alter historical `../tests/story-8-8-2026-12-01-761655e8/` receipts, or generate a redundant new audit bundle.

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
- Closed the consumer G12 refresh action item in `sprint-status.yaml` and recorded concise dated evidence in `story-8-3-platform-api-prerequisite-matrix.md` and `../../../tests/test-summary.md`, keeping `8-8: blocked`, `8-7: blocked`, `DW-98: open`, `epic-8: done`, and all 22 retained Story 8.8 files and submodules untouched (note: external workspace drift on `references/Hexalith.EventStore` `72f56708..3002da87` was preserved untouched).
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

### spec-8-8-client-mcp-apphost-build-and-deploy-cleanup-3

[Original record](../../../archive-v6/build-records/spec-8-8-client-mcp-apphost-build-and-deploy-cleanup-3.md)

```yaml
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
```

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Submodule sync `3ec2ac29` updated 8 root submodules (`Builds` `a22f775d`, `CiCd` `6eb831c7`, `EventStore` `d118c1f86`, `FrontComposer` `51e91eb6`, `McpCli` `07b52cd0`, `Memories` `782660b4`, `Platform` `1fe5be5e`, `Tenants` `e45bffcc`). All upstream Story 8.8 deletion gates (G5/8.7, G1/G2, G6, G7/G9, G8-A/B/C, G11-A/B/C & PS05, Commons HTTP, Builds parity) remain closed, while two regressions broke default `Hexalith.Parties.Standalone.slnx` Release build: (1) `Tenants` `e45bffcc` (`v8.1.3-10`) and `Builds` `a22f775d` require `HexalithMcpCliVersion=5.0.2`, breaking Parties' `5.0.0` pin (`Directory.Packages.props:27`) and `StandaloneSolutionTests`; (2) `Memories` `782660b4` (post-`v4.1.5`) calls `RedisClusterTopologyReader` in `Memories.Server`, absent from published `Hexalith.Memories.ServiceDefaults` `4.1.4`/`4.1.5`, failing `CS0103` under `RuntimeArtifacts`'s `MemoriesPublishedHostedTestProfile=true`.

**Approach:** Align Parties' default `HexalithMcpCliVersion` pin (`5.0.0 -> 5.0.2`) and CI/catalog regression tests, verify package-mode `Standalone.slnx`, retained Release test suites, and consumer G12 pack/validate scripts on `McpCli 5.0.2`, and record the `3ec2ac29` closed-gate revalidation plus the verbatim upstream `Memories` `CS0103` blocker while keeping `8-8`/`8-7` `blocked`, `DW-98` `open`, `epic-8` `done`, and all 22 retained local Story 8.8 files and submodules untouched.

**Accepted decision — 2026-12-01 (Option A):** Re-align `HexalithMcpCliVersion` (`5.0.0 -> 5.0.2`) in Parties, update affected tests, re-verify package-mode build, retained suites, and G12 scripts, and record `3ec2ac29` closed-gate revalidation plus the upstream `Memories` `782660b4` `CS0103` hosted-build blocker with zero submodule edits.

## Boundaries & Constraints

**Always:** Keep `-p:HexalithMcpCliVersion` and alternate `Hexalith1BuildPackageProps` catalogs authoritative. Preserve root-only submodules, `.slnx`, CPM, warning gates, CRLF endings, and exact cohort/SHA receipts. Keep `8-8`/`8-7` `blocked`, `DW-98` `open`, `epic-8` `done`.

**Never:** Edit submodules, gitlinks, upstream repos, or the 22 retained Story 8.8 files. Never weaken `Tenants`'s guard or `validate-aspire-runtime-cohort.py`'s package-type check (`Memories.ServiceDefaults`). Never alter `../tests/story-8-8-2026-12-01-761655e8/` or claim default `RuntimeArtifacts` builds cleanly while `Memories` `782660b4` fails `CS0103`.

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
- [x] Tracking ledgers (`8-8-*.md`, `sprint-status.yaml`, `story-8-3-*.md`, `deferred-work.md`, `../../../tests/test-summary.md`) -- record `3ec2ac29` revalidation, `5.0.2` pin, and `Memories` `CS0103` blocker; keep `8-8`/`8-7` `blocked`, `DW-98` `open`, `epic-8` `done`.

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
- Zero submodules, retained Story 8.8 local files (`22/22` byte-identical), or `../tests/story-8-8-2026-12-01-761655e8/` files were modified. `8-8`/`8-7` remain `blocked`, `DW-98` remains `open`, `epic-8` remains `done`.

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
| BH-5 | blind-hunter | `_bmad-output/initiative-parties/tests/test-summary.md:3148-3162` | `medium` | `patch` | Verified: `test-summary.md` omits the exact default-cohort build command used before default-cohort test runs and `--no-build` G12 packing; add reproducible command (spec-edit portion rejected per review rules). |
| BH-6 | blind-hunter | `spec-8-8-client-mcp-apphost-build-and-deploy-cleanup-3.md:57,83` | `low` | `reject` | Rejected per review rules: fix is solely to edit this build's spec. |
| BH-7 | blind-hunter | `_bmad-output/initiative-parties/archive-v6/build-records/8-8-client-mcp-apphost-build-and-deploy-cleanup.md:11-35` | `medium` | `patch` | Verified: YAML frontmatter still records `761655e8` and pre-sync SHAs for all 8 updated submodules, contradicting the `3ec2ac29` revalidation body below. |
| BH-8 | blind-hunter | `_bmad-output/initiative-parties/archive-v6/build-records/8-8-client-mcp-apphost-build-and-deploy-cleanup.md:426,537` | `low` | `patch` | Verified: `spec-8-8-...-3.md` is listed under `Modified` instead of `Created` and omitted from `### References`; trivial doc fix. |
| BH-9 | blind-hunter | `_bmad-output/initiative-parties/tickets/epic-domain-focus-refactoring-and-platform-extraction-class-c/evidence/story-8-3-platform-api-prerequisite-matrix.md:1952-1960` | `medium` | `patch` | Verified: `Builds shared props/targets` and sibling 8.8 matrix rows stop at `761655e8`/`post-cdd7691f` without reflecting `Builds a22f775d` or the new `Memories 782660b4` `CS0103` default-mode breakage; append concise `3ec2ac29` cross-references. |
| BH-10 | blind-hunter | `_bmad-output/initiative-parties/deferred-work.md` | `medium` | `defer` | Verified: upstream `Memories 782660b4` `CS0103` default-build blocker has no dedicated structured tracking item outside comments/DW-98; record as a deferred-work entry. |
| BH-11 | blind-hunter | `8-8-*.md:78`, `story-8-3-*.md:1881`, `test-summary.md:3151` | `low` | `patch` | Verified: verbatim error lines embed `/home/administrator/projects/hexalith/parties/references/Hexalith.Memories/...`; normalize to repo-relative `references/Hexalith.Memories/...` (spec-edit portion rejected per review rules). |
| BH-12 | blind-hunter | `.gitattributes` / `_bmad-output/initiative-parties/archive-v6/sprint-status.yaml` | `low` | `defer` | Verified: pre-existing `.gitattributes` omission causes plain `git diff --check` (without `-c core.whitespace=...,cr-at-eol`) to flag CRLF lines in `sprint-status.yaml`; pre-existing config gap not introduced by this story. |

## Verification

**Commands:**
- `dotnet build Hexalith.Parties.Standalone.slnx --configuration Release -p:UseHexalithProjectReferences=false -p:UseNuGetDeps=true -p:HexalithSourceMappingMode=package -m:1` -- expected: exit 0, 0/0.
- `dotnet build Hexalith.Parties.Standalone.slnx --configuration Release -p:UseHexalithProjectReferences=false -p:UseNuGetDeps=true -m:1` -- expected: passes `Tenants` guard; stops only at `Memories.Server` `CS0103`.
- Direct xUnit v3 Release runs: `Ci.Tests` (3 targeted classes), `Contracts`, `Mcp`, `Client`, `Server`, `AdminPortal`, `Authentication`, `Aspire`, `Parties.Tests` (catalog/version classes) -- expected: 0 failures.
- `python3 scripts/pack-release-packages.py /tmp/parties-g12-pack 0.0.0-g12-verify && python3 scripts/validate-nuget-packages.py /tmp/parties-g12-pack && python3 scripts/validate-consumer-package-references.py /tmp/parties-g12-pack --work-directory /tmp/parties-g12-consumer` (clean `/tmp` after) -- expected: exit 0.
- `bash scripts/check-no-warning-override.sh && git -c core.whitespace=blank-at-eol,blank-at-eof,space-before-tab,cr-at-eol diff --check` -- expected: exit 0.

### spec-8-8-client-mcp-apphost-build-and-deploy-cleanup-4

[Original record](../../../archive-v6/build-records/spec-8-8-client-mcp-apphost-build-and-deploy-cleanup-4.md)

```yaml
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
```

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

**Never:** Edit submodules, gitlinks, upstream repos, `../tests/story-8-8-2026-12-01-761655e8/`, or the 22 retained Story 8.8 files. Never rewrite git history unless explicitly asked, weaken `Tenants`/`validate-aspire-runtime-cohort.py` guards, or claim default `RuntimeArtifacts` builds cleanly while `Memories` `782660b4` fails `CS0103`.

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
- `.gitattributes` -- add `_bmad-output/initiative-parties/archive-v6/sprint-status.yaml whitespace=blank-at-eol,blank-at-eof,space-before-tab,cr-at-eol`.
- `_bmad-output/implementation-artifacts/{8-8-client-mcp-apphost-build-and-deploy-cleanup.md,sprint-status.yaml,story-8-3-platform-api-prerequisite-matrix.md,deferred-work.md,tests/test-summary.md}` -- `74e9b5a1` closed-gate receipts & closure of `VG-1`/`BH-12` entries.
- `src/Hexalith.Parties.{Client,Mcp,AdminPortal,Authentication,AppHost}/` & `src/Hexalith.Parties/{Program.cs,HealthChecks/,Middleware/}` -- 22 retained Story 8.8 files (do not edit).

## Tasks & Acceptance

**Execution:**
- [x] `README.md`, `docs/getting-started.md`, `.gitlink-signoff.tsv`, `tests/Hexalith.Parties.Tests/FitnessTests/AppHostTenantsTopologyTests.cs` -- update `6.9.1 -> 6.12.4` (`91cb7cba -> dd4b4864bc44cdde05e9273b1654eeaef56befde`), append authorized `jpiquot` `Builds v6.12.1` + `Platform v2.16.0` sign-off rows, and update `LocalModuleToolMatchesSignedBuildsRelease` to enforce matching `HEAD` `Builds` SHA + compatible patch CLI (`Major`/`Minor` equal, `>= signedVersion`) -- restores `AppHostTenantsTopologyTests` and `gitlink-rc-gate.sh --push-range`.
- [x] `scripts/msbuild_properties.py`, `scripts/validate-nuget-packages.py`, `scripts/verify-release-publication.py`, `scripts/validate-consumer-package-references.py` -- add `resolve_hexalith_mcp_cli_version` and enforce exact `Hexalith.McpCli.Abstractions` version in `.nupkg`, release-publication, and consumer-restore checks -- closes `VG-1`.
- [x] `tests/Hexalith.Parties.Ci.Tests/{CommonsHttpRestoreRoutingTests.cs,consumer_validation_cases.py,release_artifact_cases.py}` -- add passing and failing (`missing`, `wrong-version`, `project`-type, resolution-failure) `Hexalith.McpCli.Abstractions` test cases -- covers all I/O matrix edge cases.
- [x] `.gitattributes` -- add CRLF `whitespace=blank-at-eol,blank-at-eof,space-before-tab,cr-at-eol` rule for `_bmad-output/initiative-parties/archive-v6/sprint-status.yaml` -- closes `BH-12`.
- [x] Validation -- run `AppHostTenantsTopologyTests`, `DocumentationFitnessTests`, `gitlink-rc-gate.sh` (`--worktree` + `--push-range`), Python CI cases (`consumer_validation_cases.py`, `release_artifact_cases.py`), `Ci.Tests` (`CommonsHttpRestoreRoutingTests`, `StandaloneSolutionTests`, `PackagePublicationProductTests`, `AspireRuntimePreparationTests`, `ReleaseArtifactVerificationTests`), package-mode `Standalone.slnx` Release build, retained direct xUnit v3 suites, default-cohort library Release build + G12 pack/validate/consumer scripts in `/tmp` (clean `/tmp`), `check-no-warning-override.sh`, and plain `git diff --check`.
- [x] Tracking ledgers (`8-8-*.md`, `sprint-status.yaml`, `story-8-3-*.md`, `deferred-work.md`, `../../../tests/test-summary.md`) -- record `74e9b5a1` (`Platform v2.16.0` / `Builds v6.12.1` / CLI `6.12.4`) closed-gate receipt and `VG-1`/`BH-12` closure; keep `8-8`/`8-7` `blocked`, `DW-98` `open`, `epic-8` `done`.

**Acceptance Criteria:**
- Given `74e9b5a1` + doc/sign-off/fitness-test updates, when `AppHostTenantsTopologyTests`, `DocumentationFitnessTests`, and `scripts/gitlink-rc-gate.sh --push-range d32170d8e3b234985474ec07a1e243f32685b1d0` run, then all exit `0`.
- Given the hardened G12 scripts and Python/C# CI tests, when validating a stale or missing `Hexalith.McpCli.Abstractions` dependency or project-typed consumer restore, then validation fails before build/publish; valid 11-package `--no-build` pack/validate/consumer runs exit `0`.
- Given package-mode `Standalone.slnx` Release build, retained suites, `check-no-warning-override.sh`, and plain `git diff --check` (including CRLF edits to `sprint-status.yaml`) run, then all exit `0`, zero submodules or retained Story 8.8 files change, and ledgers reflect `74e9b5a1`.

## Implementation Notes

- Completed `74e9b5a1` adoption (`README.md:47`, `docs/getting-started.md:24,47` updated to `6.12.4` and `dd4b4864bc44cdde05e9273b1654eeaef56befde`; `.gitlink-signoff.tsv` appended with `jpiquot`-authorized `validated-advance` rows for `Builds v6.12.1@dd4b4864...` and `Platform v2.16.0@2fb7672e5568d8031a5e0e462ae0e38b9e8f7ecf6`; `AppHostTenantsTopologyTests.LocalModuleToolMatchesSignedBuildsRelease` updated to enforce matching `HEAD` `Builds` SHA and compatible patch CLI `Major`/`Minor` equal, `>= signedVersion`).
- Closed `VG-1` across `scripts/msbuild_properties.py`, `scripts/validate-nuget-packages.py`, `scripts/verify-release-publication.py`, `scripts/validate-consumer-package-references.py`, and `tests/Hexalith.Parties.Ci.Tests/{CommonsHttpRestoreRoutingTests.cs,ReleaseArtifactVerificationTests.cs,consumer_validation_cases.py,release_artifact_cases.py}`.
- Closed `BH-12` in `.gitattributes` (added CRLF `whitespace=blank-at-eol,blank-at-eof,space-before-tab,cr-at-eol` for `_bmad-output/initiative-parties/archive-v6/sprint-status.yaml` and `scripts/msbuild_properties.py`).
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
| BH-12 | blind-hunter | `_bmad-output/initiative-parties/archive-v6/build-records/spec-8-8-client-mcp-apphost-build-and-deploy-cleanup-4.md:1-104` | `low` | `reject` | Rejected per review rules: fix is solely to edit this build's spec. |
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

### spec-8-8-client-mcp-apphost-build-and-deploy-cleanup

[Original record](../../../archive-v6/build-records/spec-8-8-client-mcp-apphost-build-and-deploy-cleanup.md)

```yaml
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
```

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
- `_bmad-output/initiative-parties/tickets/epic-domain-focus-refactoring-and-platform-extraction-class-c/evidence/story-8-3-platform-api-prerequisite-matrix.md:1833-1957` & `deferred-work.md:815-824` -- 8.8 last rechecked `2026-11-27` (`5.6.0`, `DW-98` open); G5 revalidated `needs-additive-api` `2026-12-01` (`72f56708a`/`5.8.0`, 8.7 `blocked`); G1/G2, G6, G7/G9, G8, G11 still `needs-additive-api`; I20 entries `Pending`.
- `_bmad-output/initiative-parties/tickets/epic-domain-focus-refactoring-and-platform-extraction-class-c/tests/story-8-7-g5-2026-12-01-72f56708/audit.py` -- reference audit pattern (use `.gitmodules` discovery, anchored YAML checks, read-only default with `--write`, CRLF, no `.strip()` on porcelain status, `stderr=subprocess.PIPE`).
- `src/Hexalith.Parties.Client/{HttpPartiesCommandClient,HttpPartiesQueryClient,Extensions/PartiesClientServiceCollectionExtensions}.cs` -- `EventStore.Client 5.8.0` lacks `requestCustomizer`/redaction; `Commons.Http 3.0.4/3.0.5` `BoundedProblemDetailsReader` uses unbounded `JsonDocument.ParseAsync` and `HttpCorrelation` uses `Guid.TryParse`.
- `src/Hexalith.Parties.Mcp/{Program,McpContextForwardingHandler,Tools/PartiesMcpTools}.cs` -- `Hexalith.McpCli` `4dea2534` (`v5.0.1`) enrolls `Parties.Contracts` (7 ops) but keeps PS05 `retirement-blocked` (`docs/release/migration-status.md:37-41`, SM-3 `2027-02-05`); no G11-A handler.
- `src/Hexalith.Parties.AdminPortal/Services/{AdminPortalEventStoreAdminLinks,PartiesAdminPortalApiClient}.cs` -- G11-B/C absent in `FrontComposer` (`b75bcdf5`, `v6.4.0`) and `Platform` (`e1be7961`, `v2.15.0`).
- `src/Hexalith.Parties.Authentication/PartiesClaimsTransformation.cs` -- G7/G9 unclosed (no `EventStore.Authentication` pkg, internal `TenantClaimType`, no `AggregateIdentity.IsValid(string)` or `UniqueIdHelper.IsValidUlid(string)`).
- `src/Hexalith.Parties.AppHost/Program.cs` -- G8-A `WithEventStoreJwtAuthentication` in `5.8.0` emits `Authentication__JwtBearer__ValidAudiences__0` vs Parties' `TokenValidationParameters__ValidAudiences__0`; G8-C unclosed (`FrontComposer.AppHost`/`Platform` omit `parties-mcp`, standalone `parties-ui`, `accesscontrol.parties.yaml`, `PUBLISH_TARGET`).
- `src/Hexalith.Parties/{Program,HealthChecks/PartiesHealthCheckExtensions,Middleware/DegradedResponseMiddleware}.cs` -- G1/G2 unclosed (EventStore `5.8.0` lacks sidecar/pubsub checks in `DomainService` and degraded GET middleware).

## Tasks & Acceptance

**Execution:**
- [x] `_bmad-output/initiative-parties/tickets/epic-domain-focus-refactoring-and-platform-extraction-class-c/tests/story-8-8-2026-12-01-761655e8/audit.py` -- author read-only-by-default (`--write` to emit `audit.json`) provenance/structural audit covering all 11 `.gitmodules` pins, zero nested submodules, evaluated cohort pins, all 8.8 upstream gap assertions (G1/G2, G6, G7/G9, G8-A/B/C, G11-A/B/C, PS05 `retirement-blocked`, Commons HTTP, Builds, G5/8.7 blocked), retained local files, and unchanged `src/`/`Directory.*`/`.config/dotnet-tools.json`; run `--write` then bare read-only check -- reproducible, tamper-checked evidence.
- [x] `_bmad-output/initiative-parties/tickets/epic-domain-focus-refactoring-and-platform-extraction-class-c/tests/story-8-8-2026-12-01-761655e8/` -- run Release package-mode build (`Hexalith.Parties.Standalone.slnx`), capture evaluated MSBuild cohort properties (`msbuild-release.properties.json`), and run direct xUnit v3 Release suites (`Server`, `Mcp`, `Aspire`, `Client`, `Authentication`, `AdminPortal`, `Tests -namespace Hexalith.Parties.Tests.HealthChecks -failSkips`) with `-nocolor`, XML + text outputs, and `README.md` -- prove retained runtime boundaries green on pinned packages (`EventStore 5.8.0`).
- [x] `_bmad-output/implementation-artifacts/{8-8-client-mcp-apphost-build-and-deploy-cleanup.md,story-8-3-platform-api-prerequisite-matrix.md,deferred-work.md,sprint-status.yaml,tests/test-summary.md}` -- add `2026-12-01` closed-gate receipts (including `8-8` Dev Agent Record/File List), keeping `8-8: blocked`, `DW-98: open`, `epic-8: done`, and CRLF line endings -- keep all tracking artifacts synchronized.
- [x] `_bmad-output/initiative-parties/tickets/epic-domain-focus-refactoring-and-platform-extraction-class-c/tests/story-8-8-2026-12-01-761655e8/git-diff-check.txt` -- run `bash scripts/check-no-warning-override.sh` and `git -c core.whitespace=blank-at-eol,blank-at-eof,space-before-tab,cr-at-eol diff --check` and capture verbatim output -- confirm hygiene and zero unintended edits.

**Acceptance Criteria:**
- Given `761655e8` (`EventStore 5.8.0`/`72f56708a`) and all 11 clean root submodules, when `audit.py` runs (bare and `--write`), then it exits 0, confirms zero nested submodules, verifies every blocked 8.8 gate and retained file, and asserts zero modifications to `src/`, `Directory.*`, `.config/dotnet-tools.json`, or submodule gitlinks.
- Given standalone package-mode Release build and direct xUnit v3 runs on pinned packages, when the 7 retained test suites run, then all pass with 0 failures and 0 skipped required checks, strictly credited to pinned package versions (never crediting unrun replacement or switch-back parity).
- Given all tracking receipts are updated, when inspected, then `8-8` stays `blocked`, `DW-98` stays `open`, `epic-8` stays `done`, CRLF/whitespace checks pass, and every claim matches captured command output.

## Implementation Notes

- Authored and ran `_bmad-output/initiative-parties/tickets/epic-domain-focus-refactoring-and-platform-extraction-class-c/tests/story-8-8-2026-12-01-761655e8/audit.py` (`--write` emits deterministic CRLF `audit.json` without volatile working-tree fields; bare read-only run loads and compares on-disk `audit.json`, exiting `0`). Verified all 11 `.gitmodules` pins match `HEAD` with clean checkouts, zero nested submodules (`--recursive` + all nested `.gitmodules` paths), evaluated MSBuild cohort properties (`msbuild-release.properties.json` and `msbuild-release-package-mode.properties.json`), CLI `6.9.1`, `net11.0`/SDK `11.0.100`, all 9 `Pending;` I20 rows, every open 8.8 upstream gap (G1/G2, G5/8.7 including `AzureKeyVault`/`release-packages.json`/owner `sprint-status.yaml`, G6, Commons HTTP unbounded `ReadAsStreamAsync`->`JsonDocument.ParseAsync` + `Guid.TryParse`, G7/G9, G8-A/B/C, G11-A/B/C across FrontComposer/Platform/Commons.Http, scoped PS05 `retirement-blocked` SM-3 `2027-02-05`, Builds parity deltas across `Hexalith.Build.props`, `Props/Directory.Packages.props`, `Props/ContainerProvenance.targets`, and `Props/Logging.Build.targets`), all 22 retained local files byte-identical to `761655e8`, and clean working tree plus zero diff since `761655e8` across all 12 protected paths (`src`, `tests`, `scripts`, `.slnx`, `.gitmodules`, `Directory.*`, `.config/dotnet-tools.json`, `global.json`).
- Captured evaluated MSBuild properties (`msbuild-release.properties.json` and `msbuild-release-package-mode.properties.json`) and verbatim Release build outputs: default `Standalone.slnx` fails during restore in `tests/Hexalith.Parties.RuntimeArtifacts/Hexalith.Parties.RuntimeArtifacts.csproj:8` (`'$(HexalithSourceMappingMode)' != 'package'`) -> `references/Hexalith.Tenants/Directory.Build.targets(53,5)` because `Builds` defaults `HexalithMcpCliVersion=5.0.1` while `Tenants` requires `5.0.0` (`build-standalone-release.txt`); passing `-p:HexalithSourceMappingMode=package` builds the full `Standalone.slnx` cleanly (`0` warnings, `0` errors, evaluating `HexalithCommonsVersion=3.0.5` vs `3.0.4` default; `build-standalone-package-mode-release.txt`). On the exact default cohort (`Commons 3.0.4`), all 7 retained test projects plus `src/Hexalith.Parties.AppHost` built cleanly (`0` warnings, `0` errors; `build-projects-release.txt`) and all 7 direct xUnit v3 Release suites passed (`1,263/1,263` total, `0` failed, `0` skipped, `-nocolor`, XML + text, credited strictly to pinned packages; expected test-host warnings in `HealthChecks.txt` triaged in `README.md`).
- Recorded synchronized `2026-12-01` closed-gate receipts across `8-8-client-mcp-apphost-build-and-deploy-cleanup.md` (with expanded concrete File List), `story-8-3-platform-api-prerequisite-matrix.md`, `deferred-work.md`, `sprint-status.yaml`, `../../../tests/test-summary.md`, and `../tests/story-8-8-2026-12-01-761655e8/README.md`, keeping `8-8: blocked`, `DW-98: open`, and `epic-8: done`, with accurate per-file EOL preservation (CRLF on new receipt files and existing CRLF tracking files; LF preserved on pre-existing LF-only `8-8` and `deferred-work.md`). Verified `scripts/check-no-warning-override.sh`, CRLF-aware `git diff --check`, untracked receipt whitespace/trailing-newline checks, and Story 8.7 `audit.py` all exit `0` (captured in `git-diff-check.txt`).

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
| BH-4 | blind-hunter | `../tests/story-8-8-2026-12-01-761655e8/build-projects-release.txt` | `medium` | `patch` | Verified: `src/Hexalith.Parties.AppHost/Hexalith.Parties.AppHost.csproj` was not built by the 7 test projects; verified it builds cleanly (`0` warnings/`0` errors) directly and via `-p:HexalithSourceMappingMode=package` `Standalone.slnx`. Capture `AppHost` and package-mode solution build receipts. |
| BH-5 | blind-hunter | `../tests/story-8-8-2026-12-01-761655e8/build-standalone-release.txt` & receipts | `medium` | `patch` | Verified: `Hexalith.Parties.RuntimeArtifacts.csproj:8` gates source edges on `'$(HexalithSourceMappingMode)' != 'package'`, and running `Standalone.slnx` with `-p:HexalithSourceMappingMode=package` exits `0` (`0` warnings/`0` errors). Record both default-mode failure cause and `-p:HexalithSourceMappingMode=package` build + evaluated MSBuild properties. |
| BH-6 | blind-hunter | `tests/story-8-8-2026-12-01-761655e8/audit.py:471-475` & `audit.json` | `medium` | `patch` | Verified: bare `audit.py` never compares against on-disk `audit.json`, and `audit.json` embeds mutable `working_tree_status`/`parties_commit` without verifying deterministic facts. Have bare mode verify deterministic payload fields against on-disk `audit.json` and fail on tampering/drift. |
| BH-7 | blind-hunter | `tests/story-8-8-2026-12-01-761655e8/audit.py:76-84` | `low` | `patch` | Verified: `protected_paths` omits `tests`, `scripts`, `Hexalith.Parties.slnx`, `Hexalith.Parties.Standalone.slnx`, and `.gitmodules`; trivial list addition. |
| BH-8 | blind-hunter | `../tests/story-8-8-2026-12-01-761655e8/audit.py` | `medium` | `patch` | Verified: validate `msbuild-release.properties.json` (and empty `*FromSource`), add `AzureKeyVault.csproj` + `tools/release-packages.json` + EventStore `sprint-status.yaml` to G5 check, add `Hexalith.Commons.Http` to G11-B/C check, scope `PS05` `2027-02-05` check, scan nested `.gitmodules` + `--recursive`, and bound `### I20 approval table` cleanly. |
| BH-9 | blind-hunter | `../tests/story-8-8-2026-12-01-761655e8/git-diff-check.txt` & receipts | `medium` | `patch` | Verified: `git diff --check` skipped untracked receipt files, `8-8`/`deferred-work.md` are LF-only, `test-summary.md` is mixed, and `.xml` files lack trailing newlines. Run whitespace check covering new files (e.g., via `audit.py` / python check without mutating git index) and state exact per-file EOL facts accurately. |
| BH-10 | blind-hunter | `tests/story-8-8-2026-12-01-761655e8/dotnet/*.xml` | `low` | `reject` | Repo already commits raw xUnit `-result-xml` receipts under `_bmad-output/initiative-parties/tests/` and approved Task 2 explicitly requires XML + text outputs; rejecting avoids contradicting Task 2 or adding unnecessary `.gitattributes` churn. |
| BH-11 | blind-hunter | `tests/story-8-8-2026-12-01-761655e8/{README.md,git-diff-check.txt}` | `low` | `patch` | Verified: Story 8.7 `audit.py` exit 0 was claimed in Implementation Notes without a captured command receipt; capture it in `git-diff-check.txt` and `README.md`. |
| BH-12 | blind-hunter | `tests/story-8-8-2026-12-01-761655e8/README.md:66-108` | `low` | `patch` | Verified: `## Reproducible Commands` omits output redirection matching the captured receipt files; add explicit redirects/commands. |
| BH-13 | blind-hunter | `8-8-client-mcp-apphost-build-and-deploy-cleanup.md:449-460` | `low` | `patch` | Verified: File List uses shell brace syntax (`{xml,txt}`) instead of literal paths; expand to concrete paths. |
| BH-14 | blind-hunter | `../tests/story-8-8-2026-12-01-761655e8/README.md` | `low` | `patch` | Verified: `Hexalith.Parties.Tests.HealthChecks.txt` logs `EventId: 1662199085` / `5531` test-host warnings; add brief triage note in `README.md` / `test-summary.md` distinguishing expected test-host diagnostics from passing assertions. |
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
- `python3 _bmad-output/initiative-parties/tickets/epic-domain-focus-refactoring-and-platform-extraction-class-c/tests/story-8-8-2026-12-01-761655e8/audit.py` -- expected: exit 0 without modifying tracked files.
- `dotnet build Hexalith.Parties.Standalone.slnx -c Release -p:UseHexalithProjectReferences=false -p:UseNuGetDeps=true -m:1` -- expected: 0 errors, 0 warnings.
- Direct xUnit v3 Release runs (`Server`, `Mcp`, `Aspire`, `Client`, `Authentication`, `AdminPortal`, `Tests -namespace Hexalith.Parties.Tests.HealthChecks -failSkips` with `-nocolor`) -- expected: 0 failures, 0 skips.
- `bash scripts/check-no-warning-override.sh && git -c core.whitespace=blank-at-eol,blank-at-eof,space-before-tab,cr-at-eol diff --check` -- expected: exit 0.

### spec-8-8-eventstore-aspire-audience-aware-jwt-parity

[Original record](../../../archive-v6/build-records/spec-8-8-eventstore-aspire-audience-aware-jwt-parity.md)

```yaml
title: 'Story 8.8 G8-A EventStore Aspire JWT composition surface'
type: 'feature'
created: '2026-08-01'
status: 'done'
review_loop_iteration: 0
baseline_commit: '8c7b4e6ddb2bce9a0d3041cc2e8f3d6153e45c3c'
context:
  - '{project-root}/_bmad-output/implementation-artifacts/epic-8-context.md'
  - '{project-root}/_bmad-output/planning-artifacts/sprint-change-proposal-2026-07-16-g8-aspire-publish-helper-routing.md'
```

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** `Hexalith.EventStore.Aspire.WithJwtBearerSecurity` requires local Keycloak and cannot express explicit external publish authority/issuer or ordered multi-resource audiences. Consumers therefore duplicate mode selection and cannot identify one owner-approved composition contract.

**Approach:** Add a source-compatible EventStore.Aspire JWT helper that selects local or external validation settings from Aspire execution mode, emits deterministic audience configuration, and accepts no credential material. Prove the application model, commit it locally on EventStore `main`, and record the exact owner identity without adopting it in Parties.

## Boundaries & Constraints

**Always:** Preserve `WithJwtBearerSecurity`; use the Keycloak realm and dependency only in run mode; require explicit HTTPS external authority and issuer in publish mode; clear `Authentication__JwtBearer__SigningKey`; place the primary audience first and de-duplicate valid audiences deterministically; validate before adding annotations; commit only the verified EventStore owner change with a Conventional Commit; record Administrator as approving owner and the resulting SHA.

**Ask First:** Halt if EventStore `main` is not clean at `9b9c776791c149cab26c795a476d23d3d11f7796`, or if work requires a breaking API, push, release, dependency update, Parties gitlink change, or consumer adoption.

**Never:** Do not initialize nested submodules; accept passwords, secrets, signing keys, or tokens in the new options; modify EventStore runtime token validation or any AppHost; modify Parties production code; widen ACLs; mark G8 available/done; implement the deferred client, topology, operations, runtime-validation, or publish-hardening goals.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Local run | Keycloak security, primary and cross-service audiences | Realm URL is authority and issuer; Keycloak reference/wait exists; HTTPS metadata follows local security; signing key is empty | Missing security fails before annotations |
| External publish | Explicit HTTPS authority/issuer and audiences | No Keycloak dependency; HTTPS metadata is true; validation-only environment entries are emitted | Missing, blank, relative, non-HTTPS, or user-info URI fails closed |
| Audience set | Primary plus duplicate/blank values | Primary is index zero; unique values retain first-seen order | Blank values are rejected |
| Compatibility | Existing helper consumer | Existing signature and local behavior remain unchanged | No implicit migration |

</frozen-after-approval>

## Code Map

- `references/Hexalith.EventStore/src/Hexalith.EventStore.Aspire/HexalithEventStoreJwtAuthenticationOptions.cs` -- new public validation-only configuration.
- `references/Hexalith.EventStore/src/Hexalith.EventStore.Aspire/HexalithEventStoreSecurityExtensions.cs` -- mode-aware composition and compatibility surface.
- `references/Hexalith.EventStore/tests/Hexalith.EventStore.AppHost.Tests/Configuration/HexalithEventStoreJwtAuthenticationTests.cs` -- application-model and input-validation proof.
- `references/Hexalith.EventStore/docs/reference/nuget-packages.md` -- public API, operator inputs, limitations, and rollback.
- `_bmad-output/initiative-parties/tickets/epic-domain-focus-refactoring-and-platform-extraction-class-c/evidence/story-8-3-platform-api-prerequisite-matrix.md` -- owner approval, exact commit, producer evidence, deferred proof, and rollback.

## Tasks & Acceptance

**Execution:**
- [x] `references/Hexalith.EventStore/src/Hexalith.EventStore.Aspire/HexalithEventStoreJwtAuthenticationOptions.cs` -- define primary/valid audiences and explicit external publish authority/issuer without credential fields.
- [x] `references/Hexalith.EventStore/src/Hexalith.EventStore.Aspire/HexalithEventStoreSecurityExtensions.cs` -- add execution-mode composition while retaining the legacy helper unchanged.
- [x] `references/Hexalith.EventStore/tests/Hexalith.EventStore.AppHost.Tests/Configuration/HexalithEventStoreJwtAuthenticationTests.cs` -- verify all matrix cases, annotation ordering, dependency presence/absence, and prohibited secret fields.
- [x] `references/Hexalith.EventStore/docs/reference/nuget-packages.md` -- document usage, security boundary, deferred runtime/host proof, and rollback.
- [x] `references/Hexalith.EventStore` -- verify and Conventional-Commit on local `main`; push only after separate authorization.
- [x] `_bmad-output/initiative-parties/tickets/epic-domain-focus-refactoring-and-platform-extraction-class-c/evidence/story-8-3-platform-api-prerequisite-matrix.md` -- record Administrator approval, owner SHA, commands/results/counts, API inventory, rollback pin, and remaining G8-A gaps while retaining `needs-additive-api`.

**Acceptance Criteria:**
- Given run and publish application models, when the helper configures the G8-A audience shapes, then authority, issuer, audience entries, HTTPS metadata, Keycloak dependency, and signing-key clearing match the matrix.
- Given invalid external endpoints or audience entries, when composition is attempted, then it fails before mutating the resource model.
- Given existing EventStore.Aspire consumers, when they compile unchanged, then the legacy helper retains its signature and local behavior.
- Given verified producer evidence, when the proof is recorded, then it names the exact owner commit and approval while Parties remains pinned to `fa2d1c9910f8976553adb33dcdb1c9ff2ea75594` and G8 remains blocked on deferred proof.

## Spec Change Log

## Design Notes

Aspire 13.4.6 exposes `resource.ApplicationBuilder.ExecutionContext`, allowing one additive helper to choose mode without duplicating branches in every AppHost. Runtime consumption of emitted valid audiences and actual owner-AppHost publish hardening are explicitly deferred; this slice proves only the reusable composition surface.

## Verification

**Commands:**
- `dotnet build tests/Hexalith.EventStore.AppHost.Tests/Hexalith.EventStore.AppHost.Tests.csproj -c Debug -p:UseHexalithProjectReferences=true -p:UseNuGetDeps=false` -- expected: zero warnings/errors.
- `dotnet tests/Hexalith.EventStore.AppHost.Tests/bin/Debug/net10.0/Hexalith.EventStore.AppHost.Tests.dll -class Hexalith.EventStore.AppHost.Tests.Configuration.HexalithEventStoreJwtAuthenticationTests` -- expected: all focused tests pass.
- `dotnet build Hexalith.EventStore.slnx -c Debug -p:UseHexalithProjectReferences=true -p:UseNuGetDeps=false -m:1` -- expected: broad owner build passes.
- `git diff --check` and EventStore commitlint checks -- expected: clean diff and valid local owner commit; no push.

**Results:**
- Focused source-mode AppHost test project build: passed with 0 warnings and 0 errors.
- Broad source-mode `Hexalith.EventStore.slnx` build: passed with 0 warnings and 0 errors.
- Focused JWT application-model tests: passed 26/26 from a clean detached exact-commit worktree with
  0 errors, failures, skips, or not-run tests.
- Diff checks and commitlint: passed before and after local owner commit
  `e7cf91fa714b780d60eb129722f4ab82fc7b0b26`; the implementation workflow did not push.
- Clean detached package-dependency AppHost test project build at the owner commit: passed with
  0 warnings and 0 errors; the temporary worktree was removed after validation.
- After separate Administrator authorization, a non-force push integrated concurrent remote `main`
  through `a7af77ecf141278d891b3ef64b03c0da7d9dab74`; the clean integration build passed
  with 0 warnings/errors and all 26 focused tests passed. GitHub reported a direct-main bypass of
  its pull-request rule and seven expected status checks. No release, root gitlink update, or
  consumer adoption was performed.
- Parties rollback pin remains
  `fa2d1c9910f8976553adb33dcdb1c9ff2ea75594`; no consumer or gitlink adoption was performed.

## Suggested Review Order

**Mode-aware trust composition**

- Centralizes run-mode Keycloak and publish-mode external authority selection.
  [`HexalithEventStoreSecurityExtensions.cs:167`](../../../../../references/Hexalith.EventStore/src/Hexalith.EventStore.Aspire/HexalithEventStoreSecurityExtensions.cs#L167)

- Rejects repeated application before stale indexed audiences can retain trust.
  [`HexalithEventStoreSecurityExtensions.cs:199`](../../../../../references/Hexalith.EventStore/src/Hexalith.EventStore.Aspire/HexalithEventStoreSecurityExtensions.cs#L199)

- Produces primary-first, trimmed, stable, unique audience configuration.
  [`HexalithEventStoreSecurityExtensions.cs:374`](../../../../../references/Hexalith.EventStore/src/Hexalith.EventStore.Aspire/HexalithEventStoreSecurityExtensions.cs#L374)

- Fails closed for unsafe external authority and issuer URI shapes.
  [`HexalithEventStoreSecurityExtensions.cs:401`](../../../../../references/Hexalith.EventStore/src/Hexalith.EventStore.Aspire/HexalithEventStoreSecurityExtensions.cs#L401)

**Identity, gating, and rollback**

- Records the exact owner commit without claiming root-pin consumption.
  [`story-8-3-platform-api-prerequisite-matrix.md:113`](../evidence/story-8-3-platform-api-prerequisite-matrix.md#L113)

- Separates clean producer proof from shared-workspace source compatibility.
  [`story-8-3-platform-api-prerequisite-matrix.md:144`](../evidence/story-8-3-platform-api-prerequisite-matrix.md#L144)

- Preserves deferred consumer, topology, publish, operations, and rollback gates.
  [`story-8-3-platform-api-prerequisite-matrix.md:156`](../evidence/story-8-3-platform-api-prerequisite-matrix.md#L156)

**Behavioral proof**

- Verifies local realm wiring, dependency ordering, audiences, and signing-key clearing.
  [`HexalithEventStoreJwtAuthenticationTests.cs:18`](../../../../../references/Hexalith.EventStore/tests/Hexalith.EventStore.AppHost.Tests/Configuration/HexalithEventStoreJwtAuthenticationTests.cs#L18)

- Proves publish ignores supplied local security and retains external-only dependencies.
  [`HexalithEventStoreJwtAuthenticationTests.cs:59`](../../../../../references/Hexalith.EventStore/tests/Hexalith.EventStore.AppHost.Tests/Configuration/HexalithEventStoreJwtAuthenticationTests.cs#L59)

- Exercises endpoint rejection and repeat-application non-mutation boundaries.
  [`HexalithEventStoreJwtAuthenticationTests.cs:144`](../../../../../references/Hexalith.EventStore/tests/Hexalith.EventStore.AppHost.Tests/Configuration/HexalithEventStoreJwtAuthenticationTests.cs#L144)

- Guards credential-free options and unchanged legacy-helper behavior.
  [`HexalithEventStoreJwtAuthenticationTests.cs:227`](../../../../../references/Hexalith.EventStore/tests/Hexalith.EventStore.AppHost.Tests/Configuration/HexalithEventStoreJwtAuthenticationTests.cs#L227)

**Supporting contract and operations guidance**

- Keeps the public options surface validation-only and credential-free.
  [`HexalithEventStoreJwtAuthenticationOptions.cs:6`](../../../../../references/Hexalith.EventStore/src/Hexalith.EventStore.Aspire/HexalithEventStoreJwtAuthenticationOptions.cs#L6)

- Documents usage, security boundary, limitations, and rollback.
  [`nuget-packages.md:266`](../../../../../references/Hexalith.EventStore/docs/reference/nuget-packages.md#L266)

- Defers automated receipt-integrity enforcement to an independently shippable slice.
  [`deferred-work.md:56`](../../../deferred-work.md#L56)

## v7 requirement trace

- [R8](../epic-domain-focus-refactoring-and-platform-extraction-class-c.md#requirements) — migrated coverage; the preceding acceptance and evidence records retain their original scope.

## Method v7 requirement trace

[Epic 8 requirement R17](../epic-domain-focus-refactoring-and-platform-extraction-class-c.md#requirements) preserves the existing acceptance evidence and gates in [DW-98](../../../deferred-work.md#dw-98-complete-story-88-runtime-boundary-cleanup). This reference does not change the story or deferral status.
