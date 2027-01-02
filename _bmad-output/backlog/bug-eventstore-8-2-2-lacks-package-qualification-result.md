---
title: "EventStore 8.2.2 lacks complete package and native UI qualification"
ticket: 21
status: built
interactive: true
review: high
baseline_revision: "525d09a0070e01a04729ec9214eeddfca56037ac"
origin_main_revision: "1a99905209b2e852ebe2a71388ea4ff0f8188e77"
---

# EventStore 8.2.2 package and native UI qualification · 2 January 2027

**All five package-mode Release builds (`0` warnings, `0` errors), 293 `AspireRuntimePreparationTests`, 42 `NativeAdminUiBuildProfileTests`, 82 × 3 `EventStoreGatewayRoutingTests` (catalog `8.2.2`, explicit `8.2.2`, standalone `8.0.0`), 3 `ProjectionTransportPackageTests`, 2 `PartiesAuthenticationCompositionTests`, 43 `PartiesDomainServiceSecurityTests`, 13 `PartiesProcessEndpointTests`, 15 `HealthEndpointIntegrationTests`, and 62 `ExternalRuntimeGraphTests` passed with zero failures and zero skips.** Exact EventStore `8.2.2` is qualified across MSBuild package capabilities, gateway routing, projection transport, native Admin UI five-archive authentication, repeat-build `-t:Rebuild` handling, post-build drift rejection, clean hosted rebuilds, and pre-compiler unqualified-version refusals (`8.2.1`, `8.2.3`, `8.2.2-preview.1`, `8.2.2+foreign`, `8.2.2.0`), while retaining all `4.2.0`–`8.2.0` and standalone `8.0.0` controls.

## Candidate, revisions, and evaluated versions

- **Environment:** Linux (`ubuntu 26.04`, `linux-x64`), .NET SDK `11.0.101` (`MSBuild 18.12.4`), all builds and tests executed inside `run-with-temp` (`$TMPDIR` isolation).
- **Revisions:**
  - Working baseline (`HEAD` on local `main`, ahead 7 of `origin/main`): `525d09a0070e01a04729ec9214eeddfca56037ac`.
  - Unqualified `origin/main` baseline used for `BUG-14` TDD red replay: `1a99905209b2e852ebe2a71388ea4ff0f8188e77` (`Hexalith.Builds v6.28.0`).
  - Baseline boundary: local `main` already carried unpushed `949c233a` (partial EventStore `8.2.2` allowlist edits alongside unrelated Memories `4.7.0` and CI-duration changes) and `2df87ca6` (unapproved Platform `v2.35.1` bump). This receipt qualifies and credits **EventStore `8.2.2` only** and leaves all unrelated holds unchanged and uncredited.
- **Submodules (untouched, clean):**
  - `references/Hexalith.Builds`: `50bc1e26ce3771775bb7be1ad49bb38692de382a` (`v6.28.0`, catalog `HexalithEventStoreVersion=8.2.2`).
  - `references/Hexalith.EventStore`: `23bcf15b2730e408a3cf2667663bda2960015d31` (`v8.2.0-2-g23bcf15b2`, delivered native Admin UI owner).
- **Modified working-tree files (5 files, uncommitted, not pushed):**
  - [Directory.Build.targets](../../Directory.Build.targets)
  - [scripts/prepare-native-admin-ui-artifact.py](../../scripts/prepare-native-admin-ui-artifact.py)
  - [tests/Hexalith.Parties.Ci.Tests/MsbuildBatchEvaluator.cs](../../tests/Hexalith.Parties.Ci.Tests/MsbuildBatchEvaluator.cs)
  - [tests/Hexalith.Parties.Ci.Tests/NativeAdminUiBuildProfileTests.cs](../../tests/Hexalith.Parties.Ci.Tests/NativeAdminUiBuildProfileTests.cs)
  - [tests/Hexalith.Parties.Ci.Tests/AspireRuntimePreparationTests.cs](../../tests/Hexalith.Parties.Ci.Tests/AspireRuntimePreparationTests.cs)
