---
title: "Native Admin UI rebuild fails with CS0757"
ticket: 18
status: blocked
interactive: true
review: medium
baseline_revision: "2b28004a5748e322a01f393fb1712a03d39e4f7f"
blocked_at: "2027-01-02"
blocked_reason: "Blocked on Bug #19: Builds v6.28.0 (1a999052) delivered Memories 4.7.0, but BUG-02-04 and BUG-07 await Bug #19 owner sign-off (29f3715e vs f816920c) and non-override qualification on the delivered cohort."
---

# Native Admin UI rebuild · 1 January 2027

**CS0757 fixed. Full qualification blocked by the pinned Memories server.**
Both [ticket runs](bug-native-admin-ui-rebuild-fails-with-cs0757.md#reproduction)
compiled and verified the UI and private host. Each stopped at the fifth
project, before publication of the runtime manifest. The same issue prevents
the standalone reuse build from producing its completion marker.

## What reached the compiler

Linux, SDK 11.0.101, net11.0, Builds 6.27.1, direct EventStore
`23bcf15b2730e408a3cf2667663bda2960015d31` and published SDK 8.2.0.
The combined baseline includes Bugs #14–17. Used `run-with-temp` and separate
output trees. Reproduced exit 1 with the exact command and empty artifacts.
Captured diagnostic Csc command lines, generated sources and evaluated
imports in separate runs. The private UI had 59 distinct C# inputs on all
paths, including one [AdminBackupApiClient declaration](../../references/Hexalith.EventStore/src/Hexalith.EventStore.Admin.UI/Services/AdminBackupApiClient.cs#L36).
Neither generated implementation appeared as a Compile item.

| Compiler input | Cold failure | Warm retry, standalone and corrected rebuild |
| --- | --- | --- |
| `~/.nuget/packages/microsoft.extensions.telemetry.abstractions/11.1.0/analyzers/dotnet/cs/Microsoft.Gen.Logging.dll` | `Logging.g.cs:13`, generator 11.1.0.0 | Same implementation |
| `~/.dotnet/packs/Microsoft.NETCore.App.Ref/11.0.1/analyzers/dotnet/cs/Microsoft.Extensions.Logging.Generators.dll` | `LoggerMessage.g.cs:17`, generator 11.0.15.7004 | Telemetry's restored target replaces it |
| Total analyzers | 24 | 23, identical paths including all 22 unrelated analyzers |

Both generated `Hexalith.EventStore.Admin.UI.Services.AdminBackupApiClient.LogUnavailable(ILogger)`
for `backup-create`. Package mode alone left `HexalithSourceMappingApplies`
unset. The host called `Restore;Build;GetTargetPath` in one MSBuild
evaluation. Restore created the native project's NuGet imports too late
for that evaluation. Retrying just the host with those files present passed.

Both paths loaded EventStore's directory configuration and the same Builds
`Props/Directory.Packages.props` and `Props/Logging.Build.targets`.
Preprocessing the native profile before and after restore found 163 and
187 files including the project. Only the restored evaluation loaded
`*.nuget.g.props` and `*.nuget.g.targets` with Telemetry's net8.0
buildTransitive imports. Its props set `DisableMicrosoftExtensionsLoggingSourceGenerator`
from empty to true. The Telemetry target removed the framework generator after
reference resolution. The EventStore Admin.Abstractions 8.2.0 transitive
target then ran the same guard as Builds.

The [private host](../../tests/Hexalith.Parties.EventStoreAdminUI.TestHost/Hexalith.Parties.EventStoreAdminUI.TestHost.csproj#L109)
now uses [separate restore and rebuild evaluations](../../scripts/prepare-native-admin-ui-artifact.py#L37)
for hosted packages, including explicit selection without a mapper.
Source mapping and prebuilt graph resolution retain their existing paths.
The [host package references](../../tests/Hexalith.Parties.EventStoreAdminUI.TestHost/Hexalith.Parties.EventStoreAdminUI.TestHost.csproj#L25)
also restore the shell and both contracts at the centrally selected version.
The owner receives that selection. No analyzer, generator, verifier,
warning policy, dependency version, external source or gitlink changed.

## Remaining owner dependency

The pinned Memories server `29f3715e0b50226860aee9042cc6d94f31338575`
uses `TenantDeletionEvidence` and `IPubSubAdmissionFreshness`, introduced
in `f5a0fba9` and `6f12ef7a`. Published Contracts and EventStore 4.6.0
identify source `a276183a4dcd3d92202ba6265d991620ff904448`, ten commits
earlier. The isolated reproduction exits 1 with eight CS0246 errors and
one SYSLIB1030. Memories maintainers must deliver compatible executable
source and packages before Parties can qualify the direct pins.

```bash
HexalithSourceMappingMode=package dotnet build \
  references/Hexalith.Memories/src/Hexalith.Memories.Server/Hexalith.Memories.Server.csproj \
  -c Release --artifacts-path "$TMPDIR/memories" --disable-build-servers \
  -t:Rebuild -m:1 -warnaserror -p:HexalithUsePublishedSdkForHostedTests=true \
  -p:HexalithPartiesRuntimeTargetFramework=net11.0 \
  -p:CustomAfterMicrosoftCommonProps="$PWD/scripts/PartiesHostedRuntime.props" \
  -p:HexalithEventStoreVersion=8.2.0 -p:HexalithMemoriesVersion=4.6.0 \
  -p:HexalithCommonsVersion=3.0.10
```

## Verification scope

Ran the [audited standalone build](../../docs/development-guide.md#2-build)
and the [reuse regression](../../docs/ci.md#local-verification) separately.
The latter uses the unmapped solution graph. Exported the existing catalog
versions for both builds and the verifier to avoid older unmapped defaults.

```bash
export HexalithEventStoreVersion=8.2.0 HexalithCatalogEventStoreVersion=8.2.0
export HexalithTenantsVersion=8.3.0 HexalithMemoriesVersion=4.6.0
export HexalithFrontComposerVersion=6.6.2 HexalithMcpCliVersion=6.0.6 HexalithCatalogMcpCliVersion=6.0.6
for pass in 1 2; do
  dotnet build Hexalith.Parties.Standalone.slnx -c Release \
    -p:UseHexalithProjectReferences=false -p:UseNuGetDeps=true \
    -p:NuGetAudit=true -p:NuGetAuditMode=all -p:NuGetAuditLevel=low -warnaserror
done
python3 scripts/verify-incremental-runtime-reuse.py
```

On the direct pins both builds exited 1. The verifier exited 1 because
`solution-build-completed.json` did not exist. For the separately authorized
**release-source control**, exported the unmodified Memories 4.6.0 commit
with `git archive` into a separate disposable copy. Kept all package versions
and other direct sources identical. Only that control can demonstrate the
remaining end-to-end checks here. Its receipts cannot qualify the pinned tree.

## Verification & AC Proof

| ID | Implementation (file:line) | Executed Test / Command | Observed Result |
| --- | --- | --- | --- |
| BUG-01 | [Hosted selection](../../tests/Hexalith.Parties.EventStoreAdminUI.TestHost/Hexalith.Parties.EventStoreAdminUI.TestHost.csproj#L111) | [CleanHostedPackageRebuildQualifiesTheNativeOwner](../../tests/Hexalith.Parties.Ci.Tests/NativeAdminUiBuildProfileTests.cs#L23), diagnostic builds | Cold CS0757 before. One generated implementation after, identical source and analyzer lists to standalone. |
| BUG-02 | [Preparation](../../scripts/prepare_aspire_runtime_hosts.py#L123) | Exact ticket command, empty path | **Blocked** on direct Memories after four verified projects. Control exited 0 with warnings as errors. |
| BUG-03 | [Native rebuild](../../scripts/prepare-native-admin-ui-artifact.py#L37) | Same command, same path | **Blocked** at the same owner. Reverified native bytes. Control exited 0 on the same path. |
| BUG-04 | [Runtime verifier](../../scripts/validate-aspire-runtime-cohort.py#L540) | Reopened each manifest with the expected projects, Release, net11.0, SDK 8.2.0 and family versions | **Blocked** for full pinned manifest. Control verified 11 projects and 25 official archives after each run. |
| BUG-05 | [Invalidation](../../scripts/prepare_aspire_runtime_hosts.py#L129) | Pinned failures and control with previous success marker | Both injected failures (CS1029 and a corrupted deployed SDK DLL) exited 1. Neither left a completed runtime manifest. The pinned failures also left none. |
| BUG-06 | [Output hashes](../../scripts/validate-aspire-runtime-cohort.py#L398) and [input hashes](../../scripts/runtime-build-marker.py#L134) | Changed gateway DLL and hosted props independently before reuse | Each control exited 1 and removed the previous marker. Pinned owner also rejected all six byte changes below. |
| BUG-07 | [Prebuilt resolution](../../tests/Hexalith.Parties.EventStoreAdminUI.TestHost/Hexalith.Parties.EventStoreAdminUI.TestHost.csproj#L133) | Two audited builds and `verify-incremental-runtime-reuse.py` | **Blocked** on direct Memories. Both control builds and verifier exited 0. Rechecked 13/13 receipts. All 13 entry DLLs predated the incremental build and retained timestamps and SHA-256. Only SDK property queries ran during reuse. |
| BUG-08 | [Regression](../../tests/Hexalith.Parties.Ci.Tests/NativeAdminUiBuildProfileTests.cs#L23) | Baseline command and new test on the old host | Both reproduced CS0757, so the no-change condition does not apply. |

### Control manifest digests

| Control output | SHA-256 of `runtime-profile/Release/prepared.json` |
| --- | --- |
| Clean rebuild | `6b6a6fe5b0216e27a6c1371693c511eac99c5a288733542fa21ee2251fd0966e` |
| Repeated rebuild | `30de6aeb621d645cff68931d10531f468d1da6b2bd056053046fe2e4889541e3` |
| Incremental reuse | `1379d0eb21035ab951da8b782b99c26b19d842f1b51af9e80065093a70162ea8` |

### Integrity and regressions

The pinned clean and repeat native manifests had SHA-256
`cd087877aac286ab3413e440613abd59d755cbd5f2803ed03aced300a5ed0444` and
`eed5e44688df7b3d7e1df7a2f0029e9ca44f93e2fcde0f9c784039e7bd409a9e`.
Verified each owner receipt digest and all 392 files. Admin.Abstractions,
Client, Contracts, ServiceDefaults and SignalR came from published
`73f7c664e8323be142acf45e5019de3c5e33e31b`. Checked each deployed DLL
against its archive and the UI against the owner. Repeated the comparison
for the standalone host and integration output. The private host receipt
also bound the three FrontComposer packages.

The verifier refused separate changes to the owner receipt, a public archive,
the owner UI, the owner SDK DLL, the host UI copy and the host shell DLL.
Both receipts verified again after restoring the disposable bytes.

The mapped standalone build exited 0 with zero warnings and errors.
Ran the built Release assemblies with `dotnet <assembly> -class <FQN>`
and the full Parties.Tests assembly without filters.

- NativeAdminUiBuildProfileTests passed 35/35, including the 11 historical
  SDK controls, import drift and 17 exact-version refusals before compiler
  invocation. AspireRuntimePreparationTests passed 234/234.
  NativeAdminUiAssetStagingTests and MemoriesRefreshCompilationTests
  passed 59/59 together.
- PrivateAdminUiCompositionTests and PrivateAdminUiAuthenticationTests passed
  10/10 including all four original HTTP cases. Parties.Tests passed
  3,132/3,132 on the final candidate. An earlier run during parallel builds
  failed only `SemanticSearchPerformanceBenchmarkTests.Search_10KEntries_CompletesWithin500ms`
  at 516 ms. The initial and final full runs passed without threshold changes.
- Python discovery under `scripts` passed 33 runtime and 9 catalog checks.
  `bash scripts/check-no-warning-override.sh` and `git diff --check` passed.

**NOT VERIFIED** — hosted CI, browsers and live topology.
`dotnet tool run hexalith-module -- debug --manifest module/hexalith.module-manifest.v2.json`
exited 2 with HXR012. The isolated Dapr home did not report CLI 1.19.1
and runtime 1.19.3. Bug #14 retains its independent Platform hold.

## Review

Medium, independent two-pass review on the session model with follow-up
inspection. Covered the diff, shared callers, dependency selection, receipt
and reuse contracts, test cases and verification logs. Confirmed and fixed
three findings. No rejected findings or remaining code findings.

- The strict verifier rejected loose FrontComposer assembly references
  `6.6.2.0` after compilation succeeded. The host now restores the three
  matching packages. The regression failed on the missing package identity.
- Explicit hosted SDK selection with no mapping mode also reproduced
  CS0757. Both hosted variants now use the same isolated preparer.
- The explicit SDK case selected FrontComposer 6.6.1 for the host and 6.6.2
  for the owner. The [host now forwards its evaluated version](../../tests/Hexalith.Parties.EventStoreAdminUI.TestHost/Hexalith.Parties.EventStoreAdminUI.TestHost.csproj#L116).
  The empty-mode test reproduced the split without an environment override.
