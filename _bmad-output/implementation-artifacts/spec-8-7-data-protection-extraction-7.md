---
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
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Parties still owns the working payload-protection engine. Story 8.7 cannot adopt a shared EventStore provider until G5 is `available` with an owner 8.11 closure packet. The last receipt (2026-11-27) used EventStore `5.6.0` / `5484fae6`; committed identities have since moved, so that receipt is stale.

**Approach:** Revalidate G5 against the current committed root gitlinks and effective package pins, including the now-diverged EventStore gitlink versus the `5.6.0` pin. Record only checks that actually run. Keep Story 8.7 `blocked` and retain local security, adapter, DI, public APIs, and rollback files. This run does not extract, switch providers, or complete the story.

</frozen-after-approval>

## Implementation Notes

- Frozen Intent requires Story 8.7 to stay `blocked`. Sprint-status was not moved to `in-progress` or `review`; `epic-8` stays `done`; the Epic 7 crypto-retention action stays `open`.
- Regenerated stale Epic 8 context because planning artifacts were newer than the 2026-11-03 cache.
- Recorded the 2026-12-01 G5 receipt at Parties `89323c5181fdd11fb1a490c22e4f492cc84bf501`. EventStore gitlink `40bd77cb897df63c0d5ef635d762162e9e20a941` (`v5.8.0-25-g40bd77cb8`) diverges from Release package `5.6.0`. G5 remains `needs-additive-api` on both identities.
- `tests/story-8-7-g5-2026-12-01/audit.py` recorded 32/32 structural checks, all 24 retained security files plus harness and DI byte-identical to `869bd043`, four local DI markers, packable=false, Server no-op, Enabled=true admission unavailable, and EventStore 8.6–8.11 still incomplete.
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