- **Working-tree diff SHA-256** (`git diff`): `c88151a7b8bc426705d9799d361df91f87511a8d2a7005ab154ef840152fea7a`.
- **Evaluated package-mode Release properties (all 5 built projects):**
  - `HexalithEventStoreVersion`: `"8.2.2"`
  - `HexalithCatalogEventStoreVersion`: `"8.2.2"`
  - `HexalithEventStoreCatalogApiSupported`: `"true"`
  - `HexalithEventStoreCatalogHostsSupported`: `"true"`
  - `DefineConstants` (via `ConfigureFrontComposerFeedbackCandidate`): includes all seven required EventStore capabilities (`HEXALITH_EVENTSTORE_CATALOG_API`, `HEXALITH_EVENTSTORE_JWT_INVENTORY`, `HEXALITH_EVENTSTORE_REQUEST_PIPELINE`, `HEXALITH_EVENTSTORE_RETIRED_PROJECTION_CALLBACK`, `HEXALITH_EVENTSTORE_QUERY_SELECTOR_BINDINGS`, `HEXALITH_EVENTSTORE_CATALOG_HOSTS`, `HES_CANCELLABLE_PROJECTIONS`).
- **Resolved `Hexalith.EventStore.*` packages (`obj/project.assets.json`, package-mode Release):**
  - `src/Hexalith.Parties`: `Client/8.2.2`, `Contracts/8.2.2`, `DomainService/8.2.2`, `ServiceDefaults/8.2.2` (all `package`).
  - `src/Hexalith.Parties.UI`: `Client/8.2.2`, `Contracts/8.2.2`, `SignalR/8.2.2` (all `package`).
  - `tests/Hexalith.Parties.Tests`: `Admin.Abstractions/8.2.2`, `Client/8.2.2`, `Contracts/8.2.2`, `DomainService/8.2.2`, `Gateway/8.2.2`, `Server/8.2.2`, `ServiceDefaults/8.2.2`, `Testing/8.2.2` (all `package`).
  - `tests/Hexalith.Parties.UI.Tests`: `Client/8.2.2`, `Contracts/8.2.2`, `SignalR/8.2.2` (all `package`).
  - `tests/Hexalith.Parties.Ci.Tests`: no direct EventStore runtime package reference (`[]`); drives MSBuild/native-UI qualification externally.
