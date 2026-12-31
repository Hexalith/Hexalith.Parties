---
title: "Protected current Human bindings in development"
ticket: 11
status: done
interactive: false
review: high
baseline_revision: "0aaa4fedc6d2461cfddce46268026ebc9b636679"
---

# Story 11 verification · 2026-12-31

[Delivery decision](story-maintain-current-human-bindings.md#delivery-decision) · [Protection cases](../../docs/decisions/protected-current-human-bindings.md#confirmation) · [Revocation cases](../../docs/decisions/disabled-actor-revocation.md#confirmation)

**Development only.** One sealed v1 event on the existing Party stream records one transition. The client verifies an actor-free outcome. A signed lookup can recover that outcome but cannot append. The ordinary gateway refuses the current policy and purpose. Production issuance and writes stay off.

## Inputs and sequence

| Owner | Source used, plus working changes | Builds |
| --- | --- | --- |
| Parties | `0aaa4fedc6d2461cfddce46268026ebc9b636679` | `2d3665a65ca6647b57537dffa4351f0e4e8e659d` |
| EventStore | `3cd588b5b4addd77ccf483788f9022d4988d38c5` | `1d72b6423af72badf922eec5fa673f1051e550dd` |
| Tenants | `504636632a8ceba53282adb728dddbbce5a241d4` | `1d72b6423af72badf922eec5fa673f1051e550dd` |
| Platform | Started at `1f67b050a759b5e7cd5ed77d6f5eafed9e348231`. A concurrent merge (#106) included the three gateway source files at `39bd15134c42c078ceacfea55f05c0286c969fee`. Tested that revision plus review fixes. | `2d3665a65ca6647b57537dffa4351f0e4e8e659d` |

Parties already had staged pointers for Builds above, EventStore `23bcf15b2730e408a3cf2667663bda2960015d31`, Tenants `25ce2e279a43bf75eb91c96e2839f6a76c1689f1`, Platform `592e70840650d414b6b66695541323cc460deeaf` and Memories `29f3715e0b50226860aee9042cc6d94f31338575`. None moved for this work. No commits, staging, publishing, live run or installed rollout by this task.

Working-file SHA-256 fingerprints cover changed and new files under `src`, `tests`, `scripts` and `docs` against those starting revisions. Include Platform’s three merged identity files. For each owner hash the UTF-8 lines `<lowercase SHA-256 of raw bytes>  <owner-relative path>\n` in path order, with two spaces before the path.

| Owner | Files | SHA-256 |
| --- | ---: | --- |
| Parties | 34 | `6797aa26d7afefbfeac71e1274271fa4c961492177a29c124c49369edb403ffa` |
| EventStore | 5 | `05340635e120fd36c2212daa33fdda566a53f42eb269d7f9464f151030f0b1de` |
| Tenants | 5 | `0cd745022f8769990214fda1c8772cc1599602ec1c1bbf13b7efbc374e6f0d70` |
| Platform | 4 | `c225151e7d8ba4cdbc311813e0efe9557cff89496cc467ef2420c76c85dfa7bc` |

The first two-tenant persistence test failed on a missing first receipt with neither history service. The other 15 Story 10 cases passed. The test moved into the [cross-repository project](../../tests/current-bindings/CurrentBindings.Tests.csproj) with the same [stream fixture](../../tests/Hexalith.Parties.IntegrationTests/Identity/SyntheticPartyStreams.cs). Work progressed from event, custody and purpose contracts through fresh authority, conditional dispatch, Party replay and client verification.

## Verification & AC Proof

Run **V** from Parties with `run-with-temp bash tests/current-bindings/verify.sh`. The [script](../../tests/current-bindings/verify.sh) uses .NET SDK 11.0.101, Release and package mode with the EventStore 8.2.0 catalog. It builds the Platform and Tenants sources and links the unpublished EventStore dispatcher. **V** passed 64 tests including the 15 provisioning cases. Line references below point to [CurrentBindingTests.cs](../../tests/current-bindings/CurrentBindingTests.cs) unless a different file is named. **I**, **S**, **C**, **T**, **G** and **P** refer to the regression runs below.

| ID | Implementation (file:line) | Executed Test / Command | Observed Result |
| --- | --- | --- | --- |
| REQ-01 | [Platform admission](../../../platform/src/Hexalith.Platform.Identity/PlatformIdentityGatewayAdmission.Current.cs#L19), [CurrentBindingLifecycle.cs:113](../../src/Hexalith.Parties/Domain/CurrentBindingLifecycle.cs#L113) | V [23](../../tests/current-bindings/CurrentBindingTests.cs#L23), T | Authorized owner workload and separate global operator established A in each tenant. |
| REQ-02 | [BindingWriterAuthority.cs:16](../../../tenants/src/Hexalith.Tenants/Authorization/BindingWriterAuthority.cs#L16), [PartyDomainProcessor.cs:182](../../src/Hexalith.Parties/Domain/PartyDomainProcessor.cs#L182) | V 206, 332, 444, 464, T, P | Wrong subjects, proofs, role, Party state, revisions and versions failed. Production registration refused. |
| REQ-03 | [PartyState.cs:158](../../src/Hexalith.Parties.Contracts/State/PartyState.cs#L158) | V 23, 88, 160 | T−1 tick selected the predecessor. T and T+1 selected only the successor. |
| REQ-04 | CurrentBindingLifecycle.cs:159 | V [112](../../tests/current-bindings/CurrentBindingTests.cs#L112), 273, 657 | Active and disabled revoke closed exactly A. Original grant 7 and observation 7 or 8 survived retirement. |
| REQ-05 | CurrentBindingLifecycle.cs:170 | V 23, 247 | One event each at positions 2, 3 and 4. Versions 1, 2 and 3. |
| REQ-06 | CurrentBindingLifecycle.cs:144, [HttpPartiesIdentityClient.cs:161](../../src/Hexalith.Parties.Client/HttpPartiesIdentityClient.cs#L161) | V 23, 112, 582, C [639](../../tests/Hexalith.Parties.Client.Tests/HttpPartiesIdentityClientTests.cs#L639) | All original outcomes matched after restart. An acknowledgement alone failed. Zero retry appends. |
| REQ-07 | [CurrentIdentityDispatch.cs:64](../../../eventstore/src/Hexalith.EventStore.Server/Identity/CurrentIdentityDispatch.cs#L64) | V 206, 247, 444, 562 | Exactly one winner at the same head. No loser restored a predecessor. |
| REQ-08 | CurrentBindingLifecycle.cs:37, [CurrentBindingHost.cs:83](../../tests/current-bindings/CurrentBindingHost.cs#L83) | V 23, 674, 690 | Rebuilt services recovered B, then no live actor. No former grant open or historical dependency. |
| REQ-09 | PartyDomainProcessor.cs:222, [PartyStateSnapshotCodec.cs:54](../../src/Hexalith.Parties.Security/PartyStateSnapshotCodec.cs#L54) | V 303, 515, 608, 628, 706, I, S | Replay refused bad protection, unavailable keys, incomplete and mixed input, snapshots and stale restores. |
| REQ-10 | [PartyIdentityQueryService.cs:174](../../src/Hexalith.Parties/Queries/PartyIdentityQueryService.cs#L174) | V 608, I | Signed action-time query with a live current grant returned Unavailable and no evidence. |
| P-1 | CurrentBindingHost.cs:83 | V 23 | Both profile settings passed restart after each transition, with identical intervals, receipts and isolated reads. |
| P-2 | CurrentBindingLifecycle.cs:151 | V 23, 112, 160, 206, 490 | Explicit renewal at day 90 minus one tick, exclusive expiry, gap and fresh establishment passed. Late commit, clock rollback and overflow failed. |
| P-3 | CurrentIdentityDispatch.cs:84, [SyntheticBindingCustody.cs:165](../../tests/current-bindings/SyntheticBindingCustody.cs#L165) | V 23, 332, 608, 706, G, P | Inspected raw events, persistence envelope, metadata, extensions, results, rejection and log observations. No actor, operator or reusable proof found. Key, scope, position and ciphertext swaps failed. Current dispatch has no archive, cache, publication or dead-letter sink. Installed copies remain unverified. |
| P-4 | SyntheticBindingCustody.cs:83, [SyntheticPartyStreams.cs:69](../../tests/Hexalith.Parties.IntegrationTests/Identity/SyntheticPartyStreams.cs#L69) | V 206, 247, 303, 515, 562, 582, 674, 690 | Failed and conflicting attempts preserved the winner. Restart after post-rename read failure recovered both receipts. Delayed retirement retried. |
| P-5 | PartyDomainProcessor.cs:235, SyntheticBindingCustody.cs:139 | V [379](../../tests/current-bindings/CurrentBindingTests.cs#L379), 421, 490, S | Pending erasure denied use and lookup. Cancellation did not extend expiry. Profile-off blocked destructive start. Uncertain destruction blocked completion. Current destruction, profile deletion with readback, restart and terminal commands passed. |
| P-6 | PartyState.cs:155, [PartyIdentitySourceFold.cs:65](../../src/Hexalith.Parties/Queries/PartyIdentitySourceFold.cs#L65) | V 608, 628, I [397, 478](../../tests/Hexalith.Parties.IntegrationTests/Identity/PartyIdentityPersistedVerifierTests.cs#L397), S [455](../../tests/Hexalith.Parties.Security.Tests/IdentityHistoryProtectionTests.cs#L455) | Unqualified fold succeeded before first append and refused afterwards. Both mixed orders failed. Legacy readable replay, missing custody, exclusive 365-day cutoff, cleanup and snapshot guards remained intact. |
| R-1 | CurrentBindingLifecycle.cs:98, 159 | V 112 | Disablement immediately removed eligibility. Cleanup required permission and the newer disabled revision. No successor. |
| R-2 | CurrentIdentityDispatch.cs:47, CurrentBindingLifecycle.cs:144 | V 112, 273 | Lost replies recovered across registry changes. Active-only permission could not retrieve a cleanup receipt. A miss could not mutate. |
| R-3 | CurrentBindingLifecycle.cs:192 | V 421, 444, 582, C | Fresh delivery matched the original despite deactivation. Changed intent, other authorized writer or operator, erasure and expired evidence denied recovery. |
| R-4 | CurrentIdentityDispatch.cs:69, CurrentBindingHost.cs:121 | V 206, 247, 273, 421, 657 | Deterministic pauses at validation, staging, commit and release prevented stale writes and observations. A committed result stood. Only the common eligibility check ran for reads. |
| R-5 | CurrentBindingLifecycle.cs:98, PartyIdentityQueryService.cs:115 | V 273, 464, 515, 657, I 381 | Reactivation, alias changes, regression, missing and wrong actors denied use. Only the exact active revision qualified. |
| R-6 | PlatformIdentityGatewayAdmission.Current.cs:31, BindingWriterAuthority.cs:16 | V 332, T, P | Two-tenant proof, subject, target and purpose substitutions failed before Party access, including after replacement. |
| R-7 | PartyDomainProcessor.cs:182, CurrentBindingLifecycle.cs:151 | V 160, 206, 379, 444, 464, 490 | Refused restricted, inactive, erased and non-Person targets, canceled waits and stale or unavailable sources. No partial successor. |
| Invariants & Boundaries | [Registration:474](../../src/Hexalith.Parties/Extensions/PartiesServiceCollectionExtensions.cs#L474), [gateway:311](../../../eventstore/src/Hexalith.EventStore/Controllers/CommandsController.cs#L311) | V, I, S, G, P | Same six operations and Party stream. No plaintext fallback, historical backfill, new snapshot path, production custody or cleanup worker. |

## Regression runs

The runs used disposable workspaces under `run-with-temp`. For each test project **X**, the Release commands in its owning checkout copy were `dotnet build tests/$X/$X.csproj -c Release -m:1 --disable-build-servers -v:q` and `dotnet tests/$X/bin/Release/net11.0/$X.dll`. Non-Git copies used `-p:MinVerVersionOverride=1.0.0`. The table gives the project names and filters. Copies included the relevant root source references. No dependency pins changed.

| Run | X | Result |
| --- | --- | --- |
| C | Hexalith.Parties.Client.Tests | 356 passed |
| S | Hexalith.Parties.Security.Tests | 355 passed, including [legacy protection and snapshots](../../tests/Hexalith.Parties.Security.Tests/IdentityHistoryProtectionTests.cs) |
| Units | Hexalith.Parties.Server.Tests, Hexalith.Parties.Contracts.Tests, Hexalith.Parties.Tests | 359, 273 and 3,127 passed respectively. API inventory updated for additive contracts. Corrected two stale bUnit table values to match the effective 2.16.3 catalog. |
| I | Hexalith.Parties.IntegrationTests | 28 passed with `-class 'Hexalith.Parties.IntegrationTests.Identity.*'`, including the existing 15 provisioning tests. See reference constraint below. |
| T | Hexalith.Tenants.Server.Tests | 2,037 passed. A separate `dotnet-coverage collect -f cobertura` run with `-class '*BindingWriterAuthorityTests' -class '*TenantsGlobalAdministratorAuthorityTests'` passed 38 tests. All reported branches for [BindingWriterAuthority.cs](../../../tenants/src/Hexalith.Tenants/Authorization/BindingWriterAuthority.cs) were covered. Added the file to the named branch gate. This was not a release-wide coverage measurement. |
| P | Hexalith.Platform.Identity.Tests | 362 passed including [ordinary admission refusal](../../../platform/tests/Hexalith.Platform.Identity.Tests/PlatformIdentityGatewayWriterTests.cs#L36). |
| G | Hexalith.EventStore.Server.Tests | 57 passed with `-class '*Identity.*' -class '*CommandsController*'`. Full run with Git metadata and the root Tenants source fixture (`25ce2e27`) passed 10,369 of 10,395 with zero failures. The 25 existing DW1 skips and one explicit executable-digest benchmark were **NOT VERIFIED**. |

**Reference constraints.** The default Parties integration build against the staged EventStore source and SDK 8.0.0 hit Admin UI reference errors including CS0234. In package mode the staged source build hit CS0757 in generated logging code. The SDK 8.2.0 package-only integration build also exposed the existing `IMediator` / `IRequestDispatcher` mismatch in `EventStoreGatewayRoutingTests.cs` lines 1499, 1506 and 1507 (CS1503/CS0311). Run I used a disposable local copy of EventStore at the 8.0.0 package source `2ecaf16cdea445be8310d0a1666528f8ddfd50a5` for the default integration project. V independently exercised the new code against 8.2.0. The installed combination is **NOT VERIFIED**. Early copies missing reference trees, Git metadata or Tenants' test summary failed repository fitness checks. Repeated the runs with those inputs available.

**Working trees.** `git -c core.whitespace=cr-at-eol diff --check -- src tests docs scripts` passed in each owner. From Tenants, `python3 scripts/validate-story-gitlinks.py ../parties/_bmad-output/backlog/story-maintain-current-human-bindings.md` cannot infer a Tenants baseline from the Parties ticket. On a disposable copy with the Tenants baseline above, the committed comparison with `--ref 504636632a8ceba53282adb728dddbbce5a241d4` passed. The working-tree check reported the pre-existing undeclared Builds difference `91b9cfd → 1d72b64`. It remains outside this story and untouched. No release or gitlink sign-off is implied.

## Review

High depth, four independent session-model reviews in two waves due to the concurrency limit, then one fresh gap sweep. Reviewed control flow, cross-file behavior, contract and standards, and test coverage. Checked new files and callers in all four owners. **Verdict for development** — confirmed findings repaired and regression tested. No rejected findings.

- **CONFIRMED** — Count-only release, lost custody, time rollback, same-delivery cleanup collisions, abandoned attempts, ID collisions and same-actor revision regression. Nine failing development cases reproduced these faults. The dispatcher compares a complete prefix, verifies the exact appended event, uses fresh persistence metadata and rechecks authority and custody under the shared lock. Synthetic custody serializes repeated deliveries and revisits unresolved attempts.
- **CONFIRMED** — Corrupted provider output could acknowledge an unreadable successor. A failing seal case now verifies authenticated readback before append. Generic replay and typed or serialized snapshot bypasses now refuse sealed transitions outside the verified full fold. Explicit registry status is required. Existing client implementations retain a fail-closed default method.
- **CONFIRMED** — Added direct tests for normal gateway refusal, persisted metadata, history refusal, mixed inputs, real cancellation, changed identity and revision, profile deletion and lost replies. Strengthened Tenants authorization coverage.
- **CONFIRMED in the sweep** — A failed file read immediately after rename could retire the committed key. The failing [restart case](../../tests/current-bindings/CurrentBindingTests.cs#L690) now passes. The fixture prepares the exact checkpoint before rename and publishes it under the append lock without rereading storage.
- **PLAUSIBLE outside development** — Process failure between persistent save and external key-state advancement, stale replicas, independent authority changes, restore and delayed deletion can invalidate the local guarantees. These remain production blockers.

## Simulations and production hold

- Synthetic principals, subject mapping, permissions, Dapr caller identity, registry proxy, native source storage, signing keys and clock replace deployment inputs. Platform verifies independent operator evidence. Tenants executes its uncached folds. The signed gateway payload covers the purpose and the two authority observations. This development policy requires the writer to hold TenantOwner and the mapped operator to be a global administrator. Cleanup adds a separate permission.
- The [file store](../../tests/Hexalith.Parties.IntegrationTests/Identity/SyntheticPartyStreams.cs) uses a local atomic rename. The [custody inventory](../../tests/current-bindings/SyntheticBindingCustody.cs) retains per-grant AES-GCM keys, separate receipt, comparison and authentication keys, a high-water mark and pending cleanup in memory across service replacement. The process and key inventory stay alive. Profile keys use the synthetic local backend with substitute audit and retry services. Erasure commands, deletion readback and restart ran locally. Physical destruction across copies, audit delivery, crash recovery, production wrapping-key rotation and independent replica invalidation remain **NOT VERIFIED**.
- A shared in-process lock models ordering. There is no distributed transaction, production provider, gateway enrollment or deployed cache, archive, broker, telemetry or dead-letter evidence. The first release must qualify those copies and the authority fence. Story 12 owns both reader integrations. Story 13 owns installed verification. No application topology, external service or release pipeline ran.
- **2026-12-31 decision** — Defer provider nomination and keep production issuance and writes disabled. Require an accepting operator, exact backend and adapter versions, grant purpose, scope, copy inventory, restore authority, physical retirement, replica and erasure evidence, GATE-KMS, both audit actions and I8/I19/I20. Preserve Story 9’s EventStore hold, worker fence and certificate prerequisites. Stories 8.7–8.9 remain deferred.
- The only tested compatible current reader is this working-tree fold. The last qualified released reader is unknown. Qualify readers first. After a new event, stop issuance and writes, drain attempts, retain compatible readers and key access and recover forward. Never revert to an older head. Preserve DW-130, DW-149 and exclusive 365-day history expiry. Both v1.4.0 decisions remain proposed. The replacement stays **Uncommitted** pending nine-field acceptance, separate Level 4 and Level 5 evidence, an exact release set and dated production authorization.
