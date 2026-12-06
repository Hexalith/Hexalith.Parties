---
ticket: 7
type: "refactor"
title: "Data-protection extraction"
status: "blocked"
baseline_revision: "5486d28732437db444eb4fe0482e8a142623a3df"
blocked_reason: "G5 adoption remains open until the approved shared payload-protection provider proves exact compatibility and rollback; retain local data protection (DW-97)."
created: '2026-12-01'
route: 'oneshot'
review_loop_iteration: 0
baseline_commit: '5486d28732437db444eb4fe0482e8a142623a3df'
story_key: '8-7-data-protection-extraction'
context:
  - '{project-root}/_bmad-output/initiative-parties/archive-v6/build-records/8-7-data-protection-extraction.md'
  - '{project-root}/_bmad-output/initiative-parties/tickets/epic-domain-focus-refactoring-and-platform-extraction-class-c/evidence/story-8-3-platform-api-prerequisite-matrix.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Parties Story 8.7 requires an approved EventStore payload-protection provider. The latest Parties receipt predates the current EventStore gitlink.

**Approach:** Verify G5 against the committed EventStore selection, the effective Release package, and the observed upstream revision. Record the current evidence and retain the Parties provider and rollback path while the adoption prerequisites are open.

</frozen-after-approval>

## Implementation Notes

- Verified the committed gitlink with `git ls-tree HEAD references/Hexalith.EventStore` and the matching clean checkout with `git -C references/Hexalith.EventStore rev-parse HEAD` and `git -C references/Hexalith.EventStore status --porcelain`. Verified upstream `44ad97a1955be5d99a41229da462b86bd7d8341f` with `git -C references/Hexalith.EventStore ls-remote origin refs/heads/main`.
- Inspected the two payload-protection projects, startup admission, Server DI, and `tools/release-packages.json` in the selected EventStore revision, upstream `main`, and the `v5.8.0` tag. The owner sprint ledger lists 8.11 in backlog at both source revisions, and neither tracked artifact set contains its closure packet.
- Executed the 32 commands in the Story 8.3 payload-protection row. All matched their documented exit codes (30 exit zero and two expected no matches). Compared the 24 inventoried files, DI, and compatibility harness to their Git blobs at retained baseline `869bd04362f914a05a010c039227f668c8ad903f`.
- `dotnet msbuild tests/Hexalith.Parties.Security.Tests/Hexalith.Parties.Security.Tests.csproj -nologo -p:Configuration=Release -getProperty:HexalithEventStoreVersion,HexalithCatalogEventStoreVersion,HexalithEventStoreFromSource,UseHexalithProjectReferences` resolved both version properties to `5.8.0` and both source-selection properties to empty.
- `run-with-temp bash -c 'dotnet test --project tests/Hexalith.Parties.Security.Tests/Hexalith.Parties.Security.Tests.csproj --configuration Release --artifacts-path "$TMPDIR/artifacts" -p:MinVerVersionOverride=1.0.0'` passed 334 tests with zero failures or skips. This exercises the retained Parties provider using the published dependencies.
- Recorded the result in Story 8.7 and the Story 8.3 matrix. The revalidation footprint is documentation only. Story 8.7 remains blocked on G5.

## Review Triage Log

- Medium, patched. The G5 row called the previous recheck the most recent. It now points to the exact current revision and labels the earlier test evidence as historical.
- Medium, patched. The current story receipt links the reusable matrix runner and gives the exact Git comparison command and retention inventory.
- Low, patched. The shared test summary now links the 334-test result for the retained provider and names the exact EventStore Contracts package.
- Low, patched. DW-97 now links the committed-selection recheck and records the outstanding approval without changing its open status.

## Acceptance criteria from the v6 epic breakdown

As a security reviewer and maintainer,
I want generic data-protection mechanics owned by EventStore/shared security,
so that Parties keeps GDPR policy without owning reusable crypto infrastructure.

**Given** a shared DataProtection package or approved EventStore provider exists
**When** migration is implemented
**Then** generic payload protection, key storage, wrapping, rotation, audit, retry,
circuit-breaker, and typed unreadable mechanics move behind shared provider contracts.

**And** Parties retains only party-specific commands, legal policy, erasure
orchestration semantics, certificates/reports that are domain-specific, and UX/copy
requirements unless an ADR explicitly moves them.

**And** compatibility proves `json+pdenc-v1`, `json-redacted`, legacy unprotected
reads, key zeroing, typed unreadable outcomes, no-leak diagnostics, exports,
processing records, erasure reports, and rollback.

## Prior builds

### 8-7-data-protection-extraction

[Original record](../../../archive-v6/build-records/8-7-data-protection-extraction.md)

```yaml
story_key: 8-7-data-protection-extraction
story_id: "8.7"
epic: "8"
created: 2026-07-16T00:23:38+02:00
revalidated: 2026-12-01
source_status: backlog
target_status: blocked
baseline_commit_at_story_start: a35b151
baseline_commit_at_revalidation: 5486d28732437db444eb4fe0482e8a142623a3df
eventstore_root_pin_at_revalidation: d118c1f86b53b1bc723fcecb7107335b993f5951
eventstore_checkout_at_revalidation: d118c1f86b53b1bc723fcecb7107335b993f5951
```

# Story 8.7: Data-protection extraction

Status: blocked

<!-- This story is complete enough for workflow intake, but production source migration is hard-gated by the Story 8.3 G5 row and the authoritative Epic 8 sequence. -->

## Current Gate Revalidation — 2026-12-01 (EventStore d118c1f86)

G5 remains `needs-additive-api` and Story 8.7 remains `blocked`. Parties Story 8.6 and Epic 8 are `done`. DW-97 and the Epic 7 crypto-retention action remain `open`.

At Parties commit `5486d28732437db444eb4fe0482e8a142623a3df`, the recorded EventStore gitlink and clean checkout both resolve to `d118c1f86b53b1bc723fcecb7107335b993f5951`. Upstream `main` was observed at `44ad97a1955be5d99a41229da462b86bd7d8341f`. The focused Release test project resolves EventStore package `5.8.0` with an empty EventStore source selector. The `v5.8.0` release tag resolves to `b100b81c756c257dd3b58fe21a465890323d1680`.

Across the selected revision, upstream `main`, and the release tag, the payload-protection engine and Azure Key Vault adapter both set `IsPackable=false` and are absent from the release manifest. Server still defaults to the no-op provider and the payload-protection registration rejects enabled startup. EventStore 8.6 and 8.7 are in progress. EventStore 8.8–8.11 remain in backlog, and both source revisions lack the 8.11 closure packet. G5 availability approval, I2/I19a classification, dual-provider GDPR parity, the seven deletion proofs, and post-v2 switch-back evidence are still required.