- **Explicit override & standalone fallback evaluations (`tests/Hexalith.Parties.Tests`):**
  - Explicit `-p:HexalithEventStoreVersion=8.2.2`: `HexalithEventStoreVersion="8.2.2"`, `HexalithCatalogEventStoreVersion=""`, all seven EventStore capabilities enabled (`0` warnings, `0` errors).
  - Unmapped standalone fallback (without `HexalithSourceMappingMode=package`): `HexalithEventStoreVersion="8.0.0"`, `HexalithCatalogEventStoreVersion="8.0.0"`, all seven EventStore capabilities enabled (`0` warnings, `0` errors); [Directory.Packages.props](../../Directory.Packages.props#L25) fallback remains `8.0.0`.
- **Hygiene:**
  - `bash scripts/check-no-warning-override.sh`: passed (`OK: no warning-override or nested-submodule regressions detected in active CI/build scripts.`).
  - `git diff --check`: passed (`0` output, exit `0`).
  - `python3 -m py_compile scripts/prepare-native-admin-ui-artifact.py`: passed (exit `0`).
  - Line endings preserved across all edited files (`CRLF` on `Directory.Build.targets`, `AspireRuntimePreparationTests.cs`, `NativeAdminUiBuildProfileTests.cs`; `LF` on `prepare-native-admin-ui-artifact.py`, `MsbuildBatchEvaluator.cs`).
  - `python3 references/Hexalith.Builds/check.py` (read-only check): reported only the expected uncommitted working-tree files (`require_clean`); zero `Hexalith.CiCd` ownership violations.

## Published EventStore 8.2.2 archive provenance

All five published `Hexalith.EventStore.*` `8.2.2` NuGet archives were independently downloaded over HTTPS from `https://api.nuget.org/v3-flatcontainer/<id>/8.2.2/<id>.8.2.2.nupkg`, parsed for `.nuspec` `<id>`, `<version>`, and `<repository type="git" url="https://github.com/Hexalith/Hexalith.EventStore" commit="...">`, and verified byte-for-byte against `${NUGET_PACKAGES}`:

| Package ID | Version | Bytes | Repository commit | SHA-256 (official HTTPS & local NuGet cache) |
| --- | --- | ---: | --- | --- |
| `Hexalith.EventStore.Admin.Abstractions` | `8.2.2` | 223,754 | `8661a6bb00d325b47e5790bdee3bf254c1a3d1ea` | `7c231745ba2f4f31400869dcd215fd1f782756c830e1cffd4de4b2a41a580bb0` |
| `Hexalith.EventStore.Client` | `8.2.2` | 629,027 | `8661a6bb00d325b47e5790bdee3bf254c1a3d1ea` | `ee882e15098fd717e6fbe99eb6f168739b2b10f30bdb638f62db58543422900e` |
| `Hexalith.EventStore.Contracts` | `8.2.2` | 613,655 | `8661a6bb00d325b47e5790bdee3bf254c1a3d1ea` | `aeb28aa6095bb09f38891d27cb7cbce3c2f5c72f55930441472cab93745d2937` |
| `Hexalith.EventStore.ServiceDefaults` | `8.2.2` | 311,491 | `8661a6bb00d325b47e5790bdee3bf254c1a3d1ea` | `8bcf6794166dfd891f9d361140a965232764a02025051a31dab3e469cef436d1` |
| `Hexalith.EventStore.SignalR` | `8.2.2` | 47,239 | `8661a6bb00d325b47e5790bdee3bf254c1a3d1ea` | `c1dbc76c19c5a899552a16423a35d8400bfd31355e2d41094de60e993fa7c476` |

## Before, TDD red, and final test counts

All five package-mode Release builds used:

```text
dotnet build <proj> -c Release --no-incremental \
  -p:HexalithSourceMappingMode=package -p:HexalithSourceMappingApplies=true \
  -p:UseHexalithProjectReferences=false -p:UseNuGetDeps=true \
  -p:NuGetAudit=true -p:NuGetAuditMode=all -p:NuGetAuditLevel=low -warnaserror
```

All test classes were executed directly against built xUnit v3 test assemblies with `-class` / `-method` (never classic `dotnet test --filter`) inside `run-with-temp`. Every final run exited `0` with `0` errors, `0` failures, and `0` skips.

| Suite or check | Baseline (`525d09a0`) | TDD red (`origin/main` `1a999052`) | Final (post-fix) | Notes |
| --- | --- | --- | --- | --- |
| 5 package-mode Release builds (`Parties`, `Parties.UI`, `Parties.Tests`, `Ci.Tests`, `UI.Tests`) | — | `1a999052` omits EventStore 8 capabilities on `8.2.2` | 5 / 5 (`0` warn, `0` err) | Effective `HexalithEventStoreVersion=8.2.2`, `NuGetAuditMode=all`, `NuGetAuditLevel=low`, `-warnaserror` |
| `AspireRuntimePreparationTests.CatalogApiAvailabilityDoesNotSelectNativeHosts` | 64 rows | 67 / 68 (1 fail: `8.2.2`) | 68 / 68 | Added `8.2.1`, `8.2.3`, `8.2.2.0`, `8.2.0.0` negative controls |
| `AspireRuntimePreparationTests.PackageModeDistinguishesCatalogSelectionFromExactSdkQualificationAsync` | 40 rows | Wave 1: 50 / 54 (4 fails on `8.2.2`); Final: 15 / 56 (5 `8.2.2` fails + 36 stale `native-owner.json`/`evidence.txt` fails on `1a999052`) | 56 / 56 | Added 7 `8.2.2` catalog-vs-override conflict rows, `8.2.2.0` conflict, `8.2.0 <-> 8.2.2` cross-cohort rows, and 3-row `8.2.1` + 3-row `8.2.3` unqualified matrices |
| `AspireRuntimePreparationTests.EventStoreTransportAndSelectorCapabilitiesRequireExactQualification` | 52 rows | 55 / 56 (1 fail: `8.2.2`) | 56 / 56 | Added `8.2.1`, `8.2.3`, `8.2.2.0`, `8.2.0.0` negative controls |
| `AspireRuntimePreparationTests.UnqualifiedEventStoreIgnoresAmbientQualifiedEventStore8Flag` | — | 0 / 1 (1 fail: ambient `_PartiesQualifiedEventStore8=true` leaked on `8.2.1`) | 1 / 1 | Verifies `_PartiesQualifiedEventStore8` resets to `false` |
| `AspireRuntimePreparationTests` (full class) | 268 rows | — | 293 / 293 | +25 new cases; also verified `184 / 184` under poisoned `HexalithSourceMappingMode=package _PartiesQualifiedEventStore8=true HexalithEventStoreVersion=9.9.9 HexalithCatalogEventStoreVersion=8.2.1 HexalithVersionsLoaded=true` |
| `NativeAdminUiBuildProfileTests.MappedPackageArtifactQualifiesTheDeliveredOwner` | 1 (`8.2.0` only) | 1 / 2 (1 fail: `8.2.2` verbatim refusal; `8.2.0` passed) | 2 / 2 | Qualifies delivered owner against both `8.2.0` and `8.2.2`, 5 archives + repeat `-t:Rebuild` (`8.2.2`) + post-build drift rejection |
| `NativeAdminUiBuildProfileTests.CleanHostedPackageRebuildQualifiesTheNativeOwner` | 2 (`package`, `""/8.2.0`) | 1 / 3 (2 fails: `package` and `""/8.2.2` refused `8.2.2`; `""/8.2.0` passed) | 3 / 3 | `("package", null)`, `("", "8.2.0")`, `("", "8.2.2")`; verifies DLL match, `prepared.json`, `native-owner.json`, and `nativeDeps` + `hostDeps` package bindings |
| `NativeAdminUiBuildProfileTests.MappedPackageArtifactRejectsUnqualifiedSdkVersions` | 17 rows | 22 / 22 (before stale-receipt check) | 22 / 22 | Added `8.2.1`, `8.2.3`, `8.2.2-preview.1`, `8.2.2+foreign`, `8.2.2.0`; asserts exit `1`, no `dotnet` invocation, and removal of `prepared.json`, `target.txt`, `native-owner.json`, `evidence.txt` |
| `NativeAdminUiBuildProfileTests` (full class) | 35 rows | — | 42 / 42 | +7 new cases; retains all 11 historical (`4.2.0`–`8.0.0`), `8.2.0` delivered/rebuild, and 4 nested profile controls |
| `EventStoreGatewayRoutingTests` (catalog `8.2.2`) | — | — | 82 / 82 | `HexalithEventStoreVersion=8.2.2`, `HexalithCatalogEventStoreVersion=8.2.2` |
| `EventStoreGatewayRoutingTests` (explicit `8.2.2`) | — | — | 82 / 82 | Isolated `--artifacts-path`, `-p:HexalithEventStoreVersion=8.2.2`, `HexalithCatalogEventStoreVersion=""` (`0` warn, `0` err) |
| `EventStoreGatewayRoutingTests` (standalone fallback `8.0.0`) | — | — | 82 / 82 | Isolated `--artifacts-path`, unmapped default `8.0.0` (`0` warn, `0` err) |
| `ProjectionTransportPackageTests` | — | — | 3 / 3 | Package-mode Release `8.2.2`, `HES_CANCELLABLE_PROJECTIONS` active |
| `PartiesAuthenticationCompositionTests` | — | — | 2 / 2 | Package-mode Release `8.2.2` |
| `PartiesDomainServiceSecurityTests` | — | — | 43 / 43 | Package-mode Release `8.2.2` |
| `PartiesProcessEndpointTests` | — | — | 13 / 13 | Package-mode Release `8.2.2` |
| `HealthEndpointIntegrationTests` | — | — | 15 / 15 | Package-mode Release `8.2.2` |
| `ExternalRuntimeGraphTests` | — | — | 62 / 62 | Package-mode Release `8.2.2` |

## Verification & AC Proof

| ID | Implementation (`file:line`) | Executed test / command | Observed result |
| --- | --- | --- | --- |
| BUG-01 | [Directory.Build.targets](../../Directory.Build.targets#L4-L5) | Package-mode Release builds of `Hexalith.Parties`, `Hexalith.Parties.UI`, `Hexalith.Parties.Tests`, `Hexalith.Parties.Ci.Tests`, `Hexalith.Parties.UI.Tests` with `-p:NuGetAudit=true -p:NuGetAuditMode=all -p:NuGetAuditLevel=low -warnaserror` | All 5 projects compiled with `0` warnings and `0` errors; `HexalithEventStoreVersion=8.2.2` and `HexalithCatalogEventStoreVersion=8.2.2` from `Hexalith.Builds v6.28.0`. |
| BUG-02 | [Directory.Build.targets](../../Directory.Build.targets#L4-L34), [ConfigureFrontComposerFeedbackCandidate](../../Directory.Build.targets#L51-L53) | MSBuild eval on all 5 projects + [PackageModeDistinguishesCatalogSelectionFromExactSdkQualificationAsync](../../tests/Hexalith.Parties.Ci.Tests/AspireRuntimePreparationTests.cs#L1311-L1399) | Catalog `8.2.2` enables all seven constants (`HEXALITH_EVENTSTORE_REQUEST_PIPELINE`, `HEXALITH_EVENTSTORE_JWT_INVENTORY`, `HEXALITH_EVENTSTORE_RETIRED_PROJECTION_CALLBACK`, `HEXALITH_EVENTSTORE_QUERY_SELECTOR_BINDINGS`, `HEXALITH_EVENTSTORE_CATALOG_API`, `HEXALITH_EVENTSTORE_CATALOG_HOSTS`, `HES_CANCELLABLE_PROJECTIONS`). |
| BUG-03 | [Directory.Build.targets](../../Directory.Build.targets#L4-L34) | Explicit `-p:HexalithEventStoreVersion=8.2.2` MSBuild eval + [PackageModeDistinguishesCatalogSelectionFromExactSdkQualificationAsync](../../tests/Hexalith.Parties.Ci.Tests/AspireRuntimePreparationTests.cs#L1312-L1316) (`("8.2.2","8.2.2",null)`, `("7.5.1","8.2.2",null)`, `("7.5.1","8.2.2","7.5.1")`, `("8.2.0","8.2.2","8.2.0")`) | Caller override `8.2.2` enables all seven capabilities while preserving absent (`""`) or conflicting (`"7.5.1"`, `"8.2.0"`) `HexalithCatalogEventStoreVersion`. |
| BUG-04 | [Directory.Build.targets](../../Directory.Build.targets#L4-L26) | [CatalogApiAvailabilityDoesNotSelectNativeHosts](../../tests/Hexalith.Parties.Ci.Tests/AspireRuntimePreparationTests.cs#L1084-L1095) (`68/68`), [PackageModeDistinguishesCatalogSelectionFromExactSdkQualificationAsync](../../tests/Hexalith.Parties.Ci.Tests/AspireRuntimePreparationTests.cs#L1317-L1332) (`56/56`), [EventStoreTransportAndSelectorCapabilitiesRequireExactQualification](../../tests/Hexalith.Parties.Ci.Tests/AspireRuntimePreparationTests.cs#L1433-L1444) (`56/56`), [UnqualifiedEventStoreIgnoresAmbientQualifiedEventStore8Flag](../../tests/Hexalith.Parties.Ci.Tests/AspireRuntimePreparationTests.cs#L1632-L1670) (`1/1`) | `8.2.1`, `8.2.3`, `8.2.2-preview.1`, `8.2.2+foreign`, and `8.2.2.0` leave `HEXALITH_EVENTSTORE_REQUEST_PIPELINE`, `HEXALITH_EVENTSTORE_JWT_INVENTORY`, and `HEXALITH_EVENTSTORE_RETIRED_PROJECTION_CALLBACK` disabled (even under poisoned ambient `_PartiesQualifiedEventStore8=true`). |
| BUG-05 | [Directory.Build.targets](../../Directory.Build.targets#L4-L21), [EventStoreGatewayRoutingTests.cs](../../tests/Hexalith.Parties.Tests/Gateway/EventStoreGatewayRoutingTests.cs#L63-L70) | `EventStoreGatewayRoutingTests` on catalog `8.2.2`, explicit `-p:HexalithEventStoreVersion=8.2.2`, and standalone fallback `8.0.0` | `82/82` passed on catalog `8.2.2`, `82/82` on explicit `8.2.2`, and `82/82` on standalone `8.0.0` (`0` skipped). |
| BUG-06 | [prepare-native-admin-ui-artifact.py](../../scripts/prepare-native-admin-ui-artifact.py#L14) | [MappedPackageArtifactQualifiesTheDeliveredOwner](../../tests/Hexalith.Parties.Ci.Tests/NativeAdminUiBuildProfileTests.cs#L190-L194) (`"8.2.2"`) + independent HTTPS archive verification | Authenticated all five published `8.2.2` archives (`Admin.Abstractions`, `Client`, `Contracts`, `ServiceDefaults`, `SignalR`) at commit `8661a6bb00d325b47e5790bdee3bf254c1a3d1ea` against restored and deployed artifacts (`2/2` passed). |
| BUG-07 | [prepare-native-admin-ui-artifact.py](../../scripts/prepare-native-admin-ui-artifact.py#L110-L124), [validate-aspire-runtime-cohort.py](../../scripts/validate-aspire-runtime-cohort.py#L469-L515) | [VerifyNativeArtifact](../../tests/Hexalith.Parties.Ci.Tests/NativeAdminUiBuildProfileTests.cs#L447-L483) (repeat-build `-t:Rebuild` check + `NativeInput.targets` mutation) | Repeat `8.2.2` preparation exited `0` with newer `buildStartedNs` and valid manifest; mutating `NativeInput.targets` after qualification caused `validate-aspire-runtime-cohort.py --manifest` to exit non-zero with `drifted after completed build`. |
| BUG-08 | [prepare-native-admin-ui-artifact.py](../../scripts/prepare-native-admin-ui-artifact.py#L14), [Hexalith.Parties.EventStoreAdminUI.TestHost.csproj](../../tests/Hexalith.Parties.EventStoreAdminUI.TestHost/Hexalith.Parties.EventStoreAdminUI.TestHost.csproj#L103-L126) | [CleanHostedPackageRebuildQualifiesTheNativeOwner](../../tests/Hexalith.Parties.Ci.Tests/NativeAdminUiBuildProfileTests.cs#L198-L204) | Catalog `("package", null)` (`8.2.2`), explicit `("", "8.2.2")`, and retained explicit `("", "8.2.0")` all exited `0` under `-warnaserror` (`3/3` passed). |
| BUG-09 | [Hexalith.Parties.EventStoreAdminUI.TestHost.csproj](../../tests/Hexalith.Parties.EventStoreAdminUI.TestHost/Hexalith.Parties.EventStoreAdminUI.TestHost.csproj#L25-L31) | [RunCleanHostedPackageRebuild](../../tests/Hexalith.Parties.Ci.Tests/NativeAdminUiBuildProfileTests.cs#L266-L318) | Verified byte-for-byte `Hexalith.EventStore.Admin.UI.dll` match, `sdkVersion=8.2.2` across `native-admin-ui-artifact.tsv` / `prepared.json` / `native-owner.json`, `publicArchives` exact 5 packages, `type == "package"` for FrontComposer `Contracts`, `Contracts.UI`, and `Shell` in both `nativeDeps` and `hostDeps`, and exhaustive exact `8.2.2` EventStore package bindings. |
| BUG-10 | [prepare-native-admin-ui-artifact.py](../../scripts/prepare-native-admin-ui-artifact.py#L43-L49) | [MappedPackageArtifactRejectsUnqualifiedSdkVersions](../../tests/Hexalith.Parties.Ci.Tests/NativeAdminUiBuildProfileTests.cs#L502-L523) (`22/22`) + [ObserveNativePreparation](../../tests/Hexalith.Parties.Ci.Tests/NativeAdminUiBuildProfileTests.cs#L528-L569) | `8.2.1`, `8.2.3`, `8.2.2-preview.1`, `8.2.2+foreign`, `8.2.2.0` (plus all 17 retained unqualified inputs) exited `1` with `CompilerInvoked == false` before any `dotnet` process launch. |
| BUG-11 | [prepare-native-admin-ui-artifact.py](../../scripts/prepare-native-admin-ui-artifact.py#L42-L46) | [MappedPackageArtifactRejectsUnqualifiedSdkVersions](../../tests/Hexalith.Parties.Ci.Tests/NativeAdminUiBuildProfileTests.cs#L514-L523) + [ObserveNativePreparation](../../tests/Hexalith.Parties.Ci.Tests/NativeAdminUiBuildProfileTests.cs#L533-L565) | All 22 unqualified inputs removed pre-existing `prepared.json`, `target.txt`, `native-owner.json`, and `evidence.txt` markers before failing. |
| BUG-12 | [Directory.Build.targets](../../Directory.Build.targets#L4-L53), [ProjectionTransportPackageTests.cs](../../tests/Hexalith.Parties.UI.Tests/ProjectionTransportPackageTests.cs#L45) | 6 suites on `8.2.2` package-mode Release build | `ProjectionTransportPackageTests` `3/3`, `PartiesAuthenticationCompositionTests` `2/2`, `PartiesDomainServiceSecurityTests` `43/43`, `PartiesProcessEndpointTests` `13/13`, `HealthEndpointIntegrationTests` `15/15`, `ExternalRuntimeGraphTests` `62/62` (`0` skipped). |
| BUG-13 | [Directory.Packages.props](../../Directory.Packages.props#L25), [NativeAdminUiBuildProfileTests.cs](../../tests/Hexalith.Parties.Ci.Tests/NativeAdminUiBuildProfileTests.cs#L190-L204), [AspireRuntimePreparationTests.cs](../../tests/Hexalith.Parties.Ci.Tests/AspireRuntimePreparationTests.cs#L1139-L1150) | `AspireRuntimePreparationTests` (`293/293`), `NativeAdminUiBuildProfileTests` (`42/42`), standalone `8.0.0` `EventStoreGatewayRoutingTests` (`82/82`) | All 11 historical (`4.2.0`–`8.0.0`) native artifacts, `8.2.0` delivered owner and explicit hosted rebuild, older SDK matrix controls, and standalone `8.0.0` fallback passed with `0` skips. |
| BUG-14 | [NativeAdminUiBuildProfileTests.cs](../../tests/Hexalith.Parties.Ci.Tests/NativeAdminUiBuildProfileTests.cs#L190-L204), [AspireRuntimePreparationTests.cs](../../tests/Hexalith.Parties.Ci.Tests/AspireRuntimePreparationTests.cs#L1084-L1444) | Replay compiled final `Hexalith.Parties.Ci.Tests.dll` with `PARTIES_TEST_REPOSITORY_ROOT=$TMPDIR/unqualified-1a999052` (verbatim `1a999052` `Directory.Build.targets` + `scripts/prepare-native-admin-ui-artifact.py`) vs fixed candidate | Pre-fix red: failed on `8.2.2` across `CatalogApiAvailabilityDoesNotSelectNativeHosts` (`1/68`), `PackageModeDistinguishesCatalogSelectionFromExactSdkQualificationAsync` (`4/54` wave-1; `41/56` final incl. stale-receipt cleanup), `EventStoreTransportAndSelectorCapabilitiesRequireExactQualification` (`1/56`), `UnqualifiedEventStoreIgnoresAmbientQualifiedEventStore8Flag` (`1/1`), `MappedPackageArtifactQualifiesTheDeliveredOwner` (`1/2` on `8.2.2`), and `CleanHostedPackageRebuildQualifiesTheNativeOwner` (`2/3` on `package` and `""/8.2.2`). Post-fix green: `100%` pass (`293/293` + `42/42`, `0` skipped). |
| BUG-15 | N/A | Baseline inspection of `origin/main` `1a999052` and local `HEAD` `525d09a0` | No-change condition did not apply: `1a999052` failed `8.2.2` capability evaluation and native Admin UI preparation, and `525d09a0` lacked `8.2.2` delivered-owner qualification, explicit `8.2.2` clean rebuild, `8.2.1`/`8.2.3`/`8.2.2-*` pre-compiler refusal controls, and full `8.2.2` conflict/negative matrices. Ticket file left unmodified. |

## Independent review

High depth across three independent read-only review waves (7 independent reviewer runs total: Wave 1 Adversarial, Edge-Case Hunter, Verification Gap, and AC & Guardrail Auditor; Wave 2 Edge-Case & Verification Auditor and AC & Guardrail Reviewer; Wave 3 Final Sign-off Reviewer). Every confirmed in-scope finding was fixed and re-verified until Wave 3 returned clean **PASS** (`[]`):

- **Wave 1 fixes (confirmed and verified):**
  - **Ambient `_PartiesQualifiedEventStore8` reset (`Directory.Build.targets`):** Unconditionally reset `<_PartiesQualifiedEventStore8>false</_PartiesQualifiedEventStore8>` before conditional `true` assignment ([Directory.Build.targets](../../Directory.Build.targets#L4-L5)) and added `UnqualifiedEventStoreIgnoresAmbientQualifiedEventStore8Flag` ([AspireRuntimePreparationTests.cs](../../tests/Hexalith.Parties.Ci.Tests/AspireRuntimePreparationTests.cs#L1632-L1670)) proving ambient `_PartiesQualifiedEventStore8=true` fails on `1a999052` (`0/1`) and is blocked on the candidate (`1/1`).
  - **Repeat-build `-t:Rebuild` verification gap & native preparer hygiene (`scripts/prepare-native-admin-ui-artifact.py`, `NativeAdminUiBuildProfileTests.cs`):** Added `-m:1 -nr:false` to `-preprocess` and `-getProperty` MSBuild calls, unlinked stale `native-owner.json`, `evidence.txt`, and `native-owner.expanded.proj` prior to version validation, scrubbed ambient source/mapping env vars case-insensitively, added repeat-preparation coverage when `target.exists() == True` for `8.2.2` ([NativeAdminUiBuildProfileTests.cs](../../tests/Hexalith.Parties.Ci.Tests/NativeAdminUiBuildProfileTests.cs#L447-L473)), and verified stale `native-owner.json`/`evidence.txt` removal in `ObserveNativePreparation` ([NativeAdminUiBuildProfileTests.cs](../../tests/Hexalith.Parties.Ci.Tests/NativeAdminUiBuildProfileTests.cs#L533-L565)).
  - **Rebuild assertions, env isolation, and cross-cohort symmetry (`NativeAdminUiBuildProfileTests.cs`, `AspireRuntimePreparationTests.cs`, `MsbuildBatchEvaluator.cs`):** Added full case-insensitive Hexalith/Parties env scrubbing (`ScrubHexalithBuildEnvironment` and `EventStoreCatalogEnvironmentKeys` + case-insensitive `removedEnvironment` & `-nr:false` in `MsbuildBatchEvaluator.cs`), asserted `type == "package"` on both `nativeDeps` and `hostDeps` for FrontComposer and exhaustively across all `Hexalith.EventStore.*` entries (excluding `Admin.UI`), checked `prepared.json` `publicArchives`, added `8.2.0.0` symmetry rows and `8.2.0 <-> 8.2.2` cross-cohort conflicting-catalog rows, and tightened XML docs and best-effort temp cleanup.
- **Wave 2 fixes (confirmed and verified, Wave 3 PASS):**
  - **Live clean-vs-rebuild branch (`scripts/prepare-native-admin-ui-artifact.py`):** Captured `had_prior_build = (output / "build").exists() or (output / "build").is_symlink()` before `dotnet restore` (which creates `output/build`) and checked `raw_target.is_symlink()` before `.resolve()` ([prepare-native-admin-ui-artifact.py](../../scripts/prepare-native-admin-ui-artifact.py#L44), [#L96-L97](../../scripts/prepare-native-admin-ui-artifact.py#L96-L97), [#L111](../../scripts/prepare-native-admin-ui-artifact.py#L111)).
  - **Standalone fallback env isolation (`AspireRuntimePreparationTests.cs`):** Added `"HexalithSourceMappingMode"` to `EventStoreCatalogEnvironmentKeys` and passed it to `EvaluateStandaloneFallback` ([AspireRuntimePreparationTests.cs](../../tests/Hexalith.Parties.Ci.Tests/AspireRuntimePreparationTests.cs#L148), [#L1672-L1684](../../tests/Hexalith.Parties.Ci.Tests/AspireRuntimePreparationTests.cs#L1672-L1684)), then verified `184/184` pass under poisoned `HexalithSourceMappingMode=package _PartiesQualifiedEventStore8=true HexalithEventStoreVersion=9.9.9 HexalithCatalogEventStoreVersion=8.2.1 HexalithVersionsLoaded=true`.
- **Rejected / deferred out-of-scope review items (no action under Bug #21):**
  - Removing the catalog-identity branch for unqualified versions in `Directory.Build.targets` was rejected because `BUG-04` and `PackageModeDistinguishesCatalogSelectionFromExactSdkQualificationAsync` intentionally distinguish catalog-selected capabilities from exact EventStore 8 (`REQUEST_PIPELINE`, `JWT_INVENTORY`, `RETIRED_PROJECTION_CALLBACK`) and native UI qualification.
  - Expanding `ValidateHexalithEventStoreReferences` to Debug/analyzers or refactoring `ValidateFrontComposerReferences` (closed in Bug #20), normalizing pre-existing `949c233a` `MsbuildBatchCase.cs`/`MsbuildBatchEvaluationResult.cs` line endings, and creating a clean branch from `origin/main` remain outside Bug #21's scope.

## Guardrails & NOT VERIFIED

- **Guardrails preserved:**
  - Exact-version EventStore admission only (`8.0.0`, `8.2.0`, `8.2.2`); zero wildcard or range expansion; standalone fallback in [Directory.Packages.props](../../Directory.Packages.props#L25) remains `8.0.0`.
  - Zero edits to `Hexalith.CiCd`-owned files, `references/*`, `.gitlink-signoff.tsv`, or the Bug #21 ticket file ([bug-eventstore-8-2-2-lacks-package-qualification.md](bug-eventstore-8-2-2-lacks-package-qualification.md)).
  - Unchanged and uncredited holds: Bug #14 (Platform `HXW011` managed-preparation hold), Bug #19 (Memories `4.7.0` owner sign-off hold — unpushed `949c233a`'s `4.7.0` toggle is **not** credited), Bug #18 (held on #19), Story #9 (`PostShredDeliveryQualified=false`), and Epic 8 (`8.7`–`8.9`).
  - Routine `6.27.1` -> `6.28.0` module CLI and guide pin sync (`.config/dotnet-tools.json`, `README.md`, `docs/getting-started.md`, `docs/development-guide.md`) left untouched outside Bug #21.
  - No git commit or push performed; before pushing or running `python3 references/Hexalith.Builds/check.py` to exit `0`, commit or transplant Bug #21 cleanly onto a product branch created from current `origin/main` per `Hexalith.CiCd` branch rules without bundling unrelated local `949c233a`/`2df87ca6` holds.
- **NOT VERIFIED:**
  - Hosted GitHub Actions CI workflows and managed `hexalith-module prepare-build` profiles (separately blocked on Bug #14 Platform `HXW011`).
  - Full solution-wide `Hexalith.Parties.Tests` (3,000+ cases), `Hexalith.Parties.IntegrationTests`, live distributed Aspire/Dapr topology, EventStore `source`-mode routing, and Playwright browser execution (separately qualified for FrontComposer `6.6.2` under Bug #20).
  - Unrelated unpushed commits on local `main` (`949c233a` Memories `4.7.0` / CI-duration edits and `2df87ca6` Platform `v2.35.1` bump).
