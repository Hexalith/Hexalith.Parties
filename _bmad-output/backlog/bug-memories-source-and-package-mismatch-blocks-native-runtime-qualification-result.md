---
title: "Memories source and package mismatch blocks native runtime qualification"
ticket: 19
status: done
baseline_revision: "2b28004a5748e322a01f393fb1712a03d39e4f7f"
verified_revision: "2a64ddcc6f1154e124945d092938eb612f69a489"
accepted_at: "2027-01-02"
accepted_by: "jpiquot"
interactive: true
review: high
---

# Memories compatibility · Accepted 2 January 2027

**Accepted (`done`) on 2 January 2027.** All four Stage 1–4 gates passed on the centrally delivered `Hexalith.Builds v6.28.0` graph with explicit dated maintainer approvals (`jpiquot`, `2027-01-02`), zero version overrides, and all 17 acceptance criteria verified against committed Parties `2a64ddcc6f1154e124945d092938eb612f69a489`.

## Approved selection, owners, and rollback (BUG-01 & BUG-02)

- **Approving owners and dates (2027-01-02):**
  - **Builds & CiCd delivery:** Stage 2 (`Hexalith.Builds v6.27.3` -> `v6.28.0` at `50bc1e26ce3771775bb7be1ad49bb38692de382a`, `Props/release-declarations.json` `memories/4.7.0`) and Stage 3 (`Hexalith.CiCd` delivery run `53281148235`, `c6f11a88513bd35c374643c61b0a4cc9454bdc83` -> Parties `origin/main` `1a99905209b2e852ebe2a71388ea4ff0f8188e77`).
  - **Memories owner (`jpiquot`, 2027-01-02):** Stage 1 real-backend qualification (`Hexalith.Memories` `57cf3221`, FalkorDB `8.2.3` + Redis Stack `7.4.7`) passed on `v4.7.0` (`f816920c839893ced2eefa924e9ab67d160dd6f1`, `"fix(tenants): prevent metrics reads from recreating deleted graphs"`) while prior pin `29f3715e` failed the live deleted-graph negative control. Approved advancing `references/Hexalith.Memories` to `f816920c839893ced2eefa924e9ab67d160dd6f1` (`v4.7.0`) with a dated `validated-advance` row in [`.gitlink-signoff.tsv`](../../.gitlink-signoff.tsv#L1151-L1158) and release-governance gitlink validation via `python3 references/Hexalith.Builds/check.py` + exact gitlink/signoff verification in place of retired `scripts/gitlink-rc-gate.sh`.
  - **Parties runtime, search, and release owner (`jpiquot`, 2027-01-02):** Approved the centrally delivered `Hexalith.Builds v6.28.0` package graph (`Memories 4.7.0`, `EventStore 8.2.2`, `Tenants 8.3.1`, `CommunityToolkit.Aspire.Hosting.Dapr 17.0.2`, `FrontComposer 6.6.2`, `Commons 3.0.10`, `McpCli 6.0.6`), exact `Memories 4.7.0` refresh activation (`Directory.Build.targets`) with retained `4.6.0` + `4.7.0` stale-reference refusals, `hexalith.builds.module.cli` `6.27.1` -> `6.28.0` sync, ratification of tagged `Hexalith.Platform v2.35.1` (`8ded2ad7e8c8d3c67d2204201e929db24c167a0c`) under `jpiquot`, rollback plan, and Bug #19 closure.
- **Adopted revisions and catalog (`2a64ddcc6f1154e124945d092938eb612f69a489`):**
  - `references/Hexalith.Builds`: `50bc1e26ce3771775bb7be1ad49bb38692de382a` (`v6.28.0`)
  - `references/Hexalith.Memories`: `f816920c839893ced2eefa924e9ab67d160dd6f1` (`v4.7.0`)
  - `references/Hexalith.Platform`: `8ded2ad7e8c8d3c67d2204201e929db24c167a0c` (`v2.35.1`)
  - `references/Hexalith.EventStore`: `23bcf15b2730e408a3cf2667663bda2960015d31` (published SDK `8.2.2` from `8661a6bb00d325b47e5790bdee3bf254c1a3d1ea`; `Client` SHA-256 `ee882e15098fd717e6fbe99eb6f168739b2b10f30bdb638f62db58543422900e`, `Contracts` `aeb28aa6095bb09f38891d27cb7cbce3c2f5c72f55930441472cab93745d2937`)
  - `references/Hexalith.Tenants`: `25ce2e279a43bf75eb91c96e2839f6a76c1689f1` (published `8.3.1` from `d1bb61803ca8d22bf77085546307c7121498c6f1`; `Contracts` SHA-256 `a13be5cc03d16183bab5775764002e2c77de9ecb325efad9c444995a8c6f9434`)
  - All seven `Hexalith.Memories.*` `4.7.0` archive digests match the verified table below (`f816920c`).
- **Rollback plan:** On any pre-push failure, discard uncommitted/unpushed changes and keep `origin/main` unchanged. On any post-rollout failure, stop rollout and revert only to a previously approved complete deployment under release control; never downgrade only `Hexalith.Memories.*` libraries back to `4.6.0` against server `f816920c` (which fails compilation with `CS0246`/`SYSLIB1030`).

## Stage 4 Verification & AC Proof (`2a64ddcc`, zero version overrides)

Executed on Linux, .NET SDK `11.0.101`, `net11.0`, Python `3.14.4`, `hexalith-module 6.28.0+50bc1e26ce3771775bb7be1ad49bb38692de382a`, in clean `run-with-temp` clones of committed `2a64ddcc6f1154e124945d092938eb612f69a489` with zero diagnostic patches and zero `-p:Hexalith*Version=` overrides on delivered runs:

| ID | Executed Test / Command | Observed Result |
| --- | --- | --- |
| BUG-01 | Recorded `jpiquot` `2027-01-02` approvals, exact revisions, catalog, official archive digests, `.gitlink-signoff.tsv`, and rollback plan | **PASS.** All 7 `Memories 4.7.0`, `EventStore 8.2.2`, and `Tenants 8.3.1` archive digests and commits verified. |
| BUG-02 | Verified zero unmet approval, delivery, or compatibility conditions remain | **PASS.** All three owner decisions met; Bug #18 kept blocked for separate reassessment, Bug #14 and Bug #21 kept independent. |
| BUG-03 | `python3 -B scripts/verify-memories-hosted-rebuild.py` (verbatim on `f816920c` + `EventStore 8.2.2`) | **PASS.** `4.6.0` exited `1` (7× `CS0246` `TenantDeletionEvidence`, 1× `CS0246` `IPubSubAdmissionFreshness`, 1× `SYSLIB1030`); `4.7.0` exited `0`, 0 warnings/0 errors, all 4 restored archives and SDK binaries verified. |
| BUG-04 | Clean `HexalithSourceMappingMode=package bash scripts/prepare-aspire-runtime-hosts.sh --configuration Release --artifacts-path "$RT_OUT"` (empty path, zero overrides) | **PASS.** Exit `0`, manifest SHA-256 `898dcb147c6bdcb2c70e8599438fd376cd1d824f5b86b1192c100679b149ed37`. |
| BUG-05 | Same preparation command repeated on same path without cleanup (zero overrides) | **PASS.** Exit `0`, zero `CS0757`, manifest SHA-256 `9df4e82b4d179380cb223046a23bf0260dbb740dd0387d874943ffd551d04080`. |
| BUG-06 | Independent `verify_manifest` reopening of every project, native owner receipt, 392 bound files, 5 EventStore SDK archives, 25 official archives, and host UI copy after Pass 1 & Pass 2 | **PASS.** Both passes verified **11 projects**, **25 official archives**, **79 bound SDK binaries**, native manifest (`34f2b3d5...` / `b59f6320...`), owner receipt (`0bbd520e...` / `d9e4e34a...`), **392/392 bound files**, **5 SDK archives**, and byte-identical host UI copy. |
| BUG-07 | 4 failure-invalidation trials: `CS1029` `#error` in gateway host (empty & after prior success) + deployed `Hexalith.EventStore.Client.dll` drift (empty & after prior success) | **PASS.** All 4 exited `1` and left no usable `prepared.json` (removing prior manifest after success). |
| BUG-08 | 6 independent tamper trials (native owner receipt, official `EventStore.Client` archive, owner UI DLL, owner Client DLL, host UI copy, host `FrontComposer.Shell.dll`) with restore & clean native+host re-verification between trials + 2 reuse drift trials (`scripts/PartiesHostedRuntime.props`, gateway entry DLL) | **PASS.** All 6/6 tamper trials and 2/2 reuse drift trials rejected with exit `1` (reuse trials removed `prepared.json`). |
| BUG-09 | 2 audited standalone Release builds (`Hexalith.Parties.Standalone.slnx`, separate tree, delivered `8.2.2`/`8.3.1`/`4.7.0`/`6.6.2`/`6.0.6`) + `runtime-build-marker.py verify` | **PASS.** Build 1 exit `0` / verify `0` (marker `5c29ce74...`, 50 projects); Build 2 exit `0` / verify `0` (marker `a23911ba...`). |
| BUG-10 | `python3 scripts/verify-incremental-runtime-reuse.py` + independent `verify_manifest` reopen | **PASS.** Exit `0`, **13 receipts** (`12 runtime`, `1 catalog`), **28 official archives**, **111 bound SDK binaries**, reuse manifest SHA-256 `73517c11c23e89cd4354aadc2c4624dc500c1d87a00daad1ff1f182624e79152`. |
| BUG-11 | Intersected all 13 receipt target DLLs across Build 1, Build 2, and Reuse | **PASS.** **13/13** entry DLLs predated Build 2 (`st_mtime_ns < buildStartedNs`) and preserved exact nanosecond `st_mtime_ns` and SHA-256 across all three checkpoints. |
| BUG-12 | Injected `dotnet build`, `dotnet restore`, and `dotnet msbuild test.csproj -getProperty:TargetPath -t:Build` individually via disposable `BASH_ENV` ignoring caller exit | **PASS.** All 3/3 forbidden SDK operations rejected with exit `1`; normal reuse allowed only property queries. |
| BUG-13 | Mapped Release build (`-p:HexalithSourceMappingMode=package -p:HexalithSourceMappingApplies=true`), 6 deployed `Client.Rest`/`Contracts` `4.7.0` archive byte checks, `-list tests` parity, and Search recovery/cleanup suites | **PASS.** Mapped standalone native manifest SHA-256 `8de9012138db28e004463fea68627053bbcd5ef83df6451f7b130db8782e6b08`; all 6 deployed `4.7.0` DLLs matched official NuGet archives; `-list tests` byte-identical between `4.6.0` and `4.7.0` (`1,069` lines, SHA-256 `0116d18e12b28d7630f95ed6ea967c6967aff8f395ea6f8b7d75059c5bd3634f`); Search refresh/recovery/cleanup passed **89/89** on delivered `4.7.0` and **89/89** on retained `4.6.0`. |
| BUG-14 | `MemoriesRefreshCompilationTests` (68 cases including 5 `4.6.0` + 5 `4.7.0` stale-reference cases), real `--no-restore` `4.6.0 -> 4.7.0` build, and unqualified `4.7.0` control | **PASS.** `MemoriesRefreshCompilationTests` **68/68** (split, adjacent, prerelease, metadata, 4-part disabled; `4.6.0` retained); real stale `4.6.0 -> 4.7.0` `--no-restore` exited `1` (`Restore Memories 4.7.0`); unqualified `4.7.0` control exited `1` (`71/78`, 7 failed). |
| BUG-15 | `python3 -B scripts/verify-memories-hosted-rebuild.py` (`f816920c`, `EventStore 8.2.2`) | **PASS.** Exit `0` confirming `4.6.0` exit `1` vs `4.7.0` exit `0`. |
| BUG-16 | Complete regression matrix on committed `2a64ddcc` (zero skips, zero failures) | **PASS.** `MemoriesRefreshCompilationTests` **68/68**, `NativeAdminUiAssetStagingTests` **3/3**, `NativeAdminUiBuildProfileTests` **35/35**, `AspireRuntimePreparationTests` **268/268**, `PrivateAdminUiCompositionTests` + `PrivateAdminUiAuthenticationTests` **10/10**, `PrivateCatalogWorkloadAuthenticationTests` + `PartiesAspireTopologyFixtureTests` **27/27**, `ProjectionTransportPackageTests` **3/3**, `PartiesAuthenticationCompositionTests` + `AppHostTenantsTopologyTests` **36/36**, Health/Erasure/KeyCustody/Security **55/55**, `ConfiguredComponentHealthCheckTests` + `DaprSidecarHealthCheckTests` **7/7**, Search validator/indexer/erasure/inventory + ProjectionAdapter **156/156**, `EventStoreGatewayRoutingTests` **82/82** each on catalog `8.2.2`, explicit `8.2.0`, and standalone fallback, full `Hexalith.Parties.Tests` **3,132/3,132**, Python runtime **62/62**, Python catalog **15/15**, `check-no-warning-override.sh` **OK**. |
| BUG-17 | Original `origin/main` `1a999052` control | **N/A.** Original pins failed hosted rebuild on `4.6.0` and failed `v6.28.0` exact selectors; edits were required. |

**Cross-ticket mapping:** Bug #18 `BUG-02`, `BUG-03`, `BUG-04`, and `BUG-07` map to Bug #19 `BUG-04`, `BUG-05`, `BUG-06`, and `BUG-09`–`BUG-12` above; Bug #18 remains blocked for explicit separate reassessment on this approved candidate. Bug #14 (`Platform` `BUG-05` managed-prep proof) and Bug #21 (`EventStore 8.2.2` native UI/matrix qualification) remain independent. Hosted GitHub Actions CI, live distributed Aspire/Dapr topology, and production authorization remain separate.

---

# Historical diagnostic record · 1 January 2027 (preserved)

**Blocked (historical).** The maintainer authorized diagnostics only on 1 January. No owner
approved a pair. The delivered server fails with 4.6.0. Overriding the family
to 4.7.0 fixes compilation but disables explicit refresh. An isolated proposal
for the exact 4.7.0 pair passed the runtime checks below. No production selector,
catalog, gitlink, signoff or managed file changed.

## Decisions required

| Owner | Unmet condition |
| --- | --- |
| Memories | Confirm support for server `29f3715e0b50226860aee9042cc6d94f31338575` with 4.7.0 from `f816920c839893ced2eefa924e9ab67d160dd6f1`. Resolve the deleted-graph risk below or require that exact forward server revision. |
| Builds and CiCd | Publish the family selection and deliver it to Parties. [Delivered Builds 6.27.1](../../references/Hexalith.Builds/Props/Directory.Packages.props#L34) at `2d3665a65ca6647b57537dffa4351f0e4e8e659d`, [6.27.2](https://github.com/Hexalith/Hexalith.Builds/blob/v6.27.2/Props/Directory.Packages.props) and Builds main all select 4.6.0. Checked GitHub on 1 January, including the Parties default branch gitlink. |
| Parties runtime, search and release | Approve the exact graph and refresh behavior with names and dates. Repeat all checks on the centrally delivered graph without the diagnostic override. No release authorization here. |

**Tenant isolation.** The [four-commit difference](https://github.com/Hexalith/Hexalith.Memories/compare/29f3715e0b50226860aee9042cc6d94f31338575...f816920c839893ced2eefa924e9ab67d160dd6f1)
includes a server-only [metrics correction](https://github.com/Hexalith/Hexalith.Memories/commit/f816920c839893ced2eefa924e9ab67d160dd6f1).
A telemetry snapshot can outlive tenant deletion. The [pinned query](../../references/Hexalith.Memories/src/Hexalith.Memories.Server/Tenants/TenantMetricsService.cs#L216)
can recreate an empty graph after deletion. The release uses a read-only
query and handles a missing key. Published libraries cannot change that
compiled server method. Review found no evidence of cross-tenant disclosure.
Require owner evidence that metrics leave the deleted graph absent on a real
backend. The other source change concerns packaging of the private
AccessTelemetry.Contracts helper.

**Rollback.** Discard the disposable candidate on any failure. Retain the
unchanged checkout and block release. After a future rollout failure, stop
rollout and restore only a previously approved complete deployment under
release control. Changing the libraries alone back to 4.6.0 breaks this pin.
No fallback authorization, evaluation of an alternate gitlink or signoff.
Any pin change needs exact approval, a real dated `validated-advance` row
and a release-governance decision on validation given the removed
`scripts/gitlink-rc-gate.sh`. The [ticket's rollback conditions](bug-memories-source-and-package-mismatch-blocks-native-runtime-qualification.md#resolution-and-ownership)
still apply.

## Reproduction

Linux, SDK 11.0.101, net11.0, Commons 3.0.10, Builds and module CLI 6.27.1.
Use `run-with-temp bash` and put source copies and outputs under its
`$TMPDIR`. Used local shared clones of the baseline and its 11 direct owners,
checked each HEAD against `git rev-parse HEAD:<path>`, and overlaid the working
changes including the uncommitted #18 repair. Its two-file Git diff SHA-256
is `b4d5336844d70d3b09f8a9df1e0c4b2c0d67826d3e4dda5df83721b83f33b60f`.
EventStore owner `23bcf15b2730e408a3cf2667663bda2960015d31` uses published
8.2.0 from `73f7c664e8323be142acf45e5019de3c5e33e31b`. Keep historical
EventStore v7.3.0 available. No nested submodules.

1. In the unchanged candidate run `python3 -B scripts/verify-memories-hosted-rebuild.py`.
   It checks the clean gitlink, rebuilds twice with warnings as errors,
   checks the failure signature, authenticates the four restored Memories
   packages on each path and checks deployed SDK binaries on success.
2. Run the [mapped Release build](../../docs/development-guide.md#2-build)
   flags on `tests/Hexalith.Parties.Tests/Hexalith.Parties.Tests.csproj`
   in separate artifact directories with `-p:HexalithMemoriesVersion=4.6.0`
   and `4.7.0`. Run each DLL with `-list tests` and the three Search classes.
   Query `dotnet msbuild <project> -nologo -p:Configuration=Release -p:HexalithSourceMappingMode=package -p:HexalithMemoriesVersion=4.7.0 -t:ConfigureMemoriesSourceCompilation -getProperty:MemoriesSourceRefreshSupported,DefineConstants -getItem:AssemblyMetadata`.
3. **Disposable experiment only.** In a separate copy add exactly
   `or '$(HexalithMemoriesVersion)' == '4.7.0'` after the 4.6.0 condition
   at [line 77](../../Directory.Build.targets#L77). Keep both package identity
   checks and resolved-reference checks. Change only the expected exact
   4.7.0 test row to true in this copy. Keep the 4.6.0 catalog expectation.
   Run the mapped standalone build with `-p:HexalithMemoriesVersion=4.7.0`.
   Run the following in fresh, separate trees with that same selector.
   For the delivered control leave the selector unchanged, omit the override
   on preparation and use 4.6.0 on the unmapped graph.

```bash
export RUNNER_TEMP="$TMPDIR"
for pass in 1 2; do
  HexalithSourceMappingMode=package HexalithMemoriesVersion=4.7.0 \
    bash scripts/prepare-aspire-runtime-hosts.sh --configuration Release \
    --artifacts-path "$RUNNER_TEMP/parties-runtime-artifacts"
  # Reopen every project before the next pass.
done

# Use a separate unmapped solution tree for build reuse
export HexalithEventStoreVersion=8.2.0 HexalithCatalogEventStoreVersion=8.2.0
export HexalithTenantsVersion=8.3.0 HexalithMemoriesVersion=4.7.0
export HexalithFrontComposerVersion=6.6.2 HexalithMcpCliVersion=6.0.6 HexalithCatalogMcpCliVersion=6.0.6
for pass in 1 2; do
  dotnet build Hexalith.Parties.Standalone.slnx -c Release \
    -p:UseHexalithProjectReferences=false -p:UseNuGetDeps=true \
    -p:NuGetAudit=true -p:NuGetAuditMode=all -p:NuGetAuditLevel=low -warnaserror
  python3 scripts/runtime-build-marker.py verify --configuration Release
  # Snapshot the SHA-256 and st_mtime_ns of marker.projects keys.
done
python3 scripts/verify-incremental-runtime-reuse.py
```

Reopened each project using `verify_manifest` from
[the production verifier](../../scripts/validate-aspire-runtime-cohort.py#L540)
with the expected project paths, Release, 8.2.0, all four family versions
and net11.0. Compared role, identity, receipt digest and every bound file.
Compared official archives with restored archives and their runtime entries
with deployed bytes. In the mapped solution checked all six Client.Rest
and Contracts copies across Parties, Parties.Tests and Runtime.IntegrationTests
against 4.7.0 assets and archive bytes. Each emitted enabled metadata.
The unrelated Parties.Contracts project remained outside the selector.

## Verification & AC Proof

All successful 4.7.0 checks below are diagnostic. **Adopted graph NOT VERIFIED.**

| ID | Implementation (file:line) | Executed Test / Command | Observed Result |
| --- | --- | --- | --- |
| BUG-01 | [Owner conditions](bug-memories-source-and-package-mismatch-blocks-native-runtime-qualification.md#resolution-and-ownership) | Checked gitlinks, tags, catalog, NuGet metadata and owner decision | Blocked. No dated approvals. Revisions, digests and rollback above and below. |
| BUG-02 | [Catalog](../../references/Hexalith.Builds/Props/Directory.Packages.props#L34) | Ticket CLI mark blocked | Blocked with all three outstanding owner decisions. |
| BUG-03 | [Hosted build](../../scripts/verify-memories-hosted-rebuild.py#L36) | Isolated Rebuild | 4.6.0 exit 1, eight CS0246 and one SYSLIB1030. 4.7.0 exit 0, zero warnings and errors. |
| BUG-04 | [Prepare](../../scripts/prepare_aspire_runtime_hosts.py#L123) | First original command, empty path | Diagnostic exit 0. |
| BUG-05 | [Rebuild](../../scripts/prepare_aspire_runtime_hosts.py#L180) | Same path without cleanup | Diagnostic exit 0, no CS0757 on either run. |
| BUG-06 | [Verifier](../../scripts/validate-aspire-runtime-cohort.py#L540) | Independent reopening and SDK byte comparison | Each run verified 11 projects and 25 official archives. Native receipts each bound 392 files and five archives. |
| BUG-07 | [Invalidation](../../scripts/prepare_aspire_runtime_hosts.py#L129) | Added a gateway test host source with `#error` or replaced deployed EventStore.Client.dll with appended drift after gateway build | CS1029 and SDK mismatch each exited 1, both with empty output and separately after success. All four left no prepared manifest. |
| BUG-08 | [Files](../../scripts/validate-aspire-runtime-cohort.py#L449) and [inputs](../../scripts/runtime-build-marker.py#L134) | Six independent byte mutations and two reuse changes below | All rejected with exit 1. |
| BUG-09 | [Solution markers](../../Directory.Solution.targets#L16) | Two audited Release builds and marker verification after each | All four commands exited 0. |
| BUG-10 | [Receipt identities](../../scripts/verify-incremental-runtime-reuse.py#L78) | Incremental verifier and independent reopening | Exit 0, 12 runtime and one catalog receipt, 28 official archives. Integration adds EventStore.Aspire, EventStore.Testing and Tenants.Testing. |
| BUG-11 | [Fingerprint](../../scripts/verify-incremental-runtime-reuse.py#L15) | Intersected the 50 marker entries with all 13 receipt target paths at three checkpoints | All 13 predated build two. Every nanosecond timestamp and SHA-256 matched after build two and after reuse. |
| BUG-12 | [SDK guard](../../scripts/verify-incremental-runtime-reuse.py#L33) | Injected `dotnet build`, `dotnet restore`, and `dotnet msbuild test.csproj -getProperty:TargetPath -t:Build` individually using disposable BASH_ENV with caller ignoring failure | Verifier exited 1 for each forbidden operation. Normal reuse allowed only property queries. |
| BUG-13 | [Refresh](../../src/Hexalith.Parties/Search/PartyMemoryIndexingService.cs#L102) | REST recovery, recovery and cleanup classes | Delivered 4.6.0 passed 89/89. Override alone passed 71/78, exit 1. Isolated exact selector passed 89/89. |
| BUG-14 | [Selector matrix](../../tests/Hexalith.Parties.Ci.Tests/MemoriesRefreshCompilationTests.cs#L50) | Exact, split, adjacent, prerelease, metadata, fourth component, stale references and disabled wire probe | Checkout 63/63. Unqualified 4.7.0 sent legacy false and revision 0 for input 23. Stale 4.6.0 references under the proposed 4.7.0 selection stopped compilation, exit 1. |
| BUG-15 | [Automated comparison](../../scripts/verify-memories-hosted-rebuild.py#L103) | Both original commands and automated comparison | Harness exit 0 for expected exits 1 and 0. Forward approval still missing. |
| BUG-16 | [Regression matrix](#regressions) | Direct xUnit execution and Python discovery | See counts below. |
| BUG-17 | [Original symptom](bug-native-admin-ui-rebuild-fails-with-cs0757-result.md#remaining-owner-dependency) | Current pins, unchanged repair | Failure reproduced. No-change condition does not apply. |

**Delivered control.** With the unchanged catalog and no Memories
override, both original preparations exited 1 at project five after
four verified projects. Neither left a completed manifest. Both audited
unmapped solution builds with 4.6.0 exited 1 with the same nine errors.
`python3 scripts/verify-incremental-runtime-reuse.py` exited 1 on missing
`solution-build-completed.json`.

**Bug #18 remains blocked.** Its BUG-02, BUG-03, BUG-04 and BUG-07 map
to #19 BUG-04, BUG-05, BUG-06 and BUG-09 through BUG-12 respectively.
Reassess separately on the approved delivery. Preserve [Bug #14's independent
Platform HXW011 hold](../initiative-parties/initiative-parties.md#platform-release-identity)
and the existing dispositions of Bugs #15–17.

## Integrity evidence

| Output | SHA-256 |
| --- | --- |
| Clean runtime | `1f7d5b0e49a18a473cb771f75de31169920a1f812c3fbc1859beb970bcdacd93` |
| Repeat runtime | `acf9a3ae6a08b3e099d30268e9d9f5cf7c15b46bfa5b200ca5cde04fa22e8b67` |
| Reuse runtime | `5c55ec326035a9d1a30247190b64b1cb421377be3a5c5f8aad0d05e108327a0e` |
| First solution marker | `4b030c9f68eff3dbd08234a6fae08ba568ec2d45c46dca5e362cd2356510ce99` |
| Second solution marker | `4df340b3551479eedd7e1bac1abff2a57bd40777bd03892bc3ad8d554d44a32e` |
| Clean native manifest | `1ebe96c8ba1194e72207deab43bf4d4c97d55a1c0bdf9ef819b2a069ea9c13ee` |
| Repeat native manifest | `552a5d218f720f3cab97287868c6512ac0239b08ad862999387603faa234f62a` |
| Mapped standalone native manifest | `0fcd1f88c4ae81645871238f225621613261df42122b89df4e9cdf943c8a5af6` |

Runtime manifests are `runtime-profile/Release/prepared.json`. Bound SDK
binary counts were 79, 79 and 111 respectively. The native manifests are
`native-admin-ui/qualified/prepared.json`. Recomputed the native owner
receipt digest and all 392 file hashes each time. Compared Admin.Abstractions,
Client, Contracts, ServiceDefaults and SignalR against their net11.0 entries
and UI copies against the owner, including the mapped host and integration
outputs. Reuse resolves the prebuilt UI through the solution graph.

Appended drift to one disposable copy at a time, restored the original
bytes, and reverified both native and host proofs between trials. Changed
the native owner receipt, official Client archive, owner UI and Client DLLs,
host UI copy and host FrontComposer.Shell DLL. Separately changed
`scripts/PartiesHostedRuntime.props` and the gateway entry DLL before
`bash scripts/prepare-aspire-runtime-hosts.sh --reuse-build true --include-memory-qualification true`.
Both trials removed the old manifest.

Verified all seven family archives per version via the NuGet flat container
and [archive_identity](../../scripts/validate-aspire-runtime-cohort.py#L135).
The nuspec repository commits were `a276183a4dcd3d92202ba6265d991620ff904448`
for 4.6.0 and [the v4.7.0 tag](https://github.com/Hexalith/Hexalith.Memories/releases/tag/v4.7.0)
at `f816920c839893ced2eefa924e9ab67d160dd6f1` for 4.7.0.

| Hexalith.Memories package | 4.6.0 SHA-256 | 4.7.0 SHA-256 |
| --- | --- | --- |
| Aspire | `2c14382f0ee52a66076d2d261229aa55b9f0eeff6416ed1a5ddd97eaa541ce64` | `0c65983f3f022b8eec0aaf16ded7f0e8eaa496f10f9f0b8731d940066796c314` |
| Client.Rest | `392a363a0a258648cca01545794778c99f305e397ea64b18b9e03875da39aecb` | `0abdf0c55d025bbaa091bb93c0032984e99bb38a5b4470d930e3ab252cb6976b` |
| Contracts | `2e852e2d71ce4baeceefe62fb8c8818f03a463060cdcc0404e19ce6ff0e10075` | `22d253b95be13e25c266a40012055f321bf5d2cea52f822bf7145c05c7e0f0dd` |
| EventStore | `8d111d300ba291b0e839141d510017265e87364eef4167a52f760a9c57ffc8d6` | `9f3a5d85ae997f7d27138c02986316c086862adee74c7e004be91f53559db840` |
| EventStoreExtensions | `46dd9797db035ce279a4b2c60623cf2d667bce791b969ef3fb59b5e75c9f8569` | `5993c2356c8df4763de68bbdbef0a67c609183dd62f42f6001e7842d1aaa004e` |
| ServiceDefaults | `d4b5ed3ee5b68827e188ab0d575953acc829475f453e6dc3b8a07045482895f2` | `9d3527b9f4ea8b0aa26cac0ee048eaa0c884f11360e92cc9217faf10793b5595` |
| Telemetry | `0b024ecc045756466f12a2a06ec26433e54a5d11adb3742cf0bb29331e1572f5` | `89b4bf85e1adc2491e84e2442372e9cb5b9806e6928225e62147428122929392` |

## Regressions

Every final diagnostic row exited 0 with zero failures, skips or unrun cases.
The checkout also passed 63/63 compilation cases with 4.7.0 disabled.
Ran `dotnet <Release assembly.dll> -class <fully qualified class>` and the
full Parties.Tests DLL with no filter. Compared `-list tests`. The 4.6.0
and diagnostic 4.7.0 lists matched byte for byte, 1,066 methods, SHA-256
`b91b45a66588a14a622f4af523f0fe2badc8602364c5b19c3da9833e085da485`.
The override alone lost ten methods and 11 focused cases. The seven failures
were the unconditional refresh test, changed mapping, superseded restart and
four uncertain cleanup cases for transport, 404, 410 and 503.

| Check | Baseline count | Diagnostic result |
| --- | ---: | ---: |
| NativeAdminUiBuildProfileTests including older owners, drift and refusals | 35 | 35/35 |
| AspireRuntimePreparationTests | 234 | 234/234 |
| NativeAdminUiAssetStagingTests | 3 | 3/3 |
| MemoriesRefreshCompilationTests | 56 | 63/63 |
| PrivateAdminUiCompositionTests and PrivateAdminUiAuthenticationTests | 4 + 6 | 10/10 |
| PrivateCatalogWorkloadAuthenticationTests and PartiesAspireTopologyFixtureTests | 6 + 21 | 27/27 |
| PartiesAuthenticationCompositionTests, AppHostTenantsTopologyTests, ProjectionTransportPackageTests | 2 + 34 + 3 | 39/39 |
| EventStoreGatewayRoutingTests, standalone, catalog and explicit 8.2.0 | 82 each | 82/82 each |
| HealthEndpointIntegrationTests, PartyErasureObservabilityAndHealthTests, KeyCustodyStartupGuardTests and SecurityRegistrationTests | 15 + 9 + 27 + 4 | 55/55 |
| ConfiguredComponentHealthCheckTests and DaprSidecarHealthCheckTests | 3 + 4 | 7/7 |
| PartyMemoryRestClientRecoveryTests, PartyMemoryRecoveryTests, PartyMemoryCleanupServiceTests | 29 + 25 + 35 | 89/89 |
| Search options validator, index entry indexer, erasure fence, source inventory and projection adapter | 7 + 24 + 27 + 88 + 10 | 156/156 |
| Parties.Tests entire assembly | 3,132 | 3,132/3,132 |
| Python runtime and catalog | 33 + 9 | 62/62 and 15/15 with broader patterns |

A separate Kestrel loopback check passed 1/1 against the published 4.7.0
client with the proposed selector. Used synthetic state and a controlled
202 response, refresh acknowledgement and completed workflow. Indexed the
same revision twice with recreated clients and indexers. Observed one POST,
`refreshExistingSource=true`, revision 23 and the stored attempt ID as
idempotency token. Fresh reads returned the acknowledged workflow and
one canonical mapping on both calls. The initial disposable test build
reported CA2007. Added ConfigureAwait to the test callback and rebuilt
under the same warning policy.

For the two extra routing runs used the mapped Release flags on Parties.Tests
with separate `--artifacts-path` directories, with and without
`-p:HexalithEventStoreVersion=8.2.0`. Ran
`python3 -B -m unittest discover -s scripts -p 'test_*runtime*.py' -v`
and repeated with `test_*catalog*.py`. The patterns overlap by nine catalog
runtime cases. `bash scripts/check-no-warning-override.sh` and
`git diff --check` passed.

**NOT VERIFIED** — hosted CI, browsers, distributed topology, live Memories
deletion and production authorization. The private HTTP and serialized-state
checks use controlled dependencies. The source debug command
`dotnet tool run hexalith-module -- debug --manifest module/hexalith.module-manifest.v2.json`
exited 2 with HXR011 for a missing temporary Dapr home, HXR012 with an empty
one. The session default reports CLI 1.19.1 and runtime 1.19.1. A separate
installed home reports the required 1.19.1 and 1.19.3. No live qualification
is inferred from either version check.

## Review

High depth, four independent session-model reviews and a fresh gap sweep.
Control flow and cross-file
review confirmed that the first probe lacked source checks, verified only
two of four Memories archives and could leave child processes on timeout.
Added clean owner checks before and after each build, authenticated all four
and reused the repository process-group runner. An untracked file in the
temporary owner caused exit 1 before building. Test review identified missing
wire and stale-restore evidence. The extra disposable wire test initially
lacked a Shouldly import, then incorrectly expected an absent revision. The
[published client defaults](../../references/Hexalith.Memories/src/Hexalith.Memories.Client.Rest/MemoriesClient.cs#L534)
are false and zero. Asserted those exact values and confirmed the 4.7.0
stale-restore refusal at [the resolved reference guard](../../Directory.Build.targets#L96).
All existing assertions remain in place. Historical catalog host availability alone
cannot establish native UI compatibility. Keep #18's exact SDK refusals.

Contract review found no additional issues. The gap sweep identified a
termination path that bypassed the runner's cleanup. Sending SIGTERM while
a disposable stand-in SDK ignored SIGINT left a child alive and one scratch
directory. The test cleaned them up. Installed cancellation handling for
SIGTERM and SIGINT. Repeated the test and observed exit 143, zero remaining
children and zero scratch directories. The final automated real rebuild
comparison passed again. No rejected findings. Review checked the changes,
callers, tenant isolation delta and diagnostic evidence. The final 63-case
diagnostic run finished after the sweep and was checked directly. Owner
support and live backend safety remain open.
