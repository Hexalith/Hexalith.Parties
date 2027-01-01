---
id: 16
type: bug
title: "Memories 4.6.0 refresh is disabled"
covers: []
invariants: []
context:
  - "_bmad-output/backlog/bug-package-build-fails-with-eventstore-8-2-0-result.md"
  - "_bmad-output/initiative-parties/initiative-parties.md"
  - "docs/ci.md"
  - "docs/development-guide.md"
after: []
refined: true
hitl: false
risk: high
severity: P1
---

# Memories 4.6.0 refresh is disabled

## Description

The catalog resolves Memories 4.6.0, but Parties reports no explicit source refresh capability. Seven tests fail across the published REST client, restart recovery and cleanup. Qualify this exact package pair without extending trust to unknown versions.

## Reproduction

1. Build the [package candidate](../initiative-parties/initiative-parties.md#compatibility-verification). Confirm the restored Client.Rest and Contracts identities are both 4.6.0.
2. Run `dotnet tests/Hexalith.Parties.Tests/bin/Release/net11.0/Hexalith.Parties.Tests.dll`. The unconditional `SelectedPackageSendsRefreshRevisionAndAdvertisesItsCompiledCapability` assertion finds `SupportsExplicitSourceRefresh` false instead of true. Two recovery cases fail on receipt or retained intent state. Four cleanup cases fail on retained intents.
3. Isolate the three classes below. The [startup defect](bug-duplicate-dapr-sidecar-check-blocks-parties-startup.md) accounts for the other 23 failures.

## Cause hypothesis

The exact refresh capability list stops at 4.3.0. Selection can omit the refresh protocol and conditional tests together. Verify the actual package API and persisted behavior before admitting 4.6.0.

## Acceptance criteria

- **BUG-01** WHEN the catalog or an explicit selection resolves the verified 4.6.0 pair, each owning assembly shall report refresh support consistent with its compiled behavior.
- **BUG-02** IF the package selection lacks exact qualification, THEN Parties shall leave explicit refresh disabled.
- **BUG-03** WHEN the published client indexes revision 23, it shall send one refresh request with `refreshExistingSource=true`, `sourceRevisionNumber=23` and the persisted attempt ID as `idempotencyToken`.
- **BUG-04** WHEN ingestion completes, the indexer shall persist the acknowledged canonical memory mapping.
- **BUG-05** IF the mapping changes before retry, THEN recovery shall retain the canonical workflow evidence needed for cleanup.
- **BUG-06** WHEN a new revision supersedes an acknowledged attempt, recovery shall preserve the outstanding obligation across restart until terminal cleanup.
- **BUG-07** IF status lookup encounters transport failure, 404, 410 or 503, THEN cleanup shall retain only the uncertain obligation.
- **BUG-08** WHEN the package regression suites run, the candidate shall pass all seven reported cases without skips.
- **BUG-09** IF current behavior already satisfies these checks, THEN the developer shall record no-change proof in the result.

## Verification

- Run `Hexalith.Parties.Ci.Tests.MemoriesRefreshCompilationTests`. Compare `HEXALITH_MEMORIES_SOURCE_REFRESH`, `MemoriesSourceRefreshSupported` and `HexalithMemoriesSourceRefresh` metadata for Parties, Parties.Tests and Parties.Runtime.IntegrationTests. Include an unrelated project, existing source and older qualified controls, 4.6.0 catalog and override, 4.6.1, preview, foreign metadata and 4.6.0.0 refusals.
- Run all of `Hexalith.Parties.Tests.Search` classes `PartyMemoryRestClientRecoveryTests` (one failure), `PartyMemoryRecoveryTests` (two) and `PartyMemoryCleanupServiceTests` (four). Keep the selected-package test unconditional. Assert stored intents, mappings and terminal cleanup after serialized restart. Include tests newly compiled with refresh enabled.
- Rerun the whole assembly. Attribute any residual startup failures to Bug #15 only after matching the exception. Account for discovery changes against the 3,115-case baseline. Record any package incompatibility for the Memories owner without claiming support.

## References

- Evidence — [Bug #14, later failures](bug-package-build-fails-with-eventstore-8-2-0-result.md#later-failures-and-holds)
- Scope and dependencies — [Parties compatibility order](../initiative-parties/initiative-parties.md#package-compatibility-order)
- Verification — [candidate and controls](../initiative-parties/initiative-parties.md#compatibility-verification) · [CI product boundary](../../docs/ci.md#product-boundary)

## Notes

- High risk because lost cleanup state can strand personal data. Independently check disabled rich search still uses local search while retaining cleanup services. Keep erasure verification fail-closed. No live Memories qualification follows.