All 32 G5 structural checks matched their expected exit codes. The 24 governed security files, local DI file, and compatibility harness match the retained baseline byte for byte. The Release security suite passed 334 tests with zero failures or skips using `Hexalith.EventStore.Contracts` version `5.8.0`. Dual-provider GDPR parity and post-v2 switch-back were outside this run. [Verification commands](story-data-protection-extraction-plan.md#implementation-notes).

To rerun the structural checks, use the [matrix command runner](../../../../implementation-artifacts/spec-dw-97-g5-prerequisite-recheck.md#verification) from the Parties root with the EventStore checkout at the recorded gitlink. The following comparison covers the [24 governed files](#file-ownership-and-change-boundaries), the local DI file, and the compatibility harness.

```bash
git diff --exit-code 869bd04362f914a05a010c039227f668c8ad903f 5486d28732437db444eb4fe0482e8a142623a3df -- \
  src/Hexalith.Parties.Security \
  src/Hexalith.Parties/Extensions/PartiesServiceCollectionExtensions.cs \
  tests/Hexalith.Parties.Security.Tests/CryptoKeyManagementCompatibilityHarnessTests.cs
```

## Historical Gate Revalidation — 2026-12-01 (EventStore 72f56708a)

G5 remains `needs-additive-api`, Story 8.7 remains `blocked`, the Epic 7 crypto-retention action remains `open`, and DW-97 remains `open`. Parties Story 8.6 is `done` and `epic-8` remains `done`. At Parties baseline `b4e70e8103907af867eecbceba385030e798ba85`, `references/Hexalith.EventStore` was fast-forwarded and staged in the Parties index with a clean checkout and no nested submodules initialized to `origin/main` `72f56708a3e5697456453e0a2a8324e30b0cdbb2` (`v5.8.0-29-g72f56708a`, four commits past `40bd77cb`: two `build: sync` commits, a CiCd pointer sync, and `docs(queries)` story 2.18 second-pass review; tag `v5.8.0`=`b100b81c756c257dd3b58fe21a465890323d1680`, tag `v5.6.0`=`295b5a6ba584167f21cfef40787477b8814e32da`). All other root gitlinks remain unchanged and match clean checkouts, including `references/Hexalith.Builds` `6d560cb3726c95ce3d2a574cb2bf692d8dda6223` (`v6.12.2-3-g6d560cb3`, default catalog `HexalithEventStoreVersion=5.8.0`) and `references/Hexalith.Platform` `e1be7961807b90743f46f5cb88c44540e200e258` (`v2.15.0-3-ge1be7961`). `Directory.Packages.props` selects the latest published `HexalithEventStoreVersion=5.8.0` and `HexalithCatalogEventStoreVersion=5.8.0`, keeping `HexalithCommonsVersion=3.0.4`, `HexalithTenantsVersion=8.1.1`, `HexalithFrontComposerVersion=6.2.0`, and `HexalithMemoriesVersion=4.1.4`; `.config/dotnet-tools.json` keeps `hexalith.builds.module.cli` `6.9.1` (`rollForward: false`). The EventStore gitlink therefore still diverges from the `5.8.0` Release package pin by 29 commits; neither identity is G5 approval.

Neither EventStore package `5.8.0` nor checkout `72f56708a3e5697456453e0a2a8324e30b0cdbb2` packs or publishes `Hexalith.EventStore.PayloadProtection*` (`<IsPackable>false</IsPackable>` in both `Hexalith.EventStore.PayloadProtection.csproj` and `Hexalith.EventStore.PayloadProtection.AzureKeyVault.csproj`; absent from `tools/release-packages.json`, `references/Hexalith.Builds/Props/Directory.Packages.props`, and NuGet.org). `ServiceCollectionExtensions.cs` still defaults to `NoOpEventPayloadProtectionService`, and `PayloadProtectionServiceCollectionExtensions.cs` still throws `InvalidOperationException("Payload protection startup admission is unavailable.")` when `Enabled == true`. In `references/Hexalith.EventStore/_bmad-output/implementation-artifacts/sprint-status.yaml`, EventStore `8-1`–`8-5` and `8-12` are `done`, `8-6` and `8-7` remain `in-progress`, and `8-8`, `8-9`, `8-10`, and `8-11-g5-evidence-and-approval-closure` remain `backlog` (no `8-11-g5-evidence-and-approval-closure.md` closure packet exists). I2/I19a policy-hook classification approval, named owner/security G5 availability approval, dual-provider GDPR parity, the seven deletion proofs, and post-v2 switch-back remain missing; cursor `AddEventStoreDataProtection` is a separate EventStore gate, and production KMS remains a separate release gate.

All 32/32 unchanged structural checks in the Story 8.3 G5 matrix row matched expected exit codes (30 exit `0`, 2 `expected no matches` exit `1`). All 24 governed local security files in `src/Hexalith.Parties.Security/` (18 MOVE + 5 KEEP + `EventStorePartyPayloadProtectionAdapter.cs`), local DI wiring in `src/Hexalith.Parties/Extensions/PartiesServiceCollectionExtensions.cs`, and `tests/Hexalith.Parties.Security.Tests/CryptoKeyManagementCompatibilityHarnessTests.cs` are verified byte-identical to baseline `869bd04362f914a05a010c039227f668c8ad903f` by `audit.py`, and `tests/Hexalith.Parties.Security.Tests/` (17 test classes) remains intact and unchanged. No production code, DI, public APIs, non-EventStore gitlinks, or rollback paths were changed. [Matrix recheck](../evidence/story-8-3-platform-api-prerequisite-matrix.md#story-87-g5-prerequisite-recheck--2026-12-01-eventstore-72f56708a). Evidence: [2026-12-01 72f56708a receipt](../tests/story-8-7-g5-2026-12-01-72f56708/README.md).

- **Security test execution on package `5.8.0`:** Release `Hexalith.Parties.Security.Tests` passed **334/334** (`0` failed, `0` skipped) on EventStore package `5.8.0` with empty source selectors, including **19/19** `CryptoKeyManagementCompatibilityHarnessTests` exercising `EventStorePartyPayloadProtectionAdapter` and `PartyPayloadProtectionService`. Debug MSBuild evaluation with `UseHexalithProjectReferences=true` and `UseNuGetDeps=false` still resolves `HexalithEventStoreVersion=5.8.0` with empty `HexalithEventStoreFromSource`, so executable tests are credited only to package `5.8.0` and not to gitlink `72f56708a3e5697456453e0a2a8324e30b0cdbb2`. Dual-provider, GDPR provider-parity, and post-v2 switch-back suites remain unrun and uncredited. Gitlink `72f56708a3e5697456453e0a2a8324e30b0cdbb2` is covered by the structural audit against `references/Hexalith.EventStore`.

## Historical Gate Revalidation — 2026-12-01 (EventStore 40bd77cb)

G5 remains `needs-additive-api`, Story 8.7 remains `blocked`, the Epic 7 crypto-retention action remains `open`, and DW-97 remains `open`. Parties Story 8.6 is `done`. At Parties baseline `89323c5181fdd11fb1a490c22e4f492cc84bf501`, committed root gitlinks match clean checkouts: `references/Hexalith.EventStore` `40bd77cb897df63c0d5ef635d762162e9e20a941` (`v5.8.0-25-g40bd77cb8`; tag `v5.8.0`=`b100b81c756c257dd3b58fe21a465890323d1680`, tag `v5.6.0`=`295b5a6ba584167f21cfef40787477b8814e32da`), `references/Hexalith.Builds` `6d560cb3726c95ce3d2a574cb2bf692d8dda6223` (`v6.12.2-3-g6d560cb3`), and `references/Hexalith.Platform` `e1be7961807b90743f46f5cb88c44540e200e258` (`v2.15.0-3-ge1be7961`). `Directory.Packages.props` pins `HexalithEventStoreVersion=5.6.0`, `HexalithCatalogEventStoreVersion=5.6.0`, `HexalithCommonsVersion=3.0.4`, `HexalithTenantsVersion=8.1.1`, `HexalithFrontComposerVersion=6.2.0`, and `HexalithMemoriesVersion=4.1.4`; `.config/dotnet-tools.json` pins `hexalith.builds.module.cli` `6.9.1` (`rollForward: false`). The EventStore gitlink therefore diverges from the default Release package pin; neither identity is G5 approval.

Neither EventStore package `5.6.0` nor the selected `40bd77cb897df63c0d5ef635d762162e9e20a941` checkout packs or publishes `Hexalith.EventStore.PayloadProtection*` (`<IsPackable>false</IsPackable>` in both `Hexalith.EventStore.PayloadProtection.csproj` and `Hexalith.EventStore.PayloadProtection.AzureKeyVault.csproj`; absent from `tools/release-packages.json` and `references/Hexalith.Builds/Props/Directory.Packages.props`). `ServiceCollectionExtensions.cs` still defaults to `NoOpEventPayloadProtectionService`, and `PayloadProtectionServiceCollectionExtensions.cs` still throws `InvalidOperationException("Payload protection startup admission is unavailable.")` when `Enabled == true`. In `references/Hexalith.EventStore/_bmad-output/implementation-artifacts/sprint-status.yaml`, EventStore `8-1`–`8-5` and `8-12` are `done`, `8-6` and `8-7` remain `in-progress`, and `8-8`, `8-9`, `8-10`, and `8-11-g5-evidence-and-approval-closure` remain `backlog` (no `8-11` story/closure packet exists). I2/I19a policy-hook classification approval, named owner/security G5 availability approval, dual-provider GDPR parity, the seven deletion proofs, and post-v2 switch-back remain missing; production KMS remains a separate release gate.

All 32/32 unchanged structural checks in the Story 8.3 G5 matrix row matched expected exit codes (30 exit `0`, 2 `expected no matches` exit `1`). All 24 governed local security files in `src/Hexalith.Parties.Security/` (18 MOVE + 5 KEEP + `EventStorePartyPayloadProtectionAdapter.cs`), local DI wiring in `src/Hexalith.Parties/Extensions/PartiesServiceCollectionExtensions.cs`, and `tests/Hexalith.Parties.Security.Tests/` (17 test classes, including `CryptoKeyManagementCompatibilityHarnessTests.cs`) remain intact and byte-identical to the 2026-11-27 receipt baseline `869bd04362f914a05a010c039227f668c8ad903f`. No production code, public APIs, dependencies, gitlinks, or rollback paths were changed. [Matrix recheck](../evidence/story-8-3-platform-api-prerequisite-matrix.md#story-87-g5-prerequisite-recheck--2026-12-01). Evidence: [2026-12-01 receipt](../tests/story-8-7-g5-2026-12-01/README.md).

- **Security test execution on package `5.6.0`:** Release `Hexalith.Parties.Security.Tests` passed **334/334** (`0` failed, `0` skipped) with EventStore package `5.6.0` and empty source selectors (Platform gitlink `v2.15.0-3-ge1be7961` / Builds gitlink `v6.12.2-3-g6d560cb3`), including **19/19** `CryptoKeyManagementCompatibilityHarnessTests` exercising `EventStorePartyPayloadProtectionAdapter` and `PartyPayloadProtectionService`. Debug with `UseHexalithProjectReferences=true` also passed **334/334**, but `HexalithEventStoreFromSource` stayed empty, so those executable tests are not credited against gitlink `40bd77cb897df63c0d5ef635d762162e9e20a941`. Dual-provider, GDPR provider-parity, and post-v2 switch-back suites remain unrun and uncredited. The gitlink identity is covered by the structural audit against `references/Hexalith.EventStore`.

## Historical Gate Revalidation — 2026-11-27

G5 remains `needs-additive-api`, Story 8.7 remains `blocked`, the Epic 7 crypto-retention action remains `open`, and DW-97 remains `open`. Parties Story 8.6 is `done`. At Parties baseline `869bd04362f914a05a010c039227f668c8ad903f` following cohort adoption commit `2d52234ae52f64266ea257baf9e66030841df942` (`fix(deps): adopt Platform 2.9 and Builds 6.9.1`), committed root gitlinks match clean checkouts: `references/Hexalith.EventStore` `5484fae6c284cd8fe70b51bf921c5b31509b6c27` (`v5.6.0-67-g5484fae6c`; tag `v5.6.0`=`295b5a6ba584167f21cfef40787477b8814e32da`, tag `v5.5.2`=`f0694e52814a8cbaed632fa608f54cb20c512d85`), `references/Hexalith.Builds` `91cb7cba990ffdf82930f9bf8cb68aef41baba76` (`v6.9.1`), and `references/Hexalith.Platform` `a670a4c51d76f63f3142e38f02542a246e1926fb` (`v2.9.0`). `Directory.Packages.props` pins `HexalithEventStoreVersion=5.6.0` (bumped from `5.5.2` in `2d52234a`), `HexalithCatalogEventStoreVersion=5.6.0`, `HexalithCommonsVersion=3.0.4`, `HexalithTenantsVersion=8.1.1`, `HexalithFrontComposerVersion=6.1.0`, and `HexalithMemoriesVersion=4.1.4`; `.config/dotnet-tools.json` pins `hexalith.builds.module.cli` `6.9.1` (`rollForward: false`).

Neither EventStore `5.5.2` nor `5.6.0` packs or publishes `Hexalith.EventStore.PayloadProtection*` (`<IsPackable>false</IsPackable>` in both `Hexalith.EventStore.PayloadProtection.csproj` and `Hexalith.EventStore.PayloadProtection.AzureKeyVault.csproj`; absent from `tools/release-packages.json` and `references/Hexalith.Builds/Props/Directory.Packages.props`). `ServiceCollectionExtensions.cs` still defaults to `NoOpEventPayloadProtectionService`, and `PayloadProtectionServiceCollectionExtensions.cs` still throws `InvalidOperationException("Payload protection startup admission is unavailable.")` when `Enabled == true`. In `references/Hexalith.EventStore/_bmad-output/implementation-artifacts/sprint-status.yaml`, EventStore `8-1`–`8-5` and `8-12` are `done`, `8-6` and `8-7` remain `in-progress`, and `8-8`, `8-9`, `8-10`, and `8-11-g5-evidence-and-approval-closure` remain `backlog` (no `8-11` story/closure packet exists). I2/I19a policy-hook classification approval, named owner/security G5 availability approval, dual-provider GDPR parity, the seven deletion proofs, and post-v2 switch-back remain missing; production KMS remains a separate release gate.

All 32/32 unchanged structural checks in the Story 8.3 G5 matrix row matched expected exit codes (30 exit `0`, 2 `expected no matches` exit `1`). All 24 governed local security files in `src/Hexalith.Parties.Security/` (18 MOVE + 5 KEEP + `EventStorePartyPayloadProtectionAdapter.cs`), local DI wiring in `src/Hexalith.Parties/Extensions/PartiesServiceCollectionExtensions.cs`, and `tests/Hexalith.Parties.Security.Tests/` (17 test classes, including `CryptoKeyManagementCompatibilityHarnessTests.cs`) remain intact. No production code, public APIs, dependencies, gitlinks, or rollback paths were changed. [Matrix recheck](../evidence/story-8-3-platform-api-prerequisite-matrix.md#story-87-g5-prerequisite-recheck--2026-11-27)

- **Security test execution on `5.6.0`:** Release `Hexalith.Parties.Security.Tests` passed **334/334** (`0` failed, `0` skipped) on EventStore `5.6.0` (Platform `v2.9.0` / Builds `v6.9.1`), including **19/19** `CryptoKeyManagementCompatibilityHarnessTests` exercising `EventStorePartyPayloadProtectionAdapter` and `PartyPayloadProtectionService`; dual-provider, GDPR provider-parity, and post-v2 switch-back suites remain unrun and uncredited.

## Historical Gate Revalidation — 2026-11-26

Story 8.7 remains `blocked`. The selected EventStore revision has generic Server persistence and snapshot integration in progress and the G5 approval closure in backlog. The DW-97 recheck records the source and package identities, outstanding approval, and local-provider retention. [DW-97 recheck](../../../../implementation-artifacts/spec-dw-97-g5-prerequisite-recheck.md)

## Historical Gate Revalidation — 2026-11-03

G5 remains `needs-additive-api`; Story 8.7 remains `blocked`. At Parties
`fcf7cbc86076ce43f0982e4959da9691feaf2d3a`, the committed root gitlinks
match clean checkouts: EventStore `7c93a1234d14c66f5ee85ed48caaee1d30a671f3`
and Builds `d2a430c988462a634674a69c562ea4afd1f06ef4`. The effective default
Release package is EventStore `3.132.2`; Builds defaults to `3.132.1`.
These observations do not grant G5 availability or adoption approval.

EventStore 8.1–8.4 are `done`; 8.5 key lifecycle is `in-progress`;
8.6–8.11 remain `backlog`. The cryptographic core is still non-packable,
Server still registers the no-op, and the AzureKeyVault project and engine
catalog/release enrollment are absent. Missing receipts remain: approved
consumable runtime/backend and persistence integration, named owner/security
availability approval, I2/I19a policy-hook classification, dual-provider GDPR
parity, the seven deletion proofs, post-v2 switch-back, and owner 8.11 closure.
Production KMS remains a separate release gate.

All 32 recorded G5 structural checks passed; all 24 MOVE/KEEP/adapter files,
the local compatibility harness, and four local DI registrations remain.
The pinned-tool Debug source build of `Hexalith.Parties.Tests` failed with
15 CS0234/CS0246 errors in `Hexalith.Tenants.Client`: its checkpointed projection
APIs are absent from the selected EventStore source. The focused xUnit method
therefore did not run. No runtime, dual-provider, GDPR, post-v2 rollback, or KMS
test is credited. Exact commands and output are in
`../tests/story-8-7-g5-2026-11-03/` and `../../../tests/test-summary.md`.
Production, public APIs, dependencies, gitlinks, local DI, rollback files, and
the blocked sprint status are retained.

## Historical Gate Revalidation — 2026-10-10

G5 remains `needs-additive-api`; Story 8.7 remains `blocked`. At Parties
`56cb4401c4179d431385ad3d931fefa402e4fc5a`, matching clean root
checkouts are EventStore `785260fa233880e403bf80bd1bc2f1d53b1f4836`
and Builds `6a002df5fa60f2f880f09ffd90b3bfaf819bcbf5`. Parties pins
EventStore package `3.117.1`; Builds defaults to `3.119.0`. Neither observed
identity is G5 approval.

EventStore 8.4 is `done` with an internal compatibility router, but its owner
scope explicitly excludes Server read-path integration, key lifecycle, Azure,
package/release integration, Parties adoption, and v2 writes. The core is still
non-packable and Server still registers the no-op. Owner 8.5–8.11 remain
`backlog`; 8.11 closure and I2/I19a approval are absent. The current missing
receipts are a consumable runtime provider, lifecycle/persistence integration,
AzureKeyVault backend, release enrollment, named security/owner approval,
producer-consumer GDPR parity, seven deletion proofs, and post-v2 switch-back.
Production KMS remains a separate release gate.

All 24 MOVE/KEEP/adapter files, the local harness, and local DI remain. The
stale owner 8.4 status check was corrected in the G5 row and fitness test;
older final-set gitlink assertions remain red pending separate identity
approval. Commands and results are in `../../../tests/test-summary.md`. No production,
dependency, gitlink, or rollback change was made; dual-provider, GDPR, and
post-v2 suites remain unrun and uncredited.

## Historical Gate Revalidation — 2026-10-09

G5 remains `needs-additive-api`; Story 8.7 remains `blocked`. At Parties
`91efcfd9ed31a0b4cb39dfe8263ddb48842190fb`, matching clean root checkouts
are EventStore `75a08f0069d8c2495d9dff20a0deb84edb6cc638` and Builds
`fef031806321793c9effb17235c2465118984432`. Both package selectors remain
EventStore `3.117.1`. These are observations, not G5 identity approval.

EventStore 8.3 is `done` under its 2026-10-09 core closure packet, which
explicitly disclaims provider, package, successor, and G5 authority. The core
is still non-packable. Owner 8.4–8.11 remain `backlog`; a consumable runtime
provider, compatibility/lifecycle/persistence integration, AzureKeyVault
backend, package/release enrollment, dual-provider GDPR parity, post-v2
rollback, owner 8.11 closure, and I2/I19a classification approval remain
missing. Server still defaults to the no-op. Parties 8.6 is `done`.

The gate audit and focused fitness result are recorded in `../../../tests/test-summary.md`.
The local engine, adapter, public APIs, and all rollback files remain. No
production, dependency, or submodule changes are authorized. Dual-provider,
GDPR, and post-v2 suites remain unrun and uncredited.

## Historical Gate Revalidation — 2026-10-08 (retry at 9e74c2b6)

G5 remains `needs-additive-api`; Story 8.7 remains `blocked`. At Parties
`9e74c2b66ea0e201c6a4f9200e875627fed3b541`, matching clean root checkouts are EventStore
`8dd7dc2ecdb2c06ecb900676042aa42b66619ee0` (`v3.117.1-7-g8dd7dc2e`) and Builds
`a283481c69393dcba911db6a0edcb152167238cc` (`v4.30.1-3-ga283481`). Both package selectors
remain `3.117.1`. These observations grant no new adoption or G5 approval.

EventStore's newer owner 8.3 core/postreview receipts explicitly grant no
successor, provider, package, deployment, or G5 authority. Owner 8.3 remains
`in-progress`; 8.4-8.11 remain `backlog`. A consumable runtime provider,
compatibility/lifecycle/persistence integration, AzureKeyVault backend,
package/release enrollment, dual-provider GDPR parity, post-v2 rollback,
owner 8.11 closure, and I2/I19a classification approval remain missing.
Parties 8.6 is `done`; the original frozen adoption identity still requires
approved reconciliation before activation.

The existing static procedure passed all 32 G5 checks; all 24 retained
MOVE/KEEP/adapter files, the local harness, four local DI registrations, and
matching clean source identities were verified. Exact commands and results are
in `../../../tests/test-summary.md` under "Story 8.7 G5 retry at 9e74c2b6". Only this
story, its spec change log, and the test summary were updated. Production,
dependencies, frozen intent/original baseline, matrix approvals, and sprint
status are preserved. Product and provider-parity suites were not run or credited.

## Historical Gate Revalidation — 2026-10-08

G5 remains `needs-additive-api`; Story 8.7 remains `blocked`. At Parties
`998c0b649d7bbf01e0fed4cc79924662dd16cc91`, EventStore's root gitlink and clean checkout match
`9542d3c9f48bf9ce1c57f2ef68904703eaba56cc` (`v3.117.1-5-g9542d3c9`); Builds' root gitlink and clean checkout
match `6f07763bd955d22ace0123798add528dc933bf51` (`v4.30.0-13-g6f07763`). The Parties pre-import pin and Builds
catalog both select EventStore `3.117.1`. These are inspected identities;
this audit grants no G5 approval or dependency adoption. The frozen spec still
names historical `c21bd749154d701c3b7d68e40d1008d3475e35c4` / `3.95.0`;
activation requires approved identity reconciliation.

Public policy/erasure hooks and the internal, non-packable v2 core are partial
delivery. Owner 8.2 is `done`, 8.3 is `in-progress`, and 8.4-8.11 remain
`backlog`. Compatibility/key-lifecycle/persistence integration, a consumable
runtime provider, AzureKeyVault backend, package/release enrollment, dual-provider
GDPR parity, post-v2 rollback, and the owner 8.11 availability closure remain
missing. I2/I19a policy-hook classification approval is pending. Existing owner
specification/contract approvals do not grant G5 availability. Production KMS
remains a separate release prerequisite.

Parties 8.6 is `done`; accepted Epic 8 closure deferrals do not complete 8.7.
All 32 recorded G5 static checks passed. All 24 MOVE/KEEP/adapter files, the
local harness, and local DI remain intact. Only documentation was updated;
product, dual-provider/GDPR, and post-v2 suites were not run or credited.
Exact commands and results are recorded in `../../../tests/test-summary.md` under this date.

## Historical Gate Revalidation — 2026-10-05

G5 remains `needs-additive-api`; Story 8.7 remains `blocked`. At Parties
`b3794a4dcbe2fff3e9ea5c420a3c4695e2d1a8ca`, EventStore's root gitlink and clean checkout match
`865cd9e49273dffbb1cdae85efeaf1aac322e09e` (`v3.113.0`). Builds' root gitlink and clean checkout
match `90f3836dd7482db35c2c187a50999b99215919b0` (`v4.29.1-21-g90f3836`); both its catalog and the
Parties pre-import pin select EventStore `3.113.0`.

EventStore's v3.113.0 package/source selection already has a dated I20 approval.
The later Builds identity is an observation; the I20 approved selection remains
`360a2b9c4e96809365a7de785be9a68152d5ac28`. Neither source presence nor identity
selection is G5 availability approval, and this audit adopts no new dependency.
The locked 8.7 spec block still names `c21bd749154d701c3b7d68e40d1008d3475e35c4`
/ `3.95.0`; activation requires reconciling it with an approved G5 identity.

Public policy/erasure contracts and an internal, non-packable v2 core exist.
Owner 8.2 is `done`, 8.3 is `in-progress`, and 8.4-8.11 remain `backlog`.
Missing receipts: compatibility/key-lifecycle integration, AzureKeyVault backend,
package/release enrollment, a consumable runtime provider, dual-provider GDPR
parity, post-v2 rollback, and the 8.11 G5 availability approval/closure packet.
The I2/I19a policy-hook classification approval is also pending; Parties must
remain the policy writer. Existing owner contract/spec approvals do not close G5.

Parties 8.6 is `done`; accepted Epic 8 closure deferrals do not complete 8.7.
All 24 MOVE/KEEP/adapter files, the local harness, and local DI remain intact.
The 32 recorded G5 static checks passed. No production, DI, dependency, submodule,
or frozen-spec changes were made. Product tests were not run or credited.
Commands and results are recorded in `../../../tests/test-summary.md` under this date.

## Story

As a security reviewer and maintainer,
I want generic data-protection mechanics owned by EventStore/shared security,
so that Parties keeps GDPR policy without owning reusable crypto infrastructure.

## Acceptance Criteria

1. Given the Story 8.3 `Payload protection engine package` row remains `needs-additive-api`, when this story is attempted, then production source migration halts as `blocked` until the row records the named security/owner approval, exact shared-engine release or root `references/Hexalith.EventStore` pin, stable format/state-key/actor/metric contract, green local-versus-provider parity evidence, and exercised rollback. A checked-out submodule source tree or owner-routing document alone is not approval.
2. Given the approved Epic 8 sequence remains `8.6 -> 8.7` and Story 8.6 is `done`, when owner-side G5 work or Story 8.7 preparation proceeds, then no Parties production migration or deletion starts until the Story 8.3 G5 row is consumable (`available` with named approval, exact identity, producer/consumer parity, and rollback). Completing 8.6 does not waive G5.
3. Given an approved shared payload-protection provider exists, when it is adopted, then it supplies versioned `pdenc-v2` writes with deterministic authenticated-additional-data binding, `json+pdenc-v1` reads, policy and erasure-state extension seams, precise typed-unreadable outcomes, and generic key storage/wrapping/rotation, audit, retry, circuit-breaker, and production-backend behavior without reusing ASP.NET Core cursor Data Protection as the payload engine.
4. Given protected, redacted, legacy, snapshot, or malformed persisted data, when either the retained local path or shared provider reads it, then `json+pdenc-v1`, `json-redacted`, legacy unprotected, missing metadata, metadata/bytes mismatch, large protected fields, and snapshots preserve the existing readable or bounded typed-unreadable semantics. Unknown versions fail closed; legacy data is not rewritten in place and never triggers a spurious decrypt attempt.
5. Given deleted, missing, denied, unavailable, tampered, or inconsistent key/payload states, when unprotection fails, then only erasure-record/certificate-backed `KeyInvalidatedOrDeleted` becomes `json-redacted` or a PII-free tombstone. Missing key, access denial, provider outage, integrity failure, and consistency failure remain distinct bounded outcomes; no provider exception-text parsing or provider detail reaches logs, exceptions, metrics, traces, or ProblemDetails.
6. Given new `pdenc-v2` payloads have been written, when the shared provider is rolled back, then the retained rollback path can read both v1 and v2 without data loss. Provider-default switching and v2 writes therefore occur only after either the retained local provider gains v2 read compatibility or an equally reversible dual-read/write-mode plan is approved, frozen in golden vectors, and exercised after real v2 writes.
7. Given the ownership split, when extraction completes, then generic crypto/key mechanics live only behind the approved shared provider while Parties retains party-specific commands, tenant/party rotation policy, GDPR/legal policy, natural-person classification, erasure orchestration, D7 verification, certificates/reports, and UX/copy. `IErasureVerificationService` and public `Hexalith.Parties.Contracts` remain compatible unless an explicit ADR and versioning plan approve a change.
8. Given the seven approved deletion proofs, when both providers are exercised, then payload/format compatibility, typed-unreadable plus retry/circuit behavior, no-leak diagnostics, Art.20 export, Art.30 processing records, erasure certificate/report plus I7 legal semantics, and post-v2 rollback are recorded in both the Story 8.3 G5 row and `_bmad-output/initiative-parties/tests/test-summary.md` before the corresponding local implementation is deleted.
9. Given generic key-management behavior moves, when key creation, wrapping, deletion, rotation, retry, cache invalidation, and audit execute, then stable key paths, Dapr state keys, actor/reminder names, metric names, tenant isolation, optimistic-concurrency behavior, transient key-buffer zeroing, and destroyed-key evidence remain compatible. The shared engine adds no new Parties-owned persistence path.
10. Given the security configuration boundary, when the application starts and processes protected payloads, then `Parties:CryptoShredding:IsEnabled` remains default-true and distinct from `Parties:Compliance:GdprFeaturesActive` default-false. `LocalDevKeyStorageBackend` remains development-only until removed after parity; a production KMS/backend is an independently enforced release prerequisite before regulated EU personal data is processed.
11. Given parity and rollback are green, when cleanup occurs, then only the approved MOVE-listed generic implementation is deleted; KEEP-listed domain files and the `EventStorePartyPayloadProtectionAdapter` seam remain in Parties with dependency-only changes as required. Generic-looking public contract types, correlation accessors, and middleware are inventoried and either retained behind compatibility adapters or moved through an approved additive/versioned plan rather than silently deleted.
12. Given Epic 8 is Class C post-MVP maintenance, when this story completes, then no public API, Dapr ingress, projection/query, client/MCP/AppHost/deploy, UI behavior, package version, or PRD functional coverage is widened. Documentation identifies the work as platform cleanup and records all commands, results, environment-limited skips, release/pin provenance, and rollback evidence.

## Tasks / Subtasks

- [ ] Satisfy both start gates before editing production source (AC: 1, 2, 12)
  - [x] Inspect the Story 8.3 G5 row. At story creation it remains `needs-additive-api`; no approved G5 provider or proof is recorded.
  - [x] Record provenance after concurrent `/pushall` activity: the root gitlink and checkout both equal `82ed167c1c78d4ff50d3f8eab43850bb6abd0fe7` (`v3.67.0-1-g82ed167c`). The synchronized checkout still contains no G5 engine, `pdenc-v2`, `IPersonalDataPolicy`, or `IErasureStateProvider`, and no owner-approved G5 packet authorizes it.
  - [x] Confirm Story 8.6 is `blocked` and record that the authoritative sequence conflicts with the draft Story 8.7 spec's “independent of 8.6” note.
  - [x] Mark Story 8.7 blocked and halt before production code, package, or submodule edits.
  - [x] 2026-09-07 spec execution: revalidated G5 at live gitlink/checkout `d45206f7cbd80a112519c1d4687d7279a745f0c5` (`v3.103.0-2-gd45206f7`) / package `3.103.0`. Row remains `needs-additive-api`; halted with no production, DI, or dependency changes. Spec frozen identity `c21bd749`/`3.95.0` still does not match live checkout.
  - [x] 2026-10-03 gate audit: G5 remains `needs-additive-api` at EventStore `2c58ffda41759e895ace4b9625c9bd931a217672` (`v3.111.0`) / catalog `3.110.0`. Public policy/erasure contracts and internal non-packable v2 core now exist; runtime/backend/package, parity, rollback, and 8.11 closure are still incomplete. Retained all 24 MOVE/KEEP/adapter files and local DI; no production or dependency changes.
  - [x] 2026-10-05 gate audit: EventStore v3.113.0 and current Builds catalog still lack a consumable G5 provider, release enrollment, dual-provider parity, post-v2 rollback, 8.11 closure, and I2/I19a classification approval. All 32 recorded static checks and 24 retained-file checks passed; no production/dependency changes or product-test credit.
  - [x] 2026-10-08 gate audit: EventStore package 3.117.1 and the matching clean root checkouts still lack G5 runtime/release, dual-provider parity, post-v2 rollback, owner 8.11 closure, and I2/I19a classification approval. All 32 static G5 checks and retained-file/DI checks passed; production and dependency changes remain gated.
  - [ ] Before implementation resumes, update the existing G5 row with the named owner/reviewer, exact approved release or root gitlink, producer and consumer proof, frozen compatibility identities, and rollback instructions; change its status only when the review gate is genuinely satisfied.
  - [x] Resolve the `8.6 -> 8.7` sequence by completing 8.6 (done 2026-08-17). Parallel owner delivery still does not waive G5.

- [ ] Accept the owner-delivered G5 surface without inventing a local replacement (AC: 1, 3, 7, 9, 12)
  - [ ] Consume the approved additive shared payload-engine package/API only after security-owner approval and root provenance are recorded; do not guess a package, project, or API name before it lands.
  - [ ] Verify the provider exposes Parties-supplied `IPersonalDataPolicy` and `IErasureStateProvider`-equivalent seams so `PersonalDataGraphInspector`, natural-person rules, legal erasure evidence, and missing-versus-deleted classification remain domain-owned.
  - [ ] Freeze `pdenc-v2` envelope/version and canonical byte-stable AAD encoding in owner golden vectors. Bind at least version/envelope plus tenant, domain, aggregate/party identity, event or snapshot type, property path, and key version, or document the security-owner-approved equivalent.
  - [ ] Preserve and freeze `json+pdenc-v1`, `json-redacted`, legacy-unprotected, metadata scheme/flags, encrypted marker fields, nonce/tag sizes, key paths, state keys, actor/reminder names, and metric names needed for compatibility.
  - [ ] Require a pluggable production backend and startup/release guard; do not represent LocalDev/in-memory coverage as production KMS proof.

- [ ] Build a true local-versus-provider golden parity harness before switching defaults (AC: 3, 4, 5, 8, 9)
  - [ ] Parameterize or replace `CryptoKeyManagementCompatibilityHarnessTests` so identical fixed vectors run against the retained local rollback provider and shared provider, rather than testing only the local service through the EventStore adapter.
  - [ ] Cover fixed v1 event and snapshot reads, provider-produced v2 writes/reads, redacted and legacy reads, missing/legacy/protected metadata, bytes/metadata mismatch, unknown/malformed formats, the existing 1.5 MB field case, and no spurious legacy decrypt.
  - [ ] Add v2 negative vectors that alter or transplant each AAD-bound context component and assert authentication failure maps to the existing bounded tamper/integrity outcome without plaintext or provider text.
  - [ ] Cover destroyed versus missing keys, access denied, provider unavailable, malformed marker, circuit open/half-open/closed, retry scheduling and exhaustion, concurrent tenant rotation, audit, cache invalidation/zeroing, tenant isolation, and restart/end-state behavior.
  - [ ] Move reusable golden-vector ownership to the approved provider while retaining consuming compatibility and Parties policy/mapping tests locally.

- [ ] Prove real GDPR behavior through both provider paths (AC: 5, 7, 8, 10)
  - [ ] Exercise actual `ExportPartyData` to `PartyDataPortabilityPackage` behavior for live, erased, unavailable, and missing parties; representative DTO construction is not sufficient proof.
  - [ ] Exercise actual `GetProcessingRecords` to `ProcessingActivityRecord[]` behavior and preserve existing empty/no-op semantics.
  - [ ] Exercise party erasure orchestration, PII-free tombstones, erasure status, `ErasureVerificationReport`, and `ErasureCertificate`, including D7 cross-submodule verification and key-destruction evidence.
  - [ ] Preserve two-front-door erasure, Art.18 restrictions, consent-not-equal-lawful-basis, self-scope/tenant guards, and validation-before-unprotect behavior.
  - [ ] Run `ProtectedDataLeakSentinel` and explicit log/trace/exception/ProblemDetails assertions across protect, unprotect, retry, rotate, audit, export, and erase paths. Reject payload, key material/alias, party or tenant name, and actor identifiers.

- [ ] Stage the provider adoption while retaining a functional rollback path (AC: 3, 5, 6, 7, 11)
  - [ ] Update `EventStorePartyPayloadProtectionAdapter` to bind the shared provider while preserving current EventStore metadata and typed-outcome mapping; retain erasure-record/certificate evidence for deleted-versus-missing classification.
  - [ ] Add thin Parties policy, erasure-state, public-contract, and dependency adapters where required. Update `PartyPersonalDataCommandGuard`, `PersonalDataGraphInspector`, `PartyErasureOrchestrator`, `PartyDomainProcessor`, and `PartyProjectionUpdateOrchestrator` only at their provider dependencies; retain their domain semantics.
  - [ ] Update `PartiesServiceCollectionExtensions` and project/package references so local and shared providers can be selected during parity. Keep current local registrations and `PartyKeyRetryActor` until the relevant proof is green.
  - [ ] Stage rollout as: owner API/approval/pin; provider plus adapters with local default retained; dual-path parity; shared default; v2 write/read; rollback to a v2-capable retained path; then deletion. Do not combine first activation and deletion.
  - [ ] Do not rewrite historical events or perform key-material migration without a separately approved, tested rollback script and security-owner approval.

- [ ] Delete only the proven generic implementation and clean dependencies (AC: 7, 8, 9, 11)
  - [ ] After all governing proofs pass, delete the 18 MOVE files listed in Dev Notes. If a file's proof is absent, leave that file and the required registration intact.
  - [ ] Keep the five domain files and adapter seam listed in Dev Notes. Logical KEEP files may receive dependency-only changes but must not lose their domain policy.
  - [ ] Inventory `Hexalith.Parties.Contracts/Security`, especially key storage/management/rotation/audit interfaces and DTOs. Preserve public package compatibility through thin adapters or an intentional ADR/versioning plan.
  - [ ] Retain `CorrelationContextAccessor`, `ICorrelationContextAccessor`, `CorrelationIdMiddleware`, and their non-crypto usage unless a separately approved ownership change proves they are redundant.
  - [ ] Remove Dapr Actors and other package references only when no retained source uses them. Retain Dapr Client while kept erasure storage requires it; do not introduce direct Dapr/ORM persistence for new shared mechanics in Parties.
  - [ ] Verify `Hexalith.Parties.Security` contains domain GDPR policy/orchestration and provider adapters, not a second generic crypto/key engine.

- [ ] Validate, document, and close the guarded evidence (AC: 4-12)
  - [ ] Run the focused and full direct xUnit v3 test-assembly lanes in Testing and Validation Guidance; do not use `dotnet test --filter` as proof.
  - [ ] Run source-mode/package-mode builds in the repository-supported configuration, sequentially with `-m:1`, Central Package Management, warnings-as-errors, and the pinned dependency versions.
  - [ ] Run unit, topology, no-warning-override, no-leak, and environment-backed provider/KMS or sidecar lanes. Record Docker/network/environment skips as unproven release gates, not passes.
  - [ ] Exercise post-v2 rollback and restore-forward, then record exact commands/results, owner approval, release/root pin, and each of the seven deletion proofs in both the G5 matrix row and `../../../tests/test-summary.md`.
  - [ ] Run `git diff --check`; update sprint status and the Epic 7 crypto-retention action only when their stated exit conditions are actually met.

## Dev Notes

### Historical Start Blockers — 2026-07-16

- Epic 8 is Class C post-MVP maintenance with zero new PRD functional coverage. This story preserves completed behavior and corrects the domain/platform ownership boundary. [Source: `_bmad-output/initiative-parties/archive-v6/epics.md#Story-8.7-Data-protection-extraction`]
- The Story 8.7 draft spec is explicitly `blocked-prerequisite`. The existing Story 8.3 G5 `Payload protection engine package` row remains `needs-additive-api`; the 2026-07-11 owner-routing proposal says routing is not delivery or approval. [Source: `_bmad-output/initiative-parties/archive-v6/build-records/spec-8-7-data-protection-extraction.md`; `_bmad-output/initiative-parties/tickets/epic-domain-focus-refactoring-and-platform-extraction-class-c/evidence/story-8-3-platform-api-prerequisite-matrix.md#EventStore-Owner-Routing--2026-07-11`]
- After concurrent `/pushall` synchronization, the root-approved EventStore gitlink and checkout both equal `82ed167c...` (`v3.67.0-1-g82ed167c`). This removes checkout drift but does not open G5: the synchronized tree still exposes provider-neutral contracts and typed outcomes but no shared payload engine, `IPersonalDataPolicy`, `IErasureStateProvider`, or `pdenc-v2`, and no owner-approved G5 closure packet exists. ASP.NET Core Data Protection in EventStore backs opaque query cursors and is not G5.
- `epics.md`, Epic 8 context, the architecture spine, and the approved 2026-07-11 proposal retain `8.6 -> 8.7`; the draft spec calls 8.7 independent of 8.6. Treat story preparation and owner work as parallel-capable, but treat Parties source consumption as sequence-gated until an approved artifact resolves the conflict.
- Production KMS remains a release prerequisite before regulated EU personal data is processed, but the approved deletion guardrail says it is not the G5 story-start blocker. The actual start blockers are owner-approved G5 parity/provenance and the consuming-story sequence.

### Architecture and Domain Guardrails

- I3/I4: keep rollback paths until parity and exercised rollback; do not consume unapproved submodule APIs. I5: preserve public package compatibility. I7: preserve party GDPR/legal semantics, two-front-door erasure, D7 verification, Art.18, and consent/lawful-basis separation. I8: preserve protected payload compatibility, exports, processing records, certificates/reports, key zeroing, and no-leak behavior. [Source: `_bmad-output/initiative-parties/architecture/epic-8-domain-focus-2026-07-06/epic-8-domain-focus-2026-07-06.md#Invariants--Rules`]
- The approved crypto-retention proposal makes seven proofs mandatory before deletion: payload compatibility, typed unreadable/retry/circuit parity, no-leak diagnostics, Art.20 exports, Art.30 processing records, certificate/report plus I7 semantics, and rollback. Each proof must appear in the G5 row and test summary and pass against both paths. [Source: `_bmad-output/initiative-parties/sprint-change-proposal-2026-07-07-crypto-key-management-retention/sprint-change-proposal-2026-07-07-crypto-key-management-retention.md#4.2-Exit-criteria--what-Story-8.7-must-prove-before-any-deletion`]
- EventStore remains the platform persistence boundary. Keep current domain-owned `PartyErasureRecordStore` behavior in scope as a KEEP concern; do not use this story to redesign it. New shared mechanics must not add a new Parties direct-Dapr or ORM state path. [Source: `references/Hexalith.AI.Tools/hexalith-state-instructions.md`]
- Public command/query ingress and Dapr ACLs are unaffected. Projection/query is Story 8.6; client/MCP/AppHost/build/deploy is 8.8; UI is 8.9. No UI behavior changes are required, but regulated no-leak and honest erasure/export behavior remain parity evidence.

### Current Implementation Facts to Preserve

- `PartyPayloadProtectionService` currently writes `json+pdenc-v1` field envelopes using AES-256-GCM with a fresh 12-byte nonce and 16-byte tag, and zeroes transient key/plaintext buffers. It passes identity/event type/property path through recursion but does not currently authenticate them as AAD; v2 is therefore an intentional new format, not a silent implementation swap.
- `EventStorePartyPayloadProtectionAdapter` is the active `IEventPayloadProtectionService` seam. It publishes bounded scheme/format metadata, supports legacy metadata, validates metadata/bytes consistency, and maps destroyed, missing, denied, tampered, unavailable, and circuit outcomes without exposing raw provider text.
- Only erasure record/certificate evidence distinguishes a destroyed key from an unexplained missing key. Preserve that rule through provider erasure-state policy; missing key alone must never become a GDPR-success claim.
- `PartiesServiceCollectionExtensions` currently registers LocalDev storage, audit, key management/lifecycle/cache/rotation, retry/circuit services, `PartyPayloadProtectionService`, the EventStore adapter, and `PartyKeyRetryActor`. A dual registration/selection stage is required before default switching.
- `CryptoKeyManagementCompatibilityHarnessTests` already covers local v1 roundtrip, legacy, redacted/deleted/missing/tampered/unavailable/denied/mismatch/snapshot/large-field and no-leak cases through the adapter. It is not yet a two-provider harness; its export/processing evidence is not a substitute for real end-to-end query behavior.
- Persisted/protocol identities include the key path form `{tenant}/parties/{party}/v{version}`, `parties.keys.*` metrics, retry actor `PartyKeyRetryActor`, state `crypto-pending`, and reminder `retry-key-creation`. The owner provider must inventory and freeze all audit/rotation keys, actor names, and metrics before migration.

### File Ownership and Change Boundaries

MOVE behind the approved provider and delete locally only after the corresponding proof and post-v2 rollback pass:

- `src/Hexalith.Parties.Security/PartyPayloadProtectionService.cs`
- `src/Hexalith.Parties.Security/PartyKeyManagementService.cs`
- `src/Hexalith.Parties.Security/CachedPartyKeyManagementService.cs`
- `src/Hexalith.Parties.Security/PartyKeyLifecycleService.cs`
- `src/Hexalith.Parties.Security/IPartyKeyRetryScheduler.cs`
- `src/Hexalith.Parties.Security/ActorBackedPartyKeyRetryScheduler.cs`
- `src/Hexalith.Parties.Security/PartyKeyRetryActor.cs`
- `src/Hexalith.Parties.Security/IPartyKeyRetryActor.cs`
- `src/Hexalith.Parties.Security/DecryptionCircuitBreaker.cs`
- `src/Hexalith.Parties.Security/DecryptionCircuitOpenException.cs`
- `src/Hexalith.Parties.Security/KeyOperationAuditService.cs`
- `src/Hexalith.Parties.Security/TenantKeyRotationService.cs`
- `src/Hexalith.Parties.Security/TenantKeyRotationProgress.cs`
- `src/Hexalith.Parties.Security/TenantKeyRotationProgressConflictException.cs`
- `src/Hexalith.Parties.Security/ITenantKeyRotationCacheInvalidator.cs`
- `src/Hexalith.Parties.Security/LocalDevKeyStorageBackend.cs`
- `src/Hexalith.Parties.Security/PartyEncryptionKeyDestroyedException.cs`
- `src/Hexalith.Parties.Security/CryptoPendingRecord.cs`

KEEP in Parties; do not move without an ADR. Dependency-only edits are allowed to bind the shared provider while preserving domain semantics:

- `src/Hexalith.Parties.Security/PartyErasureOrchestrator.cs`
- `src/Hexalith.Parties.Security/ErasureVerificationService.cs`
- `src/Hexalith.Parties.Security/PartyErasureRecordStore.cs`
- `src/Hexalith.Parties.Security/PartyPersonalDataCommandGuard.cs`
- `src/Hexalith.Parties.Security/PersonalDataGraphInspector.cs`

KEEP as the provider seam:

- `src/Hexalith.Parties.Security/EventStorePartyPayloadProtectionAdapter.cs`

Likely UPDATE/rebind surfaces after the gates open:

- `src/Hexalith.Parties/Extensions/PartiesServiceCollectionExtensions.cs`
- `src/Hexalith.Parties/Domain/PartyDomainProcessor.cs`
- `src/Hexalith.Parties/Domain/PartyProjectionUpdateOrchestrator.cs`
- `src/Hexalith.Parties.Security/Hexalith.Parties.Security.csproj`
- Parties/project package references only where the approved owner artifact requires them
- local adapter/policy tests and `tests/Hexalith.Parties.IntegrationTests/Security/EncryptionPipelineIntegrationTests.cs`

Before cleanup, separately classify the adjacent public key/audit/rotation types in `src/Hexalith.Parties.Contracts/Security`. The domain services currently consume several generic-looking interfaces, and I5 forbids silently breaking their published package surface. Also keep the correlation accessor and middleware unless a separate ownership decision proves a replacement.

### Rollout and Rollback Design

The safe order is mandatory:

1. Owner G5 API, security approval, exact release/root pin, frozen formats/identities, and producer tests land.
2. Parties adds provider, policy/erasure adapters, and true dual-provider parity while the local path remains the default and fully registered.
3. Parties switches to the shared provider only after payload, legal-domain, no-leak, and state/metric parity is green.
4. The provider writes v2; tests read it through the provider, switch back to the retained rollback path, and prove both v1 and v2 remain readable without rewriting history or migrating keys.
5. Restore forward, rerun full validation, record all seven proofs, and only then delete the individually proven MOVE files.

The existing local provider cannot read v2 today. A DI-only rollback test performed before v2 writes is therefore insufficient and must not authorize deletion.

### Technical and Security Guidance

- Repository pins win: use SDK `10.0.302`, `net10.0`, C# 14, Dapr `1.18.4`, xUnit v3/Microsoft Testing Platform, Shouldly, NSubstitute, Central Package Management, `.slnx`, and warnings-as-errors. Do not bundle .NET, Dapr, test-library, or EventStore upgrades into Story 8.7.
- As of 2026-07-16, the repository pin aligns with SDK `10.0.302`; validate the accompanying .NET `10.0.10` runtime and package baseline through the dependency owners rather than bypassing repository pins in this refactor. [Official .NET 10.0.10 release](https://github.com/dotnet/core/blob/main/release-notes/10.0/10.0.10/10.0.10.md)
- .NET `AesGcm` requires nonce uniqueness under a key; the supported nonce size is 12 bytes, and the explicit-tag-size constructor should be used. AAD passed to encryption must be reconstructed identically for decryption. Preserve 16-byte tags and map authentication mismatch to bounded typed outcomes. [Microsoft `AesGcm.Encrypt`](https://learn.microsoft.com/en-us/dotnet/api/system.security.cryptography.aesgcm.encrypt?view=net-10.0), [nonce sizes](https://learn.microsoft.com/en-us/dotnet/api/system.security.cryptography.aesgcm.noncebytesizes?view=net-10.0), [`AesGcm.Decrypt`](https://learn.microsoft.com/en-us/dotnet/api/system.security.cryptography.aesgcm.decrypt?view=net-10.0)
- Continue `CryptographicOperations.ZeroMemory` for transient plaintext and key buffers. [Microsoft API](https://learn.microsoft.com/en-us/dotnet/api/system.security.cryptography.cryptographicoperations.zeromemory?view=net-10.0)
- ASP.NET Core Data Protection purpose/application-name and key-ring semantics are for its own isolation boundary; custom repositories also require separate at-rest protection assessment. They do not provide selective per-party crypto-shredding. [Microsoft purpose strings](https://learn.microsoft.com/en-us/aspnet/core/security/data-protection/consumer-apis/purpose-strings?view=aspnetcore-10.0), [configuration overview](https://learn.microsoft.com/en-us/aspnet/core/security/data-protection/configuration/overview?view=aspnetcore-10.0)
- xUnit v3 test projects are standalone executables under Microsoft Testing Platform. Keep this repository's direct assembly execution because prior solution/filter lanes could silently execute zero tests. [xUnit v3/MTP guidance](https://xunit.net/docs/getting-started/v3/microsoft-testing-platform)

### Previous Story and Git Intelligence

- Story 8.6 followed the same deletion-safety rule: it recorded the exact observed EventStore checkout, halted at `needs-additive-api`, edited no production source, and retained every rollback path. Apply that discipline here; do not infer approval from later producer commits or the visible checkout.
- Recent root history is primarily gitlink/provenance reconciliation and owner-routing planning. It reinforces exact root-pin evidence before consuming submodule APIs; it does not deliver G5.
- EventStore projection producer work demonstrates a useful owner-side pattern for G5: additive contracts, canonical/fingerprint goldens, structured outcomes instead of ambiguous exceptions, adversarial follow-up tests, and a real persisted-backend lane. G5 must still have its own named approval and payload-specific proofs.
- Preserve all concurrent user-owned commits and unrelated worktree changes. Only root-declared submodules may be initialized or updated, and nested submodules must not be initialized.

### Testing and Validation Guidance

Build sequentially and run direct xUnit v3 assemblies. Adapt paths or add provider-specific classes only after the approved package lands:

```bash
git ls-tree HEAD references/Hexalith.EventStore
git -C references/Hexalith.EventStore rev-parse HEAD
rg -n -F "Payload protection engine package" _bmad-output/implementation-artifacts/story-8-3-platform-api-prerequisite-matrix.md

dotnet build tests/Hexalith.Parties.Security.Tests/Hexalith.Parties.Security.Tests.csproj -c Debug -m:1 -p:UseHexalithProjectReferences=true -p:UseNuGetDeps=false -p:NuGetAudit=false -p:MinVerVersionOverride=1.0.0 --verbosity minimal
dotnet ./tests/Hexalith.Parties.Security.Tests/bin/Debug/net10.0/Hexalith.Parties.Security.Tests.dll -class Hexalith.Parties.Security.Tests.CryptoKeyManagementCompatibilityHarnessTests
dotnet ./tests/Hexalith.Parties.Security.Tests/bin/Debug/net10.0/Hexalith.Parties.Security.Tests.dll

dotnet build tests/Hexalith.Parties.IntegrationTests/Hexalith.Parties.IntegrationTests.csproj -c Debug -m:1 -p:UseHexalithProjectReferences=true -p:UseNuGetDeps=false -p:NuGetAudit=false -p:MinVerVersionOverride=1.0.0 --verbosity minimal
dotnet ./tests/Hexalith.Parties.IntegrationTests/bin/Debug/net10.0/Hexalith.Parties.IntegrationTests.dll -class Hexalith.Parties.IntegrationTests.Security.EncryptionPipelineIntegrationTests

dotnet build tests/Hexalith.Parties.Tests/Hexalith.Parties.Tests.csproj -c Debug -m:1 -p:UseHexalithProjectReferences=true -p:UseNuGetDeps=false -p:NuGetAudit=false -p:MinVerVersionOverride=1.0.0 --verbosity minimal
dotnet ./tests/Hexalith.Parties.Tests/bin/Debug/net10.0/Hexalith.Parties.Tests.dll -class Hexalith.Parties.Tests.Gateway.PartyDetailProjectionQueryActorTests -class Hexalith.Parties.Tests.Domain.PartyDomainProcessorValidationTests

pwsh scripts/test.ps1 -Lane unit
pwsh scripts/test.ps1 -Lane topology
bash scripts/check-no-warning-override.sh
git diff --check
```

Add owner-side unit/golden tests and a security-owner-approved real production-backend/KMS or sidecar lane. If credentials, Docker, sidecars, or network are unavailable, record the lane as environment-limited and keep the release/deletion gate open.

### References

- [Source: `_bmad-output/initiative-parties/archive-v6/epics.md#Story-8.7-Data-protection-extraction`]
- [Source: `_bmad-output/initiative-parties/archive-v6/build-records/spec-8-7-data-protection-extraction.md`]
- [Source: `_bmad-output/initiative-parties/archive-v6/epic-8-context.md`]
- [Source: `_bmad-output/initiative-parties/tickets/epic-domain-focus-refactoring-and-platform-extraction-class-c/evidence/story-8-3-platform-api-prerequisite-matrix.md#Payload-protection-engine-package`]
- [Source: `_bmad-output/initiative-parties/architecture/epic-8-domain-focus-2026-07-06/epic-8-domain-focus-2026-07-06.md`]
- [Source: `_bmad-output/initiative-parties/sprint-change-proposal-2026-07-07-crypto-key-management-retention/sprint-change-proposal-2026-07-07-crypto-key-management-retention.md`]
- [Source: `_bmad-output/initiative-parties/sprint-change-proposal-2026-07-11-eventstore-additive-api-prerequisite-routing/sprint-change-proposal-2026-07-11-eventstore-additive-api-prerequisite-routing.md#Package-B--Shared-payload-protection-engine-for-Story-8.7`]
- [Source: `_bmad-output/initiative-parties/adr-epic-7-crypto-key-management-split-2026-06-29/adr-epic-7-crypto-key-management-split-2026-06-29.md`]
- [Source: `_bmad-output/initiative-parties/tickets/epic-platform-alignment-adopt-commons-eventstore-class-b/tickets/story-crypto-key-management-migration-behind-eventstore-provider-contracts-plan.md`]
- [Source: `_bmad-output/initiative-parties/tickets/epic-domain-focus-refactoring-and-platform-extraction-class-c/tickets/story-projection-and-query-sdk-migration-plan.md`]
- [Source: `_bmad-output/project-context.md`]
- [Source: `references/Hexalith.AI.Tools/hexalith-state-instructions.md`]
- [Source: `src/Hexalith.Parties.Security/PartyPayloadProtectionService.cs`]
- [Source: `src/Hexalith.Parties.Security/EventStorePartyPayloadProtectionAdapter.cs`]
- [Source: `src/Hexalith.Parties/Extensions/PartiesServiceCollectionExtensions.cs`]
- [Source: `tests/Hexalith.Parties.Security.Tests/CryptoKeyManagementCompatibilityHarnessTests.cs`]
- [Source: `tests/Hexalith.Parties.IntegrationTests/Security/EncryptionPipelineIntegrationTests.cs`]

## Validation Summary

- Loaded the complete Epic 8 story requirements, PRD, whole and sharded architecture, UX conformance artifacts, draft Story 8.7 spec, Epic 8 context, Story 8.3 matrix, approved correction proposals, Epic 7 ADR/evidence, previous Story 8.6, persistent project contexts, repository instructions, current source, recent Git history, and official current technical guidance.
- Checklist corrections applied: retained the hard G5 gate; added the unresolved authoritative sequence gate; distinguished payload protection from cursor Data Protection; required exact root provenance; converted the existing harness into a true dual-provider plan; added real Art.20/Art.30 flow proof; preserved missing-versus-deleted semantics and public contracts; added AAD transplant tests; inventoried adjacent contract/correlation surfaces; and fixed the v2 rollback contradiction by requiring a post-write v2 rollback read before deletion.
- The story introduces no dependency upgrade or product/UX scope. Current official versions were reviewed only to confirm that repository pins remain authoritative and that the .NET security-patch delta must be routed separately.

## Dev Agent Record

### Agent Model Used

GPT-5 Codex

### Debug Log References

- 2026-10-08 - Revalidated G5 at Parties `998c0b649d7bbf01e0fed4cc79924662dd16cc91`, EventStore `9542d3c9f48bf9ce1c57f2ef68904703eaba56cc` / package `3.117.1`, and Builds `6f07763bd955d22ace0123798add528dc933bf51`. Recorded partial owner delivery and missing runtime/release/parity/rollback/approval receipts. Preserved the frozen spec, local engine, public APIs, and all rollback files; no production or dependency changes.
- 2026-10-05 - Revalidated the closed G5 gate at Parties `b3794a4dcbe2fff3e9ea5c420a3c4695e2d1a8ca`, matching EventStore `865cd9e49273dffbb1cdae85efeaf1aac322e09e` / package `3.113.0`, and observed Builds `90f3836dd7482db35c2c187a50999b99215919b0`. Preserved the frozen spec, local engine, public APIs, and all rollback files. Recorded remaining provider/release/parity/rollback/approval receipts; no production or dependency edits.
- 2026-10-03 - Revalidated G5 at Parties `06714c166c090200ac87373b11d8243aa11b2126` and matching EventStore `2c58ffda41759e895ace4b9625c9bd931a217672` (`v3.111.0`). Owner 8.2 is done, 8.3 in-progress, 8.4-8.11 backlog. Recorded partial contract/core delivery and remaining backend/package/parity/rollback/closure blockers; halted before production, dependency, or submodule changes.
- 2026-07-16T00:23:38+02:00 - Loaded sprint status and selected requested story `8-7-data-protection-extraction` from `_bmad-output/initiative-parties/archive-v6/sprint-status.yaml` (`backlog`).
- 2026-07-16T00:23:38+02:00 - Inspected the Story 8.3 G5 row; it remains `needs-additive-api` and owner routing explicitly remains non-delivery.
- 2026-07-16T00:23:38+02:00 - Initial provenance inspection found an older root gitlink and newer user-owned checkout; neither contained the required G5 engine.
- 2026-07-16T00:32:11+02:00 - Revalidated after concurrent `/pushall`: root gitlink and checkout both equal `82ed167c1c78d4ff50d3f8eab43850bb6abd0fe7`; the synchronized tree still lacks G5 and has no owner-approved G5 packet.
- 2026-07-16T00:23:38+02:00 - Confirmed Story 8.6 is blocked and the approved Epic 8 sequence remains authoritative despite the draft 8.7 spec's contradictory design note.
- 2026-07-16T00:23:38+02:00 - Halted before production, dependency, or submodule edits; all local crypto/key rollback files and registrations remain intact.
- 2026-09-06T16:34:00+02:00 - Course correction: Story 8.6 is `done` (2026-08-17). Story 8.7 stays `blocked` on G5; completing 8.6 does not waive that gate.
- 2026-09-07T23:02:00+02:00 - Spec `spec-8-7-data-protection-extraction.md` execution: G5 still `needs-additive-api` at EventStore `d45206f7cbd80a112519c1d4687d7279a745f0c5` / package `3.103.0`. Named missing receipts recorded; halted before production, dependency, or submodule edits.
- 2026-12-01 - Revalidated G5 at Parties `89323c5181fdd11fb1a490c22e4f492cc84bf501`. EventStore gitlink `40bd77cb897df63c0d5ef635d762162e9e20a941` (`v5.8.0-25-g40bd77cb8`) diverges from package `5.6.0`. Structural audit 32/32; retained files byte-identical to `869bd043`; Release 334/334 on package `5.6.0`. No mapped EventStore-from-source executable suite. No production or dependency changes.
- 2026-12-01 (EventStore `72f56708a`) - Fast-forwarded and staged `references/Hexalith.EventStore` (clean checkout, no nested submodules initialized) to `72f56708a3e5697456453e0a2a8324e30b0cdbb2` (`v5.8.0-29-g72f56708a`) at Parties `b4e70e8103907af867eecbceba385030e798ba85`, and updated `HexalithEventStoreVersion` to the latest published `5.8.0` per explicit user request (matching Builds default catalog `5.8.0`). Structural audit 32/32; 24 governed local security files, local DI, and `CryptoKeyManagementCompatibilityHarnessTests.cs` byte-identical to `869bd043`; Release 334/334 (19/19 harness) credited strictly to package `5.8.0` (source selectors empty in Release and Debug). No production, DI, public API, or non-EventStore gitlink changes.

### Completion Notes List

- 2026-10-08 closed-gate audit: 32/32 static checks passed; 24 retained files, local harness, local DI, and clean matching source identities verified. G5 stays `needs-additive-api`; 8.7 stays `blocked`; crypto-retention stays `open`. Product and provider-parity suites remain unrun and uncredited.
- 2026-10-05 static gate audit passed (32 G5 checks plus retained-file/DI checks). G5 remains `needs-additive-api`, Story 8.7 remains `blocked`, and the crypto-retention action remains `open`. I2/I19a classification and EventStore 8.11 closure are still prerequisites. Product/dual-provider/GDPR/post-v2 suites were not run or credited.
- 2026-10-03 gate audit supersedes the older source-absence statements: contracts and internal v2 source now exist, but no approved consumable G5 provider or closure does. Source migration stays blocked. Static inventory passed; dual-provider/GDPR/post-v2 suites were not run or credited.
- Source migration is blocked because no owner-approved G5 shared payload-protection engine, release/root pin, dual-path parity evidence, or exercised rollback is recorded. Story 8.6 is `done`; G5 remains the live halt.
- Historical story-creation absence claims are superseded by the current gate receipt: public policy/erasure contracts and internal v2 core now exist, but no approved consumable shared provider does. ASP.NET Core cursor Data Protection is not a substitute.
- No production source, project/package dependency, or submodule pointer was changed and no product tests were run during story creation. The local implementation remains the required rollback path.
- 2026-09-07 spec execution confirmed the same halt at EventStore `d45206f7` / package `3.103.0`. Dual-provider, GDPR, and post-v2 rollback suites were not run and are not credited.
- 2026-12-01 closed-gate audit: 32/32 static checks passed; 24 retained files, local harness, and local DI remain byte-identical to `869bd043`. G5 stays `needs-additive-api`; 8.7 stays `blocked`; crypto-retention stays `open`. Release Security.Tests 334/334 on package `5.6.0`; executable tests are not credited against the diverged EventStore gitlink.
- 2026-12-01 (EventStore `72f56708a`) closed-gate audit: 32/32 static checks passed; 24 governed local security files, local DI, and `CryptoKeyManagementCompatibilityHarnessTests.cs` remain byte-identical to `869bd043`; zero nested EventStore submodules initialized. G5 stays `needs-additive-api`; 8.7 stays `blocked`; DW-97 and Epic 7 crypto-retention stay `open`; `epic-8` stays `done`. Release Security.Tests 334/334 (19/19 harness) credited strictly to package `5.8.0`; executable tests are not credited against staged EventStore gitlink `72f56708a`. Committing/pushing the gitlink requires owner ratification in `.gitlink-signoff.tsv` for `rc-gate.yml`.

### File List

**Added**

- `_bmad-output/implementation-artifacts/8-7-data-protection-extraction.md`
- `_bmad-output/implementation-artifacts/spec-8-7-data-protection-extraction-7.md`
- `_bmad-output/implementation-artifacts/tests/story-8-7-g5-2026-12-01/`
- `_bmad-output/implementation-artifacts/spec-8-7-data-protection-extraction-8.md`
- `_bmad-output/implementation-artifacts/tests/story-8-7-g5-2026-12-01-72f56708/`

**Modified**

- `_bmad-output/implementation-artifacts/epic-8-context.md`
- `_bmad-output/implementation-artifacts/story-8-3-platform-api-prerequisite-matrix.md`
- `_bmad-output/implementation-artifacts/sprint-status.yaml`
- `_bmad-output/implementation-artifacts/spec-8-7-data-protection-extraction.md`
- `_bmad-output/implementation-artifacts/tests/test-summary.md`
- `_bmad-output/implementation-artifacts/8-7-data-protection-extraction.md`
- `_bmad-output/implementation-artifacts/deferred-work.md`
- `references/Hexalith.EventStore` (staged root gitlink fast-forward to `72f56708a3e5697456453e0a2a8324e30b0cdbb2`, uncommitted)

### spec-8-7-data-protection-extraction-2

[Original record](../../../archive-v6/build-records/spec-8-7-data-protection-extraction-2.md)

```yaml
title: '8.7 Data-protection extraction at the G5 gate'
type: 'refactor'
created: '2026-10-09'
status: 'blocked'
baseline_commit: '91efcfd9ed31a0b4cb39dfe8263ddb48842190fb'
route: 'dispatch'
review_loop_iteration: 0
context:
  - '{project-root}/_bmad-output/implementation-artifacts/epic-8-context.md'
  - '{project-root}/_bmad-output/implementation-artifacts/8-7-data-protection-extraction.md'
  - '{project-root}/_bmad-output/implementation-artifacts/spec-8-7-data-protection-extraction.md'
```

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Parties owns generic payload encryption and key mechanics. An unproven shared replacement could make historical data unreadable, misstate erasure, or strand v2 writes after rollback.

**Approach:** Recheck G5. While closed, record evidence and retain production. Once approved and consumable, select the shared provider reversibly, prove parity and post-v2 switch-back, then remove proven generic code.

## Boundaries & Constraints

**Always:** Before integration, require G5 `available`, named owner/security approval, EventStore 8.11 closure, approved source/package identity, approved I2/I19a policy classification, and runtime/backend/release enrollment. Before switching defaults or deleting code, require dual-provider parity and exercised rollback. Preserve plaintext/v1/v2 and redacted reads, typed failures, tenant isolation, key zeroing, PII-free diagnostics, GDPR semantics, default-on crypto-shredding, public security APIs, and a v2-capable local rollback path. Production KMS is a separate release gate.

**Never:** Change production or dependencies while G5 is closed; treat owner 8.3 completion, its nonpackable core, source presence, or cursor Data Protection as the payload engine; delete local code before all seven deletion proofs and post-v2 rollback. Format or `IErasureVerificationService` changes require approval. Exclude 8.8/8.9.

## I/O & Edge-Case Matrix

| State | Expected behavior | Failure handling |
|-------|-------------------|------------------|
| Missing G5 receipt | Remain blocked; retain local DI/files | Name missing proof; credit no unrun tests |
| Plaintext, v1/v2, redacted, malformed event/snapshot | Both providers yield equivalent reads or typed outcomes | Distinguish deleted, missing, denied, outage, and tamper; only proven erasure yields redaction |
| Persisted v2, local/shared switch | Local reads v1/v2; forward switch succeeds without rewrite | Mismatch blocks adoption/deletion |

</frozen-after-approval>

## Code Map

- `_bmad-output/initiative-parties/tickets/epic-domain-focus-refactoring-and-platform-extraction-class-c/evidence/story-8-3-platform-api-prerequisite-matrix.md:196` -- G5 remains `needs-additive-api`; I2/I19a approval is pending at line 225. Its owner-8.3-status check is stale; preserve approval cells.
- `references/Hexalith.EventStore/_bmad-output/implementation-artifacts/8-3-pdenc-v2-core-cryptographic-engine.md` -- 8.3 is done but disclaims G5; 8.4–8.11 are backlog; Server defaults to no-op.
- `src/Hexalith.Parties.Security/PartyPayloadProtectionService.cs` and `EventStorePartyPayloadProtectionAdapter.cs` -- local engine and active seam; retain for rollback.
- `src/Hexalith.Parties/Extensions/PartiesServiceCollectionExtensions.cs:137` and `src/Hexalith.Parties/Domain/PartyDomainProcessor.cs:694` -- local DI and v1 coupling; wait for G5.
- `tests/Hexalith.Parties.Tests/FitnessTests/PlatformApiPrerequisitesTests.cs:110` -- expects owner 8.3 `in-progress`; reconcile with `done` without promoting G5.

## Tasks & Acceptance

**Execution:**
- [x] `_bmad-output/initiative-parties/tickets/epic-domain-focus-refactoring-and-platform-extraction-class-c/evidence/story-8-3-platform-api-prerequisite-matrix.md` -- checked owner 8.3/8.11 proof, approvals, pins, parity, and rollback; halted at closed G5 on 2026-10-09.
- [x] `tests/Hexalith.Parties.Tests/FitnessTests/PlatformApiPrerequisitesTests.cs`, `_bmad-output/initiative-parties/archive-v6/build-records/8-7-data-protection-extraction.md`, `_bmad-output/initiative-parties/tickets/epic-domain-focus-refactoring-and-platform-extraction-class-c/evidence/story-8-3-platform-api-prerequisite-matrix.md`, and `_bmad-output/initiative-parties/tests/test-summary.md` -- reconciled owner 8.3 `done` and recorded the closed gate without promoting G5 or crediting unrun tests.
- [ ] `tests/Hexalith.Parties.Security.Tests/CryptoKeyManagementCompatibilityHarnessTests.cs` -- after G5 opens, run identical v1/v2, AAD-transplant, legacy, key-failure, restart, and no-leak vectors through both providers.
- [ ] `src/Hexalith.Parties/Extensions/PartiesServiceCollectionExtensions.cs`, `src/Hexalith.Parties.Security/EventStorePartyPayloadProtectionAdapter.cs`, and `src/Hexalith.Parties/Domain/PartyDomainProcessor.cs` -- add reversible selection and v2-safe mapping; retain local fallback and public APIs.
- [ ] `tests/Hexalith.Parties.Tests/Gateway/PartySdkQueryHandlerTests.cs`, `tests/Hexalith.Parties.Security.Tests/ErasureVerificationServiceTests.cs`, and `tests/Hexalith.Parties.IntegrationTests/Security/EncryptionPipelineIntegrationTests.cs` -- prove real export, processing, erasure, persisted state, and post-v2 switch-back.
- [ ] `_bmad-output/initiative-parties/tickets/epic-domain-focus-refactoring-and-platform-extraction-class-c/evidence/story-8-3-platform-api-prerequisite-matrix.md`, `_bmad-output/initiative-parties/tests/test-summary.md`, and `_bmad-output/initiative-parties/archive-v6/sprint-status.yaml` -- record seven proofs and exact identities before deletion; preserve KEEP files and adapter.

**Acceptance Criteria:**
- Given any missing G5 receipt, when 8.7 runs, then it remains blocked without production, dependency, or rollback-path changes.
- Given an approved provider, when both paths process mixed histories and GDPR workflows, then outcomes, persisted state, erasure evidence, and diagnostics match.
- Given persisted v2 writes, when selection switches to local and back, then v1/v2 remain readable without migration; failure prevents adoption or deletion.

## Implementation Notes

## Spec Change Log

- 2026-10-09: Rechecked G5 at Parties `91efcfd9ed31a0b4cb39dfe8263ddb48842190fb` with matching clean EventStore `75a08f0069d8c2495d9dff20a0deb84edb6cc638` and Builds `fef031806321793c9effb17235c2465118984432`; both catalogs select EventStore `3.117.1`. Owner 8.3 is `done`, but its non-packable core closure explicitly disclaims G5. Owner 8.4–8.11, provider/backend/release enrollment, I2/I19a approval, dual-provider parity, and post-v2 rollback remain open. The 32 G5 static checks and 33 focused fitness tests passed. Production, dependencies, and rollback paths were preserved; provider, GDPR, and post-v2 suites were not run or credited.

## Review Triage Log

## Verification

**2026-10-09 closed-gate result:** Debug source-mode `Hexalith.Parties.Tests` build passed with 0 warnings and 0 errors; direct `PlatformApiPrerequisitesTests` execution passed 33/33 with no skips. The recorded 32-command G5 inspection passed 32/32, and the local rollback-file/DI and clean gitlink checks passed. Dual-provider, GDPR, and post-v2 rollback tests remain unrun because G5 is closed.

**Commands:**
- `git ls-tree HEAD references/Hexalith.EventStore references/Hexalith.Builds`; compare each checkout's `git rev-parse HEAD` and `git status --porcelain` -- matching, clean identities.
- Build `tests/Hexalith.Parties.Tests/Hexalith.Parties.Tests.csproj` in Debug source mode and invoke its xUnit v3 assembly with `-class Hexalith.Parties.Tests.FitnessTests.PlatformApiPrerequisitesTests` -- current owner-state assertion passes without changing G5.
- When G5 opens, run direct Security, Parties, and Integration assemblies plus unit/topology, no-warning-override, and `git diff --check` -- parity and rollback pass; record skips.

### spec-8-7-data-protection-extraction-3

[Original record](../../../archive-v6/build-records/spec-8-7-data-protection-extraction-3.md)

```yaml
title: '8.7 Data-protection extraction at the G5 gate'
type: 'refactor'
created: '2026-10-09'
status: 'blocked'
route: 'dispatch'
review_loop_iteration: 0
baseline_commit: 'b0fca072d54082d94467fc316ec24a809daea84e'
story_key: '8-7-data-protection-extraction'
context:
  - '{project-root}/_bmad-output/implementation-artifacts/epic-8-context.md'
  - '{project-root}/_bmad-output/implementation-artifacts/8-7-data-protection-extraction.md'
  - '{project-root}/_bmad-output/implementation-artifacts/story-8-3-platform-api-prerequisite-matrix.md'
```

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Parties owns generic payload encryption and key mechanics. A premature provider switch could break historical reads, erasure claims, or v2 rollback.

**Approach:** Recheck G5 and retain production while closed. After approval, adopt through reversible DI, prove persisted-history and GDPR parity, exercise post-v2 rollback, then remove proven generic code.

## Boundaries & Constraints

**Always:** Require G5 `available`, named security/owner approval, EventStore 8.11 closure, exact source/package identity, I2/I19a classification, runtime/backend/release enrollment, golden vectors, and rollback before adoption. Preserve plaintext, v1/v2, redacted and snapshot reads; typed failures, tenant isolation, key zeroing, PII-free diagnostics, exports, processing records, and erasure evidence. Only certificate or erasure-record proof establishes key destruction as erasure. Keep crypto-shredding default true and local v2 reads before switching writes. Production KMS is a separate release gate.

**Never:** Change production, dependencies, or gitlinks while G5 is closed; mistake the internal v2 core or cursor Data Protection for the provider; delete local rollback before dual-provider parity, seven proofs, and post-v2 switch-back. Contract, format, or erasure-semantic changes require separate approval. Exclude 8.8/8.9.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|---------------|---------------------------|----------------|
| Closed G5 | Missing required receipt | Remain blocked; retain local DI/files | Name gaps; credit no unrun tests |
| Mixed history | Plaintext, v1/v2, redacted, malformed event or snapshot | Both providers reconstruct equivalent state or bounded typed outcomes | Missing, denied, outage, tamper, and destroyed-key outcomes stay distinct |
| Rollback | Shared provider has persisted v2 writes | Local path reads v1/v2, then shared path resumes without rewriting history | Any mismatch blocks default switch and deletion |

</frozen-after-approval>

## Code Map

- `_bmad-output/initiative-parties/tickets/epic-domain-focus-refactoring-and-platform-extraction-class-c/evidence/story-8-3-platform-api-prerequisite-matrix.md:220` -- G5 is closed; I2/I19a approval is pending at :249.
- `references/Hexalith.EventStore/_bmad-output/implementation-artifacts/sprint-status.yaml:310` -- owner 8.3 done, 8.4-8.11 backlog; `references/Hexalith.EventStore/src/Hexalith.EventStore.Server/Configuration/ServiceCollectionExtensions.cs:95` registers no-op.
- `src/Hexalith.Parties.Security/PartyPayloadProtectionService.cs:21` -- local v1 engine; no v2 reads. `EventStorePartyPayloadProtectionAdapter.cs:15` maps metadata and typed outcomes.
- `src/Hexalith.Parties/Extensions/PartiesServiceCollectionExtensions.cs:137` -- local key/crypto registrations; :187 binds the active adapter. `src/Hexalith.Parties/Domain/PartyDomainProcessor.cs:694` has format coupling.
- `tests/Hexalith.Parties.Security.Tests/CryptoKeyManagementCompatibilityHarnessTests.cs:699` -- local-only harness; extend for both providers.
- `_bmad-output/initiative-parties/archive-v6/build-records/8-7-data-protection-extraction.md:228` -- authoritative 18 MOVE, five KEEP, and adapter KEEP inventory; :272 defines rollout and rollback order.

## Tasks & Acceptance

**Execution:**
- [x] `_bmad-output/initiative-parties/tickets/epic-domain-focus-refactoring-and-platform-extraction-class-c/evidence/story-8-3-platform-api-prerequisite-matrix.md` and owner status -- recheck G5 at pinned EventStore `75a08f0069d8c2495d9dff20a0deb84edb6cc638` / package `3.117.1`; still closed.
- [ ] `_bmad-output/initiative-parties/tickets/epic-domain-focus-refactoring-and-platform-extraction-class-c/evidence/story-8-3-platform-api-prerequisite-matrix.md` -- record approval, owner closure, identity, policy classification, producer proof, and rollback before changing G5 status.
- [ ] `tests/Hexalith.Parties.Security.Tests/CryptoKeyManagementCompatibilityHarnessTests.cs` -- run fixed v1/v2, AAD transplant, legacy, key-state, snapshot, restart, and no-leak vectors through both providers.
- [ ] `src/Hexalith.Parties.Security/EventStorePartyPayloadProtectionAdapter.cs`, `src/Hexalith.Parties/Extensions/PartiesServiceCollectionExtensions.cs`, and `src/Hexalith.Parties/Domain/PartyDomainProcessor.cs` -- add reversible provider selection and v2-safe mapping, retaining local default and public APIs until parity passes.
- [ ] `tests/Hexalith.Parties.Tests/Gateway/PartySdkQueryHandlerTests.cs`, `tests/Hexalith.Parties.Security.Tests/ErasureVerificationServiceTests.cs`, and `tests/Hexalith.Parties.IntegrationTests/Security/EncryptionPipelineIntegrationTests.cs` -- prove export, processing, erasure, persisted state, and post-v2 switch-back.
- [ ] `_bmad-output/initiative-parties/tickets/epic-domain-focus-refactoring-and-platform-extraction-class-c/evidence/story-8-3-platform-api-prerequisite-matrix.md` and `_bmad-output/initiative-parties/tests/test-summary.md` -- record seven deletion proofs and exact identities before removing any MOVE file; keep domain files and adapter.

**Acceptance Criteria:**
- Given any missing G5 receipt, when Story 8.7 is attempted, then it remains blocked without production, dependency, or rollback-path changes.
- Given an approved provider, when both paths process mixed histories and GDPR workflows, then typed outcomes, persisted state, erasure evidence, and diagnostics match.
- Given persisted v2 writes, when selection switches to local and back, then v1/v2 remain readable without migration; any mismatch prevents adoption or deletion.

## Implementation Notes

- 2026-10-09 closed-gate execution at Parties `bc076222132783cb9a95a5442b1dbe1582ab8842`: G5 remains `needs-additive-api`; Story 8.7 remains blocked. EventStore and Builds root gitlinks match clean checkouts `75a08f0069d8c2495d9dff20a0deb84edb6cc638` and `fef031806321793c9effb17235c2465118984432`; both selectors retain EventStore package `3.117.1`. This is observed identity, not adoption approval.
- EventStore 8.3 is `done`, but its core remains non-packable and explicitly disclaims G5 authority. Owner 8.4-8.11 remain `backlog`; Server still selects the no-op. Missing receipts include named security/owner approval, I2/I19a classification, a consumable runtime and production backend, compatibility/lifecycle and persistence integration, release enrollment, producer and dual-provider consumer proof, seven deletion proofs, and exercised post-v2 switch-back. Production KMS remains a separate release gate.
- The 32 recorded G5 static checks and retention checks passed. The focused prerequisites build passed with zero warnings/errors; its direct test class ran 33 tests and failed one unrelated Tenants identity assertion (`0d8cc8d8` expected, `cc17b071` selected). No dual-provider, GDPR, or post-v2 tests ran or received credit. Production, dependencies, gitlinks, public APIs, local DI, and rollback files remain untouched. Exact commands and results are in `../../../tests/test-summary.md`.

## Spec Change Log

- 2026-10-09: Recorded the closed G5 gate and focused verification without changing the frozen intent or adoption status.

## Review Triage Log

## Design Notes

Local AES-GCM v1 has no AAD and cannot read v2. Freeze key paths, metrics, retry actor state/reminder names, and metadata against both providers before changing defaults.

## Verification

**Commands:**
- `git ls-tree HEAD references/Hexalith.EventStore references/Hexalith.Builds` plus clean matching submodule checkout/status checks -- exact selected identities.
- Build and directly run focused xUnit v3 Security, Parties, and Integration assemblies in Debug source mode after G5 opens -- dual-provider and GDPR parity with no skipped proof.
- `pwsh scripts/test.ps1 -Lane unit`, `pwsh scripts/test.ps1 -Lane topology`, `bash scripts/check-no-warning-override.sh`, and `git diff --check` -- passes; report any environment-limited lane separately.

### spec-8-7-data-protection-extraction-4

[Original record](../../../archive-v6/build-records/spec-8-7-data-protection-extraction-4.md)

```yaml
title: '8.7 G5 revalidation and data-protection extraction'
type: 'refactor'
created: '2026-10-10'
status: 'blocked'
baseline_commit: '56cb4401c4179d431385ad3d931fefa402e4fc5a'
route: 'dispatch'
review_loop_iteration: 0
story_key: '8-7-data-protection-extraction'
context:
  - '{project-root}/_bmad-output/implementation-artifacts/epic-8-context.md'
  - '{project-root}/_bmad-output/implementation-artifacts/8-7-data-protection-extraction.md'
  - '{project-root}/_bmad-output/implementation-artifacts/story-8-3-platform-api-prerequisite-matrix.md'
```

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Parties owns generic payload protection and key mechanics. Premature extraction risks unreadable histories, false erasure claims, and failed v2 rollback.

**Approach:** Revalidate G5, retaining the local implementation while closed. After approved owner closure, adopt through reversible selection, prove parity and post-v2 switch-back, then remove individually proven generic files.

## Boundaries & Constraints

**Always:** Before adoption require G5 `available`, named owner/security approval, EventStore 8.11 closure, approved source/package identity, I2/I19a classification, runtime/backend/release enrollment, golden vectors, and rollback proof. Preserve plaintext, v1/v2, redacted/snapshot reads; typed failures, tenant isolation, key zeroing, PII-free diagnostics, exports, processing records, certificates, and default-on crypto-shredding. A missing key alone never proves erasure. Local v2 reads must work before shared-provider writes; production KMS is a separate release gate.

**Never:** Change production, dependencies, or gitlinks while G5 is closed; mistake the internal core, reader, or cursor Data Protection for a provider; delete rollback before dual-provider parity, seven deletion proofs, and post-v2 switch-back. Public contract, format, or erasure changes need separate approval. Exclude 8.8/8.9.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
| --- | --- | --- | --- |
| Closed gate | Missing G5 receipt | Keep blocked, local provider and DI intact | Record gap; no unrun-test credit |
| Mixed history | Plaintext, v1/v2, redacted, malformed event/snapshot | Equivalent state or bounded typed outcome | Distinguish missing, denied, outage, tamper, destroyed |
| Switch-back | Shared v2 writes | Local reads v1/v2, shared path resumes without rewrite | Mismatch blocks switch/deletion |

</frozen-after-approval>

## Code Map

- `_bmad-output/initiative-parties/tickets/epic-domain-focus-refactoring-and-platform-extraction-class-c/evidence/story-8-3-platform-api-prerequisite-matrix.md:220` -- G5 `needs-additive-api`; :249 I2/I19a pending.
- `references/Hexalith.EventStore/_bmad-output/implementation-artifacts/sprint-status.yaml:312` -- owner 8.4 done; 8.5-8.11 backlog. Its reader remains non-packable.
- `references/Hexalith.EventStore/src/Hexalith.EventStore.PayloadProtection/Hexalith.EventStore.PayloadProtection.csproj:5` and `references/Hexalith.EventStore/src/Hexalith.EventStore.Server/Configuration/ServiceCollectionExtensions.cs:95` -- non-packable core; server no-op. No AzureKeyVault or release enrollment.
- `Directory.Packages.props:5` and `references/Hexalith.Builds/Props/Directory.Packages.props:9` -- Parties selects EventStore `3.117.1`; Builds defaults `3.119.0`. Current clean gitlinks: EventStore `785260fa233880e403bf80bd1bc2f1d53b1f4836`, Builds `6a002df5fa60f2f880f09ffd90b3bfaf819bcbf5`; neither is G5 approval.
- `src/Hexalith.Parties.Security/{PartyPayloadProtectionService.cs,EventStorePartyPayloadProtectionAdapter.cs}` and `src/Hexalith.Parties/Extensions/PartiesServiceCollectionExtensions.cs:137` -- local v1 engine, adapter, active DI; retain for rollback.
- `tests/Hexalith.Parties.Security.Tests/CryptoKeyManagementCompatibilityHarnessTests.cs:699` -- local-only harness. `tests/Hexalith.Parties.IntegrationTests/Security/EncryptionPipelineIntegrationTests.cs` -- persisted workflow tests.
- `_bmad-output/initiative-parties/archive-v6/build-records/8-7-data-protection-extraction.md:252` -- 18 MOVE, five KEEP, adapter KEEP; :298 rollout order. Preserve public Contracts security types.

## Tasks & Acceptance

**Execution:**
- [x] `_bmad-output/implementation-artifacts/{8-7-data-protection-extraction.md,story-8-3-platform-api-prerequisite-matrix.md,tests/test-summary.md}` -- record current gate, identities, missing receipts, and stale fitness assertions; keep 8.7 blocked.
- [x] `references/Hexalith.EventStore/_bmad-output/implementation-artifacts/{sprint-status.yaml,8-11-g5-evidence-and-approval-closure.md}` and Parties G5 matrix -- verify owner approval, policy classification, enrollment, and consumed identity before adoption.
- [ ] `tests/Hexalith.Parties.Security.Tests/CryptoKeyManagementCompatibilityHarnessTests.cs` -- run legacy, v1/v2, AAD transplant, snapshot, key-state, no-leak vectors through both providers.
- [ ] `src/Hexalith.Parties.Security/EventStorePartyPayloadProtectionAdapter.cs`, `src/Hexalith.Parties/Extensions/PartiesServiceCollectionExtensions.cs`, and `src/Hexalith.Parties/Domain/PartyDomainProcessor.cs` -- add reversible selection and v2-safe mapping; retain local default until parity.
- [ ] `tests/Hexalith.Parties.IntegrationTests/Security/EncryptionPipelineIntegrationTests.cs` and GDPR query/erasure tests -- prove persisted state, export, processing, certificate outcomes, post-v2 switch-back.
- [ ] `_bmad-output/implementation-artifacts/{story-8-3-platform-api-prerequisite-matrix.md,tests/test-summary.md}` -- record seven deletion proofs and identities before removing proven MOVE files; retain KEEP files and adapter.

**Acceptance Criteria:**
- Given a missing G5 receipt, when 8.7 runs, then it remains blocked with production, dependencies, and rollback intact.
- Given an approved provider, when both paths process mixed histories and GDPR workflows, then persisted state, typed outcomes, erasure evidence, and diagnostics match.
- Given persisted v2 writes, when selection switches local and back, then v1/v2 remain readable without rewrite; mismatch prevents adoption/deletion.

## Implementation Notes

- 2026-10-10: G5 remains closed. EventStore 8.4 now has an internal mixed-history
  compatibility router, but the core is non-packable and has no approved
  runtime/backend/release enrollment. Stories 8.5-8.11 and the named G5 and
  I2/I19a approvals remain open. No shared-provider adoption, v2 write mode,
  production code, dependency, gitlink, or rollback-file change was made.
- The pre-existing owner 8.4 `backlog` fitness assertion was updated to `done`.
  The current root-gitlink fitness guard still fails on an observed, unapproved
  Builds identity; its expected approval identity was preserved. The historical
  32-check reproduction procedure also assumes both package selectors are
  `3.117.1`; Builds now defaults to `3.119.0`.
- Remaining execution tasks are gated by EventStore 8.11 closure, G5
  `available`, approved identity and policy classification, producer-consumer
  parity, and post-v2 switch-back. No unrun dual-provider or GDPR test is
  credited as proof.

## Spec Change Log

- 2026-10-10: Revalidated the closed G5 gate at the current clean EventStore
  and Builds gitlinks, recorded owner 8.4 completion and remaining receipts,
  repaired the one stale owner-status fitness assertion, and kept adoption
  blocked. Frozen intent and acceptance text are unchanged.

## Review Triage Log

## Verification

**Commands:**
- `git ls-tree HEAD references/Hexalith.EventStore references/Hexalith.Builds` and clean checkout/status checks -- record exact selected identities.
- Build and directly run focused Security, Parties, and Integration xUnit v3 assemblies in Debug source mode after G5 opens -- no skipped parity proof; assert persisted end state.
- `pwsh scripts/test.ps1 -Lane unit`, `pwsh scripts/test.ps1 -Lane topology`, `bash scripts/check-no-warning-override.sh`, and `git diff --check` -- report each result and any environment blocker separately.

**Results (2026-10-10):**
- G5 static audit: 32/32 matrix commands passed; 24 retained files, local
  harness, four DI registrations, clean matching EventStore/Builds checkouts,
  and package selectors `3.117.1`/`3.119.0` verified. The older procedure
  fails only its dated both-`3.117.1` selector assertion.
- Debug source-mode Parties fitness build: 0 warnings/errors. Focused G5
  matrix method: 1/1 passed. Full prerequisite class: 32/33 passed; the
  remaining final-set identity test expects Builds `fef03180` while HEAD
  selects `6a002df5`. Exact identities and commands are in
  `../../../tests/test-summary.md`.
- `pwsh scripts/test.ps1 -Lane unit`: exit 1. Contracts 181/181,
  Authentication 12/12, Client 171/171 passed; Server compilation stopped on
  CS0246/CS1061 for EventStore identity-history types absent from the
  selected Release package graph. Remaining unit projects did not run.
- `pwsh scripts/test.ps1 -Lane topology`: exit 1 before tests on the same
  CS0246/CS1061 compilation errors.
- `bash scripts/check-no-warning-override.sh`: exit 0. `git diff --check`:
  exit 2 on required CRLF endings; `git -c core.whitespace=cr-at-eol diff
  --check`: exit 0.
- Dual-provider mixed-history, GDPR, and post-v2 switch-back matrix rows are
  not run and remain unproven because G5 is closed.

### spec-8-7-data-protection-extraction-5

[Original record](../../../archive-v6/build-records/spec-8-7-data-protection-extraction-5.md)

```yaml
title: '8.7 Data-protection extraction at the G5 gate'
type: 'refactor'
created: '2026-10-11'
status: 'ready-for-dev'
route: 'dispatch'
review_loop_iteration: 0
baseline_commit: '4a80e6a8e9c2e0a9ee0eb38735dd405ecc3d4e2e'
story_key: '8-7-data-protection-extraction'
context:
  - '{project-root}/_bmad-output/implementation-artifacts/8-7-data-protection-extraction.md'
  - '{project-root}/_bmad-output/implementation-artifacts/story-8-3-platform-api-prerequisite-matrix.md'
```

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Parties owns generic payload protection and keys. Premature extraction risks unreadable history, false erasure claims, and failed v2 rollback.

**Approach:** Revalidate G5 at consumed identities. While closed, record evidence and retain local protection. After approved owner closure, add reversible selection, prove parity and post-v2 switch-back, then remove proven generic files.

## Boundaries & Constraints

**Always:** Gate adoption on G5 `available`, EventStore 8.11 closure, owner/security approval, source/package identity, I2/I19a classification, and runtime/backend/release enrollment. Gate deletion on dual-provider parity, seven proofs, and post-v2 switch-back. Preserve plaintext, v1/v2, redacted and snapshot reads; typed failures, tenant isolation, key zeroing, no-leak diagnostics, GDPR behavior, certificates, and default-on crypto-shredding. Missing keys alone do not prove erasure. Prove local v2 reads before shared v2 writes; production KMS is a separate release gate.

**Never:** Change production, dependencies, or gitlinks while G5 is closed; mistake the internal core, reader, or cursor Data Protection for a provider; delete local rollback before proof. Public contract, format, and erasure changes need separate approval. Exclude 8.8/8.9.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
| --- | --- | --- | --- |
| Closed gate | Any missing G5 receipt | Keep Story 8.7 blocked and local DI/files intact | Name missing proof; credit no unrun test |
| Mixed history | Plaintext, v1/v2, redacted or malformed event/snapshot | Both providers give equivalent state or typed outcome | Distinguish missing, denied, outage, tamper, and destroyed |
| Switch-back | Persisted shared-provider v2 writes | Local reads v1/v2; switching forward works without rewrite | Any mismatch blocks adoption and deletion |

</frozen-after-approval>

## Code Map

- `_bmad-output/initiative-parties/tickets/epic-domain-focus-refactoring-and-platform-extraction-class-c/evidence/story-8-3-platform-api-prerequisite-matrix.md:220` -- G5 `needs-additive-api`; I2/I19a pending at :249. Append dated evidence, preserve gates.
- `references/Hexalith.EventStore/_bmad-output/implementation-artifacts/sprint-status.yaml:261` -- owner 8.4 done; 8.5–8.11 backlog; 8.11 approval packet absent.
- `references/Hexalith.EventStore/src/Hexalith.EventStore.PayloadProtection/Hexalith.EventStore.PayloadProtection.csproj:5` and `references/Hexalith.EventStore/src/Hexalith.EventStore.Server/Configuration/ServiceCollectionExtensions.cs:95` -- non-packable core; Server no-op. Azure and release enrollment absent.
- `Directory.Packages.props:5` and `references/Hexalith.Builds/Props/Directory.Packages.props:9` -- EventStore package `3.117.1` versus Builds `3.120.0`; clean gitlinks EventStore `25f063e9fee2da1f4e00acb512083c2ca223d12a`, Builds `db20fea8b616dc0b0c57a72d65b0c785ff460f18`.
- `src/Hexalith.Parties/Extensions/PartiesServiceCollectionExtensions.cs:187` and `src/Hexalith.Parties.Security/{PartyPayloadProtectionService.cs,EventStorePartyPayloadProtectionAdapter.cs}` -- active local provider and adapter; retain for rollback.

## Tasks & Acceptance

**Execution:**
- [ ] `_bmad-output/initiative-parties/archive-v6/build-records/8-7-data-protection-extraction.md`, `story-8-3-platform-api-prerequisite-matrix.md`, and `../../../tests/test-summary.md` -- record current gate, identities, and missing receipts; retain blocked status.
- [ ] `references/Hexalith.EventStore/_bmad-output/implementation-artifacts/sprint-status.yaml` and `8-11-g5-evidence-and-approval-closure.md` -- verify owner closure, approvals, and consumed identity before production work; absence halts adoption.
- [ ] `tests/Hexalith.Parties.Security.Tests/CryptoKeyManagementCompatibilityHarnessTests.cs` -- after G5, run legacy, v1/v2, snapshot, AAD, key-state, and no-leak vectors through both providers.
- [ ] `src/Hexalith.Parties.Security/EventStorePartyPayloadProtectionAdapter.cs`, `src/Hexalith.Parties/Extensions/PartiesServiceCollectionExtensions.cs`, and `src/Hexalith.Parties/Domain/PartyDomainProcessor.cs` -- after G5 approval, add reversible selection and v2 mapping; retain local default until parity and preserve APIs.
- [ ] `tests/Hexalith.Parties.IntegrationTests/Security/EncryptionPipelineIntegrationTests.cs` and GDPR query/erasure tests -- prove persisted state, exports, records, certificates, and post-v2 switch-back.
- [ ] `_bmad-output/initiative-parties/tickets/epic-domain-focus-refactoring-and-platform-extraction-class-c/evidence/story-8-3-platform-api-prerequisite-matrix.md`, `../../../tests/test-summary.md`, and `sprint-status.yaml` -- record seven deletion proofs before removing MOVE files; retain KEEP files and adapter.

**Acceptance Criteria:**
- Given G5 lacks any required receipt, when Story 8.7 runs, then status remains blocked, local DI and rollback files remain, and no unrun parity test is credited.
- Given an approved shared provider, when both paths process mixed histories and GDPR workflows, then persisted state, typed outcomes, erasure evidence, and diagnostics match.
- Given persisted v2 writes, when selection switches to local and back, then v1/v2 remain readable without rewrite; any mismatch prevents adoption and deletion.

## Implementation Notes

## Spec Change Log

## Review Triage Log

## Verification

**Commands:**
- `git ls-tree HEAD references/Hexalith.EventStore references/Hexalith.Builds` plus clean checkout checks -- exact consumed source identities.
- Run the 32 G5 matrix commands and the focused `PlatformApiPrerequisitesTests.Matrix_ValidationEvidenceCommandsAreReproducible` direct xUnit v3 method -- structural gate receipt; report identity-guard failures separately.
- After G5 opens, build and directly run Security, Parties, and Integration test assemblies in Debug source mode -- real dual-provider and persisted GDPR parity with zero skipped proof rows.
- `bash scripts/check-no-warning-override.sh` and `git -c core.whitespace=cr-at-eol diff --check` -- no gate weakening or whitespace errors.

### spec-8-7-data-protection-extraction-6

[Original record](../../../archive-v6/build-records/spec-8-7-data-protection-extraction-6.md)

```yaml
title: '8.7 Data-protection extraction prerequisite revalidation'
type: 'refactor'
created: '2026-11-03'
status: 'blocked'
route: 'oneshot'
review_loop_iteration: 0
baseline_commit: 'fcf7cbc86076ce43f0982e4959da9691feaf2d3a'
story_key: '8-7-data-protection-extraction'
context:
  - '{project-root}/_bmad-output/implementation-artifacts/8-7-data-protection-extraction.md'
  - '{project-root}/_bmad-output/implementation-artifacts/story-8-3-platform-api-prerequisite-matrix.md'
```

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Story 8.7 must move generic payload protection to an approved shared provider while preserving Parties GDPR policy and compatibility. Its current G5 prerequisite remains `needs-additive-api`: EventStore 8.5 is in progress and 8.6–8.11 are backlog; a consumable runtime/backend, release enrollment, dual-provider parity, post-v2 rollback, named availability approval, and I2/I19a classification are absent.

**Approach:** Revalidate the prerequisite against current committed source and effective package identities, run the narrow structural evidence checks, and record the exact result in the story, G5 ledger, and test summary. Keep Story 8.7 blocked and retain all local implementation, DI, public APIs, dependencies, and rollback files. No production extraction or deletion begins without owner 8.11 closure and the existing adoption/deletion proofs. Record only checks actually run; source presence and package selection grant no G5 approval. This run's executable footprint is a reversible documentation update because the existing prerequisite forbids production work; it does not complete the extraction story.

</frozen-after-approval>

## Implementation Notes

- The original extraction goal remains blocked by its explicit G5 prerequisite. This run completes only prerequisite revalidation; it does not mark the story implemented or advance sprint status to in-progress/review/done. The earlier approved extraction specifications remain unchanged.
- Regenerated stale Epic 8 context, refreshed the story's current gate receipt, and appended a dated G5 ledger observation and test summary. No production, dependency, gitlink, API, DI, or rollback file changes.
- `../tests/story-8-7-g5-2026-11-03/audit.py` records all 32 passing structural commands, hashes for the 24 retained files, four local registrations, exact clean source identities, and package selectors in `audit.json`. I2/I19a remains pending.
- The pinned 4.41.1 tool prepared source mapping with advisories HXW009/HXW010/HXW011; the Debug test-project build then failed with 15 Tenants CS0234/CS0246 errors for missing EventStore checkpointed projection types. No fresh test assembly was produced or executed. Exact invocation and raw output are retained in the evidence directory. Static evidence grants no product, dual-provider, GDPR, rollback, KMS, or G5 approval credit.
- Source inspection still shows EventStore 8.5 in progress and 8.6–8.11 backlog, a non-packable core and Server no-op, absent AzureKeyVault project and engine catalog/release enrollment, and no 8.11 closure. These are missing owner deliverables, not an unresolved implementation preference. Halt extraction without asking to waive them.

- Independent Blind Hunter review returned nine findings. All were verified and patched; none deferred. Restored concrete context constraints, parsed the policy-hook decision cell, compared retained sources against the baseline, documented JSON capture, and retained the original source mapping with the full ten-dependency identity/cleanliness receipt. The strengthened audit passed again. The extraction remains blocked; no completion, review-state promotion, or commit was performed.

- 2026-11-03 — User approval (`approve`) accepts the reviewed prerequisite evidence update and its local commit. Story 8.7 remains blocked; owner G5 delivery, policy-hook classification, parity, and rollback requirements retain their existing gates.

## Review Triage Log

- R1 — medium, patched: regeneration removed the distinct cursor/key-ring consumption gate. Restored exact DataProtection ledger identity, cursor purpose/scope, persisted key rings, and rollback requirements; G5 remains separate.
- R2 — medium, patched: regeneration compressed G8 authentication acceptance into an ambiguous label. Restored authority, issuer, workload/EventStore audiences, HTTPS metadata, signing-key clearing, secret-free publication, granular registration/client coexistence, workload disposition and rollback criteria.
- R3 — medium, patched: approved routes alone do not restrict callers. Restored EventStore-only invocation and retained separately governed subscription ingress.
- R4 — medium, patched: generic own-data wording omitted the explicit defense-in-depth comparison. Restored `aggregateId == party_id` from architecture I6.
- R5 — medium, patched: generic restriction wording omitted an approved legal behavior. Restored consent edits allowed during restriction and rejected during erasure from I7; also retained honest freshness and open accessibility-deferral constraints.
- R6 — medium, patched: owner/date placeholders could satisfy a whole-row `Pending` search. The audit now parses and validates the decision column and records its actual text.
- R7 — low, patched: presence/hashes alone did not verify unchanged retention. The audit now compares all 24 retained sources plus the compatibility harness and DI source byte-for-byte against the exact recorded baseline before emitting success.
- R8 — low, patched: the documented invocation emitted stdout without reproducing the named file. The replay command now redirects to `audit.json`.
- R9 — medium, patched: the failed build's Tenants/Platform provenance was not retained. Added the original tool `source-mapping.json`, recorded its content and byte hashes, and verified all ten mapped root gitlinks/checkouts and cleanliness, including Tenants and Platform.

### spec-8-7-data-protection-extraction-7

[Original record](../../../archive-v6/build-records/spec-8-7-data-protection-extraction-7.md)

```yaml
title: '8.7 Data-protection extraction G5 revalidation'
type: 'refactor'
created: '2026-12-01'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
baseline_commit: '89323c5181fdd11fb1a490c22e4f492cc84bf501'
story_key: '8-7-data-protection-extraction'
context:
  - '{project-root}/_bmad-output/implementation-artifacts/epic-8-context.md'
  - '{project-root}/_bmad-output/implementation-artifacts/8-7-data-protection-extraction.md'
  - '{project-root}/_bmad-output/implementation-artifacts/story-8-3-platform-api-prerequisite-matrix.md'
```

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Parties still owns the working payload-protection engine. Story 8.7 cannot adopt a shared EventStore provider until G5 is `available` with an owner 8.11 closure packet. The last receipt (2026-11-27) used EventStore `5.6.0` / `5484fae6`; committed identities have since moved, so that receipt is stale.

**Approach:** Revalidate G5 against the current committed root gitlinks and effective package pins, including the now-diverged EventStore gitlink versus the `5.6.0` pin. Record only checks that actually run. Keep Story 8.7 `blocked` and retain local security, adapter, DI, public APIs, and rollback files. This run does not extract, switch providers, or complete the story.

</frozen-after-approval>

## Implementation Notes

- Frozen Intent requires Story 8.7 to stay `blocked`. Sprint-status was not moved to `in-progress` or `review`; `epic-8` stays `done`; the Epic 7 crypto-retention action stays `open`.
- Regenerated stale Epic 8 context because planning artifacts were newer than the 2026-11-03 cache.
- Recorded the 2026-12-01 G5 receipt at Parties `89323c5181fdd11fb1a490c22e4f492cc84bf501`. EventStore gitlink `40bd77cb897df63c0d5ef635d762162e9e20a941` (`v5.8.0-25-g40bd77cb8`) diverges from Release package `5.6.0`. G5 remains `needs-additive-api` on both identities.
- `../tests/story-8-7-g5-2026-12-01/audit.py` recorded 32/32 structural checks, all 24 retained security files plus harness and DI byte-identical to `869bd043`, four local DI markers, packable=false, Server no-op, Enabled=true admission unavailable, and EventStore 8.6–8.11 still incomplete.
- Release `Hexalith.Parties.Security.Tests` passed 334/334 on package `5.6.0`, including 19/19 compatibility-harness tests. Dual-provider, GDPR provider-parity, and post-v2 switch-back remain unrun.
- Updated the story current-gate receipt, Story 8.3 G5 ledger, DW-97 qualification, sprint-status comments, and test summary. No production, dependency, gitlink, API, DI, or rollback file changes.
- Blind Hunter review: patched the live G5 "most recent" pointer, YAML `last_updated`, G5 constraints restored into Epic 8 context, audit divergence/assertion logic, command-output capture, `git diff --check` trailing whitespace, and story File List/completion notes. Recorded that Debug `UseHexalithProjectReferences=true` still left `HexalithEventStoreFromSource` empty, so executable tests stay credited only to package `5.6.0`. Deferred the pre-existing net10.0 testing-guidance drift.

## Review Triage Log

- F1 medium, patched: G5 matrix row still named 2026-11-27 as most recent and attributed 334/334 to that date. Updated the live pointer and executable-test sentence to the 2026-12-01 receipt.
- F2 medium, patched: comment `# last_updated` moved but YAML `last_updated: 2026-11-21` remained. Set `last_updated: 2026-12-01`.
- F3 medium, patched: regenerated Epic 8 context dropped G5 versus cursor DataProtection, dual-provider/switch-back, seven proofs, and G8 ownership. Restored those constraints.
- F4 medium, patched: divergence compared the gitlink to the 2026-11-27 SHA. It now compares the live gitlink to tag `v{package}`.
- F5 medium, patched: retained-file and checkout cleanliness were recorded but not asserted. The audit now fails unless all 24 files match `869bd043` and every root gitlink checkout is clean.
- F6 medium, patched: executable tests covered only package `5.6.0`. Debug `UseHexalithProjectReferences=true` still left `HexalithEventStoreFromSource` empty; gitlink evidence stays the structural audit, not an EventStore-from-source test suite.
- F7 low, deferred: story Testing guidance still cites SDK `10.0.302` / `net10.0`. Pre-existing; appended to deferred-work.md.
- F8 medium, patched: captured msbuild, test, harness, warning-guard, and `git diff --check` outputs; stripped trailing whitespace that failed the whitespace check.
- F9 medium, patched: added 2026-12-01 debug/completion notes and File List entries for the spec, evidence directory, and deferred-work.md.
- F10 false: spec `in-progress` is the oneshot workflow state before finalize; it is now `done`.
- F11 false: `HexalithCatalogEventStoreVersion=$(HexalithEventStoreVersion)` expands to `5.6.0` under the same condition; other submodule gitlink/package splits are outside this G5 receipt.

### spec-8-7-data-protection-extraction-8

[Original record](../../../archive-v6/build-records/spec-8-7-data-protection-extraction-8.md)

```yaml
title: '8.7 G5 revalidation after EventStore origin/main'
type: 'refactor'
created: '2026-12-01'
status: 'done'
route: 'dispatch'
review_loop_iteration: 0
baseline_commit: 'b4e70e8103907af867eecbceba385030e798ba85'
story_key: '8-7-data-protection-extraction'
context:
  - '{project-root}/_bmad-output/implementation-artifacts/epic-8-context.md'
  - '{project-root}/_bmad-output/implementation-artifacts/8-7-data-protection-extraction.md'
  - '{project-root}/_bmad-output/implementation-artifacts/story-8-3-platform-api-prerequisite-matrix.md'
```

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Parties still owns the working payload-protection engine. Story 8.7 cannot adopt EventStore until G5 is `available` with an owner 8.11 closure packet. The 2026-12-01 receipt used EventStore gitlink `40bd77cb`; `origin/main` has since moved to `72f56708a3e5697456453e0a2a8324e30b0cdbb2` (`v5.8.0-29-g72f56708a`).

**Approach:** Fast-forward only the Parties EventStore gitlink and clean checkout to that SHA. Keep `HexalithEventStoreVersion=5.6.0`. Re-run the G5 structural audit against the new checkout and Release `Hexalith.Parties.Security.Tests` on package `5.6.0`. Keep Story 8.7 `blocked` unless this run finds an owner 8.11 closure packet. Do not extract, switch providers, or change Parties production, DI, public APIs, or rollback files.

## Boundaries & Constraints

**Always:** Update EventStore by checking out the exact SHA in `references/Hexalith.EventStore` (root submodule only; no `--remote`, no nested init). Gate adoption on G5 `available`, EventStore 8.11 closure, named owner/security approval, exact identity, I2/I19a classification, and runtime/backend/release enrollment. Keep all 18 MOVE files, 5 KEEP files, `EventStorePartyPayloadProtectionAdapter`, local DI, and the compatibility harness. Credit executable tests only to package `5.6.0` unless `HexalithEventStoreFromSource` actually binds the gitlink. Treat cursor `AddEventStoreDataProtection` as a separate EventStore gate. Production KMS remains a separate release gate. DW-97 and the Epic 7 crypto-retention action stay `open` unless their exit proofs are met. `epic-8` stays `done`.

**Never:** Bump `HexalithEventStoreVersion` or other package pins. Change Builds, Platform, or any non-EventStore gitlink. Edit Parties production, DI, or public APIs. Delete local rollback. Use `git submodule update --remote` or recursive submodule init. Mistake the internal non-packable core, AzureKeyVault project, policy-hook types, or cursor Data Protection for a consumable provider. Credit dual-provider, GDPR provider-parity, post-v2 switch-back, or Debug-from-source tests that did not bind the gitlink. Touch Stories 8.8 or 8.9. Resume stale `spec-8-7-data-protection-extraction-5.md`.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| EventStore gitlink update | Current gitlink `40bd77cb`; origin/main `72f56708a` | Parties gitlink and clean checkout equal `72f56708a3e5697456453e0a2a8324e30b0cdbb2`; no nested submodules | Fetch or checkout failure halts before evidence or docs edits |
| Closed G5 on new SHA | G5 still `needs-additive-api`; EventStore 8.8–8.11 backlog; no 8.11 packet | Story 8.7 stays `blocked`; local DI and 24 security files intact | Name missing receipts; credit no unrun parity test |
| Release tests on kept pin | `HexalithEventStoreVersion=5.6.0`; source selectors empty | 334/334 credited only to package `5.6.0` | Do not credit those tests to gitlink `72f56708a` |
| Structural audit on new checkout | Audit against `references/Hexalith.EventStore` at `72f56708a` | 32/32 G5 commands plus retained-file and clean-gitlink assertions | Any identity or retained-file mismatch fails the audit |

</frozen-after-approval>

## Code Map

- `references/Hexalith.EventStore` -- current gitlink `40bd77cb897df63c0d5ef635d762162e9e20a941`; target origin/main `72f56708a3e5697456453e0a2a8324e30b0cdbb2` (`v5.8.0-29-g72f56708a`; four commits past the receipt, query docs and build sync).
- `_bmad-output/initiative-parties/tickets/epic-domain-focus-refactoring-and-platform-extraction-class-c/evidence/story-8-3-platform-api-prerequisite-matrix.md:1881` -- G5 row `needs-additive-api`; most recent receipt 2026-12-01 at `:1940`.
- `_bmad-output/initiative-parties/tickets/epic-domain-focus-refactoring-and-platform-extraction-class-c/tests/story-8-7-g5-2026-12-01/` -- last receipt at Parties `89323c51`; reuse `audit.py` into a new HEAD-stamped evidence dir.
- `references/Hexalith.EventStore/_bmad-output/implementation-artifacts/sprint-status.yaml:306` -- on origin/main still `8-6`/`8-7` `in-progress`, `8-8`–`8-11` `backlog`; no `8-11-g5-evidence-and-approval-closure.md`.
- `references/Hexalith.EventStore/src/Hexalith.EventStore.PayloadProtection/Hexalith.EventStore.PayloadProtection.csproj:5` -- still `IsPackable=false` on origin/main; AzureKeyVault likewise; absent from `tools/release-packages.json`.
- `references/Hexalith.EventStore/src/Hexalith.EventStore.Server/Configuration/ServiceCollectionExtensions.cs:160` -- Server still defaults to `NoOpEventPayloadProtectionService` on origin/main.
- `references/Hexalith.EventStore/src/Hexalith.EventStore.PayloadProtection/PayloadProtectionServiceCollectionExtensions.cs:23` -- `Enabled == true` still throws admission unavailable on origin/main.
- `Directory.Packages.props:23` -- keep `HexalithEventStoreVersion=5.6.0`; tag `v5.6.0`=`295b5a6b`; latest EventStore tag remains `v5.8.0`; Builds default catalog is `5.8.0` and is not adopted here.
- `src/Hexalith.Parties/Extensions/PartiesServiceCollectionExtensions.cs:161` -- local default `LocalDevKeyStorageBackend`; adapter `:211`–`:213`; `PartyKeyRetryActor` `:345`.
- `src/Hexalith.Parties.Security/` -- 18 MOVE + 5 KEEP + adapter; retain byte-identity vs `869bd043`.

## Tasks & Acceptance

**Execution:**
- [x] `references/Hexalith.EventStore` -- fetch origin without nested init; checkout `72f56708a3e5697456453e0a2a8324e30b0cdbb2` so the Parties gitlink and clean checkout match; do not commit unless asked.
- [x] `_bmad-output/initiative-parties/tickets/epic-domain-focus-refactoring-and-platform-extraction-class-c/tests/story-8-7-g5-2026-12-01-72f56708/` -- copy and adapt `audit.py` to the new SHA, package `5.6.0`, and retained-file baseline `869bd043`; run it and capture outputs.
- [x] `tests/Hexalith.Parties.Security.Tests` -- Release 334/334 plus 19/19 harness on package `5.6.0`; record Debug `HexalithEventStoreFromSource` if empty and do not credit the gitlink.
- [x] `_bmad-output/initiative-parties/archive-v6/build-records/8-7-data-protection-extraction.md`, `story-8-3-platform-api-prerequisite-matrix.md`, `deferred-work.md` (DW-97), `sprint-status.yaml`, and `../../../tests/test-summary.md` -- dated receipt at the new gitlink; keep Story 8.7 `blocked` unless an 8.11 closure packet is present; do not move `epic-8`.
- [x] `src/Hexalith.Parties.Security/` and `PartiesServiceCollectionExtensions.cs` -- retain all 24 governed files and local DI; no production edits.

**Acceptance Criteria:**
- Given EventStore origin/main is `72f56708a3e5697456453e0a2a8324e30b0cdbb2`, when this run updates the submodule, then the Parties gitlink and clean checkout equal that SHA and no nested EventStore submodule is initialized.
- Given G5 remains `needs-additive-api` on that SHA, when this run finishes, then Story 8.7 is still `blocked`, local rollback files and DI remain, `HexalithEventStoreVersion` is still `5.6.0`, and no unrun dual-provider, GDPR, or post-v2 test is credited.
- Given Release tests pass on package `5.6.0`, when source selectors are empty, then those tests are credited only to `5.6.0` and the gitlink is covered by the structural audit.

## Implementation Notes

- Fast-forwarded `references/Hexalith.EventStore` to `72f56708a3e5697456453e0a2a8324e30b0cdbb2` (`v5.8.0-29-g72f56708a`, clean checkout, zero nested submodules initialized) and staged the root gitlink in the Parties index without committing (`git ls-files -s references/Hexalith.EventStore` reports `160000 72f56708a3e5697456453e0a2a8324e30b0cdbb2`; `git ls-tree HEAD` remains `40bd77cb` until committed).
- Adapted `_bmad-output/initiative-parties/tickets/epic-domain-focus-refactoring-and-platform-extraction-class-c/tests/story-8-7-g5-2026-12-01-72f56708/audit.py` to assert the target EventStore SHA, zero nested submodules, kept `HexalithEventStoreVersion=5.6.0` (while reading Builds' top-level default catalog `5.8.0` accurately instead of its Projects-CI `<When>` block), all 32/32 G5 structural checks, and byte-identity of all 24 governed local security files plus harness and DI against `869bd043`.
- Ran Release `Hexalith.Parties.Security.Tests` (334/334 passed) and direct xUnit v3 `CryptoKeyManagementCompatibilityHarnessTests` (19/19 passed), strictly credited to package `5.6.0`; both Release and Debug (`UseHexalithProjectReferences=true`, `UseNuGetDeps=false`) MSBuild evaluations keep `HexalithEventStoreFromSource` empty, so no executable test is credited to gitlink `72f56708a`.
- Updated the dated closed-gate receipts in `8-7-data-protection-extraction.md`, `story-8-3-platform-api-prerequisite-matrix.md`, `deferred-work.md` (DW-97), `sprint-status.yaml`, `../../../tests/test-summary.md`, and `../tests/story-8-7-g5-2026-12-01-72f56708/README.md`. Kept G5 `needs-additive-api`, Story 8.7 `blocked`, DW-97 and Epic 7 crypto-retention action `open`, `epic-8` `done`, and zero edits to production code, DI, public APIs, package pins, or non-EventStore gitlinks.

## Spec Change Log

## Review Triage Log

| ID | Layer | Location | Verdict | Route | Evidence |
| --- | --- | --- | --- | --- | --- |
| EC-1 | edge-case-hunter | `tests/story-8-7-g5-2026-12-01-72f56708/audit.py:20-21` | `medium` | `patch` | Verified: `git()` calls `.strip()`, turning first-line `" M ..."` into `"M ..."` in `audit.json:8` and misrepresenting an unstaged edit as staged. |
| EC-2 | edge-case-hunter | `tests/story-8-7-g5-2026-12-01-72f56708/audit.py:143-167` | `low` | `patch` | Verified: `audit.py` records `root_gitlink` and `committed_gitlink` for all 11 submodules but never asserts non-EventStore gitlinks remain unchanged. |
| EC-3 | edge-case-hunter | `tests/story-8-7-g5-2026-12-01-72f56708/audit.py:112-113` | `low` | `reject` | Both EventStore csprojs contain a single `<IsPackable>false</IsPackable>` (missing element fails loudly with `AttributeError`); unlikely in everyday use and fix guards undemonstrated multi-group override. |
| EC-4 | edge-case-hunter | `tests/story-8-7-g5-2026-12-01-72f56708/audit.py:193-206` | `low` | `patch` | Verified: `package_pins` and `module_cli` are collected into `audit.json` without asserting the non-EventStore cohort pins or `hexalith.builds.module.cli` `6.9.1` (`rollForward: false`). |
| EC-5 | edge-case-hunter | `tests/story-8-7-g5-2026-12-01-72f56708/audit.py:136-137` | `low` | `patch` | Verified: unanchored `f"{key}: {expected}" in owner_sprint` could match a YAML comment if an active status changes; direct anchored regex fix. |
| EC-6 | edge-case-hunter | `tests/story-8-7-g5-2026-12-01-72f56708/audit.py:209-211` | `low` | `patch` | Verified: Parties `sprint-status.yaml` is heavily commented and unanchored substring checks could match comment lines; direct anchored regex fix. |
| EC-7 | edge-case-hunter | `tests/story-8-7-g5-2026-12-01-72f56708/audit.py:146-151` | `low` | `reject` | No merge conflict stages or regular tracked dirs exist under `references/`; unlikely in everyday use and fix adds guards for undemonstrated state. |
| EC-8 | edge-case-hunter | `tests/story-8-7-g5-2026-12-01-72f56708/audit.py:94-101` | `low` | `patch` | Verified: `subprocess.check_output` omits `stderr=subprocess.PIPE`, making `error.stderr` always `None` in the `except` handler; trivial 1-arg fix. |
| EC-9 | edge-case-hunter | `tests/story-8-7-g5-2026-12-01-72f56708/audit.py:75-76` | `low` | `reject` | Story 8.7 inventory lists 24 distinct file paths; duplicate-entry collision is unlikely in everyday use and guards undemonstrated state. |
| EC-10 | edge-case-hunter | `tests/story-8-7-g5-2026-12-01-72f56708/audit.py:175-180` | `false` | `reject` | `references/Hexalith.EventStore/references` exists at `72f56708a`, and loudly failing with `FileNotFoundError` on a missing directory is not a defect. |
| EC-11 | edge-case-hunter | `tests/story-8-7-g5-2026-12-01-72f56708/audit.py:219-227` | `low` | `reject` | No local branch in `references/Hexalith.EventStore` collides with tag `5.6.0`/`v5.6.0`; unlikely in everyday use and guards undemonstrated state. |
| EC-12 | edge-case-hunter | `tests/story-8-7-g5-2026-12-01-72f56708/audit.py:36-46` | `false` | `reject` | Verified `references/Hexalith.Builds/Props/Directory.Packages.props`: no conditional top-level `<PropertyGroup>` exists (only inside `<Choose><When>`) and `HexalithEventStoreVersion` is `5.8.0`. |
| VG-1 | verification-gap | `.gitlink-signoff.tsv` / `references/Hexalith.EventStore` | `medium` | `defer` | Verified: `.github/workflows/rc-gate.yml` runs `--push-range` on push to `main` and rejects `72f56708a` absent an owner-ratified `validated-advance` line in `.gitlink-signoff.tsv`. Local `--worktree` passes and frozen intent excludes commit/push; owner sign-off cannot be self-forged, so deferred before commit/push. |
| BH-1 | blind-hunter | `.gitlink-signoff.tsv` / `references/Hexalith.EventStore` | `medium` | `defer` | Same root cause as VG-1: committing/pushing `72f56708a` to `main` requires an owner-ratified `.gitlink-signoff.tsv` entry; deferred as out of scope of uncommitted revalidation intent and documented in receipt. |
| BH-2 | blind-hunter | `tests/story-8-7-g5-2026-12-01-72f56708/audit.py:20-21` | `medium` | `patch` | Same root cause as EC-1: `git()` `.strip()` corrupts leading space in `git status --porcelain` inside `audit.json`. |
| BH-3 | blind-hunter | `spec-8-7-data-protection-extraction-8.md:82` | `low` | `reject` | `git ls-tree HEAD` reads HEAD rather than the staged index, but the fix is solely to edit this build's spec (rejected per review rules). |
| BH-4 | blind-hunter | `8-7-data-protection-extraction.md` (`Dev Agent Record`) | `medium` | `patch` | Verified: `Debug Log References`, `Completion Notes List`, and `File List` still end at the earlier `89323c51`/`40bd77cb` revalidation and omit this run's spec, evidence directory, and staged EventStore gitlink. |
| BH-5 | blind-hunter | `8-7-data-protection-extraction.md:29` & `story-8-3-platform-api-prerequisite-matrix.md:110` | `medium` | `patch` | Verified: prose claims byte-identity for all 17 test classes in `tests/Hexalith.Parties.Security.Tests/`, whereas `audit.py` only hashes `CryptoKeyManagementCompatibilityHarnessTests.cs` against `869bd043`. Narrow prose to match verified evidence. |
| BH-6 | blind-hunter | `../tests/story-8-7-g5-2026-12-01-72f56708/audit.py` | `low` | `patch` | Verified (overlaps EC-2/EC-4/EC-5/EC-6): add direct assertions for unchanged non-EventStore gitlinks, all cohort/CLI pins, EventStore `8-12: done`, DW-97 & Epic 7 retention `open`, anchored YAML checks, and clean `src/`/`Directory.Packages.props`/`.config/dotnet-tools.json`. |
| BH-7 | blind-hunter | `../tests/story-8-7-g5-2026-12-01-72f56708/msbuild-release.properties.json` | `medium` | `patch` | Verified: receipts report `HexalithCatalogEventStoreVersion=5.6.0` and all cohort pins as verified, but `audit.json` stores unevaluated `$(HexalithEventStoreVersion)` and `msbuild-release.properties.json` queried only 4 properties; re-capture all 8 properties via `dotnet msbuild`. |
| BH-8 | blind-hunter | `../tests/story-8-7-g5-2026-12-01-72f56708/harness-tests-release.txt` | `medium` | `patch` | Verified: contains raw `\x1b[37m`/`\x1b[0m` ANSI escapes and lacks a trailing newline (violating `.editorconfig` `insert_final_newline = true`); re-capture cleanly with `-nocolor` and trailing newline. |
| BH-9 | blind-hunter | `../tests/story-8-7-g5-2026-12-01-72f56708/README.md` & `git-diff-check.txt` | `low` | `patch` | Verified: `README.md` omits `git add references/Hexalith.EventStore`, `--cached --check`, and `bash` fence tag, and `git-diff-check.txt` is a hand-written summary rather than captured output (spec-edit portion rejected per review rules). |
| BH-10 | blind-hunter | `tests/story-8-7-g5-2026-12-01-72f56708/audit.py:266` | `medium` | `patch` | Verified: re-running `audit.py` unconditionally overwrites `audit.json` in place, dirtying committed evidence; make writing opt-in via `--write` so bare runs reproduce checks read-only. |
| BH-11 | blind-hunter | `tests/story-8-7-g5-2026-12-01-72f56708/audit.py:143-147` | `low` | `patch` | Verified: root submodule discovery scans `references/` and skips missing dirs silently instead of reading root `.gitmodules`; switch root submodule discovery to `git config -f .gitmodules`. |
| BH-12 | blind-hunter | `tests/story-8-7-g5-2026-12-01-72f56708/*`, `test-summary.md`, `8-7-data-protection-extraction.md` | `low` | `patch` | Verified: `.editorconfig` sets `end_of_line = crlf` and prior `story-8-7-g5-2026-12-01/` is CRLF, whereas new evidence files and inserted lines in `test-summary.md` and `8-7-data-protection-extraction.md` used LF; normalize touched sections and new files to CRLF. |

## Design Notes

Fetched EventStore origin on 2026-12-01: `40bd77cb`..`72f56708a` is four commits (`fix(queries)` already at HEAD, then two `build: sync` commits, CiCd pointer sync, and `docs(queries)` story 2.18 review). Origin/main still has no 8.11 packet, still `IsPackable=false`, still Server no-op, still `Enabled==true` admission unavailable. The gitlink update is for a current G5 receipt, not adoption. Parties keeps its signed `5.6.0` pin; Builds catalog `5.8.0` is observed, not adopted.

## Verification

**Commands:**
- `git -C references/Hexalith.EventStore fetch origin --tags --prune && git -C references/Hexalith.EventStore checkout 72f56708a3e5697456453e0a2a8324e30b0cdbb2` -- checkout equals target; `git status --porcelain` in EventStore empty; no nested submodule dirs initialized.
- `git ls-tree HEAD references/Hexalith.EventStore` after the index records the pointer -- `160000 commit 72f56708a3e5697456453e0a2a8324e30b0cdbb2`.
- `python3 _bmad-output/initiative-parties/tickets/epic-domain-focus-refactoring-and-platform-extraction-class-c/tests/story-8-7-g5-2026-12-01-72f56708/audit.py` -- exit 0; 32/32 structural; retained files match `869bd043`; gitlinks clean.
- `dotnet test tests/Hexalith.Parties.Security.Tests/Hexalith.Parties.Security.Tests.csproj --configuration Release -p:MinVerVersionOverride=1.0.0` -- 334 passed; harness 19/19; EventStore version `5.6.0`.
- `bash scripts/check-no-warning-override.sh && git -c core.whitespace=blank-at-eol,blank-at-eof,space-before-tab,cr-at-eol diff --check` -- expected after docs and gitlink staging.

### spec-8-7-data-protection-extraction

[Original record](../../../archive-v6/build-records/spec-8-7-data-protection-extraction.md)

```yaml
title: '8.7 Shared payload-protection adoption and parity'
type: 'refactor'
created: '2026-08-22'
status: 'blocked'
baseline_commit: '3d3abef4279e41cf0025870152e3fc597e26f872'
review_loop_iteration: 0
context:
  - '{project-root}/_bmad-output/implementation-artifacts/story-8-3-platform-api-prerequisite-matrix.md'
  - '{project-root}/references/Hexalith.EventStore/_bmad-output/implementation-artifacts/spec-shared-payload-protection-engine.md'
```

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Parties owns the working payload engine; EventStore supplies only contracts and a no-op. An unproven replacement risks unreadable histories, wrong erasure outcomes, and failed rollback.

**Approach:** After EventStore closes G5, adopt its provider behind reversible DI and prove parity across real Parties workflows and post-v2 switch-back. Retain the local engine and public APIs; delete them only in the deferred cleanup.

## Boundaries & Constraints

**Always:** Gate entry on G5 `available`, the EventStore 8.11 closure, approvals, and exact package/source identities. The current source is `c21bd749154d701c3b7d68e40d1008d3475e35c4`; the package graph uses `3.95.0`. Preserve plaintext/v1/v2 reads, typed outcomes, tenant isolation, key zeroing, no-leak diagnostics, GDPR semantics, erasure evidence, and default-on crypto-shredding.

**Ask First:** Any EventStore contract or dependency identity change; any breaking change to published Parties security APIs; any change to `IErasureVerificationService`, certificates/reports, persisted formats/names, or approved G5 evidence.

**Never:** Change production code while G5 is closed. Do not mistake `AddEventStoreDataProtection` or the no-op service for the shared engine, weaken provenance tests, log PII/key/payload material, disable crypto-shredding, delete the local path, or absorb Stories 8.8/8.9.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|---------------|----------------------------|----------------|
| Closed gate | Missing package, closure, approval, identity, or parity receipt | Halt `blocked` without production/dependency changes | Name every missing receipt |
| Mixed history | Plaintext, v1, and v2 events/snapshots | Both providers reconstruct identical domain state | Malformed/mismatched metadata yields typed unreadable outcomes |
| Rollback | Persisted v2 data followed by local selection | Local path reads v1/v2; forward selection succeeds again | Any mismatch blocks adoption |

</frozen-after-approval>

## Code Map

- `_bmad-output/initiative-parties/tickets/epic-domain-focus-refactoring-and-platform-extraction-class-c/evidence/story-8-3-platform-api-prerequisite-matrix.md:97` -- G5 is `needs-additive-api`; its source receipt trails the live gitlink.
- `references/Hexalith.EventStore/src/Hexalith.EventStore.Contracts/Security/IEventPayloadProtectionService.cs:10` -- provider-neutral event/snapshot and typed-outcome seam.
- `src/Hexalith.Parties/Extensions/PartiesServiceCollectionExtensions.cs:130` -- reversible provider-selection boundary; currently local-only.
- `src/Hexalith.Parties.Security/EventStorePartyPayloadProtectionAdapter.cs:15` and `src/Hexalith.Parties/Domain/PartyDomainProcessor.cs:569` -- adapter and direct coupling to neutralize without deleting.
- `tests/Hexalith.Parties.Security.Tests/CryptoKeyManagementCompatibilityHarnessTests.cs:24` -- 19-case local baseline; `CreateHarness` at line 699 needs dual-provider parameterization.
- `tests/Hexalith.Parties.Tests/FitnessTests/PlatformApiPrerequisitesTests.cs:29` -- immutable identity and retention guard.

## Tasks & Acceptance

**Execution:**
- [x] `_bmad-output/initiative-parties/tickets/epic-domain-focus-refactoring-and-platform-extraction-class-c/evidence/story-8-3-platform-api-prerequisite-matrix.md` and `references/Hexalith.EventStore/_bmad-output/implementation-artifacts/8-11-g5-evidence-and-approval-closure.md` -- verify exact identities, approvals, API inventory, backend, and `available`; otherwise halt. Halted `blocked` 2026-09-07: G5 is `needs-additive-api`; named missing receipts are in the Spec Change Log. No production or dependency changes.
- [ ] `tests/Hexalith.Parties.Security.Tests/CryptoKeyManagementCompatibilityHarnessTests.cs` -- run local/shared vectors for v1/v2, AAD mutation/transplant, typed failures, tenant isolation, persisted restart state, and no-leak telemetry.
- [ ] `src/Hexalith.Parties/Extensions/PartiesServiceCollectionExtensions.cs`, `src/Hexalith.Parties.Security/EventStorePartyPayloadProtectionAdapter.cs`, and `src/Hexalith.Parties/Domain/PartyDomainProcessor.cs` -- add reversible selection and neutralize local coupling while retaining v2-capable rollback and public APIs.
- [ ] `tests/Hexalith.Parties.Tests/Gateway/PartySdkQueryHandlerTests.cs`, `tests/Hexalith.Parties.Security.Tests/ErasureVerificationServiceTests.cs`, and `tests/Hexalith.Parties.IntegrationTests/Security/EncryptionPipelineIntegrationTests.cs` -- prove real GDPR, erasure, rotation/retry, persisted state, and backward/forward switches.
- [ ] `_bmad-output/initiative-parties/tickets/epic-domain-focus-refactoring-and-platform-extraction-class-c/evidence/story-8-3-platform-api-prerequisite-matrix.md`, `_bmad-output/initiative-parties/archive-v6/sprint-status.yaml`, and `_bmad-output/initiative-parties/tests/test-summary.md` -- record identities, totals, rollback proof, retained surfaces, and open KMS gates without crediting skips. Closed-gate identities and missing receipts are recorded; dual-provider totals and post-v2 rollback proof remain unrun.

**Acceptance Criteria:**
- Given the current checkout lacks the G5 runtime packages and 8.11 closure, when execution begins, then it halts `blocked` with no production or dependency changes.
- Given approved G5 artifacts and matching identities, when mixed histories and failures run through both providers, then state, outcomes, GDPR reads, erasure evidence, and no-leak behavior are equivalent.
- Given persisted v2 writes, when selection switches backward and forward, then v1/v2 remain readable without migration and any failure blocks adoption.
- Given every adoption gate is green, when the shared provider is selected, then the local v2-capable rollback path and published Parties security APIs remain intact for the deferred cleanup.

## Spec Change Log

- 2026-10-08 retry at Parties `9e74c2b66ea0e201c6a4f9200e875627fed3b541`: Revalidated the closed gate against matching clean EventStore `8dd7dc2ecdb2c06ecb900676042aa42b66619ee0` (`v3.117.1-7-g8dd7dc2e`) and Builds `a283481c69393dcba911db6a0edcb152167238cc` (`v4.30.1-3-ga283481`), with both package selectors still `3.117.1`. All 32 recorded G5 static checks and retained-file/DI checks passed. New owner 8.3 postreview core evidence grants no provider, package, successor, or G5 approval; 8.3 remains in-progress and 8.4-8.11 backlog. Consumable runtime/backend/release delivery, dual-provider GDPR parity, post-v2 rollback, owner 8.11 closure, and I2/I19a classification approval remain missing. Story 8.7 stays blocked. Production, dependencies, frozen intent/original baseline, matrix approvals, and sprint status are preserved. Exact commands/results are in `../../../tests/test-summary.md`, section "Story 8.7 G5 retry at 9e74c2b6"; product suites were not run or credited.

- 2026-10-08: Closed-gate audit at Parties `998c0b649d7bbf01e0fed4cc79924662dd16cc91`. EventStore root gitlink/clean checkout `9542d3c9f48bf9ce1c57f2ef68904703eaba56cc` (`v3.117.1-5-g9542d3c9`); Builds root gitlink/clean checkout `6f07763bd955d22ace0123798add528dc933bf51` (`v4.30.0-13-g6f07763`); both catalogs select package `3.117.1`. Observations grant no G5 approval or new adoption. Owner 8.2 remains done, 8.3 in-progress, 8.4-8.11 backlog. Public hooks/internal non-packable v2 core are partial delivery; compatibility/lifecycle/persistence/backend/runtime/release delivery, dual-provider GDPR parity, post-v2 rollback, owner 8.11 closure, and I2/I19a classification approval remain missing. All 32 G5 static checks and retained-file/DI checks passed. Story 8.7 stays blocked. No production, dependency, submodule, frozen-block, original-baseline, or approval-table change; no product-test credit. Reconcile the frozen historical identity with an approved G5 identity before activation.

- 2026-10-05: Closed-gate audit at Parties `b3794a4dcbe2fff3e9ea5c420a3c4695e2d1a8ca`. EventStore root gitlink/clean checkout `865cd9e49273dffbb1cdae85efeaf1aac322e09e` (`v3.113.0`); observed Builds gitlink/clean checkout `90f3836dd7482db35c2c187a50999b99215919b0` (`v4.29.1-21-g90f3836`); both catalog and Parties pin select `3.113.0`. The existing I20 EventStore identity selection is not G5 approval; the later Builds observation is not a new approval. Owner 8.2 remains done, 8.3 in-progress, 8.4-8.11 backlog. Public policy/erasure contracts and internal non-packable v2 core exist; compatibility/lifecycle/backend/runtime/release delivery, dual-provider GDPR parity, post-v2 rollback, 8.11 availability closure, and I2/I19a policy-hook classification approval remain missing. All 32 recorded G5 checks and retained-file/DI checks passed. Story 8.7 stays blocked; no production, dependency, submodule, frozen-block, or original-baseline change; no product-test credit. Activation must reconcile the frozen historical identity with the eventual approved G5 identity.

- 2026-10-03: Revalidated the closed gate at Parties `06714c166c090200ac87373b11d8243aa11b2126`. EventStore gitlink/clean checkout `2c58ffda41759e895ace4b9625c9bd931a217672` (`v3.111.0`); Builds gitlink/checkout `688eec9a4333245cc0ff7772115c769094471863` selects packages `3.110.0`. Observed identities differ from the frozen `c21bd749154d701c3b7d68e40d1008d3475e35c4` / `3.95.0`; no new identity is adopted. Public `IPersonalDataPolicy` and `IErasureStateProvider`, plus an internal `pdenc-v2` core project (`IsPackable=false`), now exist. EventStore 8.2 is done and 8.3 in-progress; 8.4-8.11 remain backlog. The AzureKeyVault project, package catalog/release enrollment, consumable runtime provider, dual-provider parity, post-v2 rollback, named G5 availability approval, and 8.11 closure remain missing. G5 stays `needs-additive-api`; this spec and Story 8.7 stay `blocked`. Parties 8.6 is done. Static inventory passed; all 24 MOVE/KEEP/adapter files and local DI remain. No production/dependency changes; no product tests run or credited. The frozen block and original baseline remain unchanged.

- 2026-09-07: Closed-gate halt. Live EventStore gitlink and checkout `d45206f7cbd80a112519c1d4687d7279a745f0c5` (`v3.103.0-2-gd45206f7`); package graph `3.103.0`. Spec frozen identity `c21bd749154d701c3b7d68e40d1008d3475e35c4` / `3.95.0` does not match live checkout; Ask First forbids adopting a new identity. G5 remains `needs-additive-api`. Missing receipts: EventStore `8-11-g5-evidence-and-approval-closure.md`; `Hexalith.EventStore.PayloadProtection` and `Hexalith.EventStore.PayloadProtection.AzureKeyVault` source projects and catalog package versions; runtime `pdenc-v2`, `IPersonalDataPolicy`, and `IErasureStateProvider`; EventStore Stories 8.2-8.11 remaining backlog; named G5 `available` approvals; dual-provider parity; post-v2 rollback; production KMS. `AddEventStoreDataProtection` and `NoOpEventPayloadProtectionService` are not the shared engine. No production, DI, or dependency changes. Local engine, adapter, DI, MOVE/KEEP files, and public APIs retained.

## Verification

**Commands:**
- `git ls-tree HEAD references/Hexalith.EventStore && git -C references/Hexalith.EventStore rev-parse HEAD` -- expected: identical source identity recorded in the matrix.
- `dotnet build tests/Hexalith.Parties.Security.Tests/Hexalith.Parties.Security.Tests.csproj -c Debug -p:UseHexalithProjectReferences=true -p:HexalithEventStoreFromSource=true && ./tests/Hexalith.Parties.Security.Tests/bin/Debug/net10.0/Hexalith.Parties.Security.Tests -class Hexalith.Parties.Security.Tests.CryptoKeyManagementCompatibilityHarnessTests` -- expected: dual-provider tests pass without skips.
- `dotnet build src/Hexalith.Parties.Security/Hexalith.Parties.Security.csproj -c Release -p:UseHexalithProjectReferences=false -p:HexalithEventStoreFromSource=false -m:1 && pwsh scripts/test.ps1 -Lane unit && pwsh scripts/test.ps1 -Lane topology && bash scripts/check-no-warning-override.sh && git diff --check` -- expected: available gates pass; a production-KMS gap remains blocking.

## v7 requirement trace

- [R7](../epic-domain-focus-refactoring-and-platform-extraction-class-c.md#requirements) — migrated coverage; the preceding acceptance and evidence records retain their original scope.

## Method v7 requirement trace

[Epic 8 requirement R16](../epic-domain-focus-refactoring-and-platform-extraction-class-c.md#requirements) preserves the existing acceptance evidence and gates in [DW-97](../../../deferred-work.md#dw-97-complete-story-87-data-protection-extraction). This reference does not change the story or deferral status.
