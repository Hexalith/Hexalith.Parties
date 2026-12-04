---
title: '8.7 G5 revalidation of the current EventStore selection'
type: 'refactor'
created: '2026-12-01'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
baseline_commit: '5486d28732437db444eb4fe0482e8a142623a3df'
story_key: '8-7-data-protection-extraction'
context:
  - '{project-root}/_bmad-output/implementation-artifacts/8-7-data-protection-extraction.md'
  - '{project-root}/_bmad-output/implementation-artifacts/story-8-3-platform-api-prerequisite-matrix.md'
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
