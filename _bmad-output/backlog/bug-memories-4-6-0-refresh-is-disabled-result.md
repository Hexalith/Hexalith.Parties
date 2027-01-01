---
title: "Memories 4.6.0 refresh is disabled"
ticket: 16
status: built
interactive: true
review: high
baseline_revision: "7fd6c173cb9dc71ece5cac4cc423574352375971"
---

# Memories refresh verification · 1 January 2027

**All seven regressions passed.** The package build now enables the existing
revision-aware protocol for the exact 4.6.0 pair. It preserves mapped source,
older qualified pairs, local search and the erasure safeguards.

## Candidate and reproduction

Linux, SDK 11.0.101, Builds 6.27.1, EventStore DomainService 8.2.0.
Used a disposable `run-with-temp` copy of the working tree on the baseline
above. Verified the 11 direct owners, existing tracked edits and untracked
files, including [Bug #14](bug-package-build-fails-with-eventstore-8-2-0-result.md)
and [Bug #15](bug-duplicate-dapr-sidecar-check-blocks-parties-startup-result.md).
The scoped build, test and guide patch has SHA-256
`fa7c7a6ab400c9a8eb7e11d61585f418311296a81458a6e735df507829c4c610`.

Ran the [standalone package Release build](../../docs/development-guide.md#2-build)
before and after. Both exited 0 with all-level audits from low severity,
warnings as errors, zero warnings and zero errors. All three owners resolved
Client.Rest and Contracts 4.6.0 in `project.assets.json`. All six final DLL
copies matched the corresponding restored NuGet archive bytes.
`git diff --check` and `bash scripts/check-no-warning-override.sh` passed.

Ran the [focused class commands](../initiative-parties/initiative-parties.md#compatibility-verification)
and `dotnet tests/Hexalith.Parties.Tests/bin/Release/net11.0/Hexalith.Parties.Tests.dll`.
Focused before runs exited 2. The full before run exited 1. All final runs
exited 0 with zero skipped or unrun cases.

| Class or assembly | Before, passed / total | Final, passed / total |
| --- | ---: | ---: |
| PartyMemoryRestClientRecoveryTests | 17 / 18 | 29 / 29 |
| PartyMemoryRecoveryTests | 23 / 25 | 25 / 25 |
| PartyMemoryCleanupServiceTests | 31 / 35 | 35 / 35 |
| Hexalith.Parties.Tests | 3,113 / 3,120 | 3,132 / 3,132 |

The original 3,115 cases gained five startup tests in Bug #15. Comparing
`-list tests` before and after showed ten more methods and no removals.
Nine REST methods added eleven cases including two two-row theories.
[Source inventory](../../tests/Hexalith.Parties.Tests/Search/PartyMemorySourceInventoryTests.cs#L2167)
added the twelfth case. No startup failures remained.

## Verification & AC Proof

| ID | Implementation (file:line) | Executed Test / Command | Observed Result |
| --- | --- | --- | --- |
| BUG-01 | [Compilation target](../../Directory.Build.targets#L64) | [MemoriesRefreshCompilationTests](../../tests/Hexalith.Parties.Ci.Tests/MemoriesRefreshCompilationTests.cs#L70) and actual project evaluations with and without `-p:HexalithMemoriesVersion=4.6.0` | Parties, Parties.Tests and Parties.Runtime.IntegrationTests defined `HEXALITH_MEMORIES_SOURCE_REFRESH`, set `MemoriesSourceRefreshSupported=true` and emitted `HexalithMemoriesSourceRefresh=true`. Before, all three emitted false. Parties.Contracts had no symbol, property value or metadata. |
| BUG-02 | [Pair selection](../../Directory.Build.targets#L71) and [resolved references](../../Directory.Build.targets#L89) | 56/56 compilation tests including 51 rows across four project names and [five stale or missing pairs](../../tests/Hexalith.Parties.Ci.Tests/MemoriesRefreshCompilationTests.cs#L141) | Source and older exact controls passed. 4.4.0, 4.5.0, 4.6.1, 4.6.0-preview.1, 4.6.0+foreign, 4.6.0.0 and split selections stayed disabled. Stale builds stopped before compilation. |
| BUG-03 | [RefreshAsync](../../src/Hexalith.Parties/Search/PartyMemoryIndexingService.cs#L102) | [Unconditional selected-package test](../../tests/Hexalith.Parties.Tests/Search/PartyMemoryRestClientRecoveryTests.cs#L23) and Kestrel loopback | One POST with `refreshExistingSource=true`, `sourceRevisionNumber=23` and `idempotencyToken` equal to the stored attempt ID. Recreated client and indexer delivered the revision again without a second POST. |
| BUG-04 | [Mapping publication](../../src/Hexalith.Parties/Search/PartyMemoryIndexingService.cs#L301) | Same REST test and loopback with a controlled acknowledgement and completed workflow | Fresh reads of serialized state returned the acknowledged workflow and one canonical mapping. |
| BUG-05 | [Cleanup receipts](../../src/Hexalith.Parties/Search/PartyMemoryIngestionIntentStore.cs#L582) | [ChangedMappingRetainsCanonicalWorkflowEvidenceForCleanupRetry](../../tests/Hexalith.Parties.Tests/Search/PartyMemoryRecoveryTests.cs#L302) | Mapping change prevented completion. The settled receipt preserved workflow and absence authority. Retry succeeded after workflow removal. |
| BUG-06 | [Intent registration](../../src/Hexalith.Parties/Search/PartyMemoryIngestionIntentStore.cs#L91) | [SupersededAcknowledgedAttemptSurvivesCurrentRevisionAndRestartUntilTerminalCleanup](../../tests/Hexalith.Parties.Tests/Search/PartyMemoryRecoveryTests.cs#L20) | Current redelivery made no submission. Only the older obligation and unit remained until terminal cleanup. Final mappings, intents and units were empty. |
| BUG-07 | [Party cleanup](../../src/Hexalith.Parties/Search/PartyMemoryCleanupService.cs#L186) | [MissingExpiredOrUnavailableSupersededStatusRetainsOnlyItsUncertainObligation](../../tests/Hexalith.Parties.Tests/Search/PartyMemoryCleanupServiceTests.cs#L33) | Transport failure, 404, 410 and 503 each retained only the uncertain intent across two recreated cleanup services. Terminal retry cleared it. |
| BUG-08 | [Package capability](../../src/Hexalith.Parties/Search/PartyMemoryIndexingService.cs#L22) | Three Search classes and full assembly above | 89/89 focused and 3,132/3,132 overall, including all seven original failures. |
| BUG-09 | [Original symptom](../../tests/Hexalith.Parties.Tests/Search/PartyMemoryRestClientRecoveryTests.cs#L27) | Unmodified package candidate with Bug #15 present | No-change condition did not apply. Reproduced false capability, two recovery failures and four cleanup failures. Both new 4.6.0 activation rows also failed against the original target. |

Additional focused checks passed. PartyMemorySearchOptionsValidatorTests 7/7
and PartyMemoryIndexEntrySearchIndexerTests 24/24 confirmed disabled indexing,
local search and retained cleanup. PartySearchErasureFenceTests 27/27,
PartyMemorySourceInventoryTests 88/88 and ProjectionPlatformAdapterTests 10/10
confirmed that [missing remote coverage fails verification](../../tests/Hexalith.Parties.Tests/Projections/ProjectionPlatformAdapterTests.cs#L182).

## Review

High depth. Four independent session-model reviewers in two waves checked
control flow, cross-file behavior, coverage and contracts. A fresh independent
gap sweep found no further issues. Confirmed and fixed three findings.
No rejected or deferred findings.

- An alternate catalog changed only Contracts to `4.6.0+foreign` and still
  enabled refresh. Replayed the catalog after checking both entries and
  observed false. The matrix covers either package changing independently.
- Built `src/Hexalith.Parties/Hexalith.Parties.csproj` with the package Release
  flags, `--artifacts-path "$TMPDIR/stale" -p:HexalithMemoriesVersion=4.5.0`,
  then reused the path with `--no-restore` and no override. Before the guard,
  both 4.5.0 DLLs advertised a refresh-enabled host. All five new negative
  tests failed. After the guard the build exited 1 and named both mismatches.
  Restoring and building with explicit 4.6.0 exited 0 with enabled metadata.
  This refusal requires a fresh restore when selected and resolved versions differ.
- Corrected the [search guide](../../docs/memories-backed-party-search.md#L87)
  to distinguish current package support from historical consumer evidence.

**NOT VERIFIED** — live Memories, distributed source topology and hosted CI.
The loopback used the published client, a controlled HTTP server and serialized
test storage. `dotnet tool run hexalith-module -- debug --manifest module/hexalith.module-manifest.v2.json`
exited 2 with HXR012. The isolated Dapr home did not report the required CLI
1.19.1 and runtime 1.19.3 pair. No production or automatic erasure gate changed.
Bug #14 remains blocked on Platform HXW011. Bugs #17 and #18 remain separate.
