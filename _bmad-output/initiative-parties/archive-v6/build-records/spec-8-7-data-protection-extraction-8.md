---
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
---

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
- `_bmad-output/implementation-artifacts/story-8-3-platform-api-prerequisite-matrix.md:1881` -- G5 row `needs-additive-api`; most recent receipt 2026-12-01 at `:1940`.
- `_bmad-output/implementation-artifacts/tests/story-8-7-g5-2026-12-01/` -- last receipt at Parties `89323c51`; reuse `audit.py` into a new HEAD-stamped evidence dir.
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
- [x] `_bmad-output/implementation-artifacts/tests/story-8-7-g5-2026-12-01-72f56708/` -- copy and adapt `audit.py` to the new SHA, package `5.6.0`, and retained-file baseline `869bd043`; run it and capture outputs.
- [x] `tests/Hexalith.Parties.Security.Tests` -- Release 334/334 plus 19/19 harness on package `5.6.0`; record Debug `HexalithEventStoreFromSource` if empty and do not credit the gitlink.
- [x] `_bmad-output/implementation-artifacts/8-7-data-protection-extraction.md`, `story-8-3-platform-api-prerequisite-matrix.md`, `deferred-work.md` (DW-97), `sprint-status.yaml`, and `tests/test-summary.md` -- dated receipt at the new gitlink; keep Story 8.7 `blocked` unless an 8.11 closure packet is present; do not move `epic-8`.
- [x] `src/Hexalith.Parties.Security/` and `PartiesServiceCollectionExtensions.cs` -- retain all 24 governed files and local DI; no production edits.

**Acceptance Criteria:**
- Given EventStore origin/main is `72f56708a3e5697456453e0a2a8324e30b0cdbb2`, when this run updates the submodule, then the Parties gitlink and clean checkout equal that SHA and no nested EventStore submodule is initialized.
- Given G5 remains `needs-additive-api` on that SHA, when this run finishes, then Story 8.7 is still `blocked`, local rollback files and DI remain, `HexalithEventStoreVersion` is still `5.6.0`, and no unrun dual-provider, GDPR, or post-v2 test is credited.
- Given Release tests pass on package `5.6.0`, when source selectors are empty, then those tests are credited only to `5.6.0` and the gitlink is covered by the structural audit.

## Implementation Notes

- Fast-forwarded `references/Hexalith.EventStore` to `72f56708a3e5697456453e0a2a8324e30b0cdbb2` (`v5.8.0-29-g72f56708a`, clean checkout, zero nested submodules initialized) and staged the root gitlink in the Parties index without committing (`git ls-files -s references/Hexalith.EventStore` reports `160000 72f56708a3e5697456453e0a2a8324e30b0cdbb2`; `git ls-tree HEAD` remains `40bd77cb` until committed).
- Adapted `_bmad-output/implementation-artifacts/tests/story-8-7-g5-2026-12-01-72f56708/audit.py` to assert the target EventStore SHA, zero nested submodules, kept `HexalithEventStoreVersion=5.6.0` (while reading Builds' top-level default catalog `5.8.0` accurately instead of its Projects-CI `<When>` block), all 32/32 G5 structural checks, and byte-identity of all 24 governed local security files plus harness and DI against `869bd043`.
- Ran Release `Hexalith.Parties.Security.Tests` (334/334 passed) and direct xUnit v3 `CryptoKeyManagementCompatibilityHarnessTests` (19/19 passed), strictly credited to package `5.6.0`; both Release and Debug (`UseHexalithProjectReferences=true`, `UseNuGetDeps=false`) MSBuild evaluations keep `HexalithEventStoreFromSource` empty, so no executable test is credited to gitlink `72f56708a`.
- Updated the dated closed-gate receipts in `8-7-data-protection-extraction.md`, `story-8-3-platform-api-prerequisite-matrix.md`, `deferred-work.md` (DW-97), `sprint-status.yaml`, `tests/test-summary.md`, and `tests/story-8-7-g5-2026-12-01-72f56708/README.md`. Kept G5 `needs-additive-api`, Story 8.7 `blocked`, DW-97 and Epic 7 crypto-retention action `open`, `epic-8` `done`, and zero edits to production code, DI, public APIs, package pins, or non-EventStore gitlinks.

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
| BH-6 | blind-hunter | `tests/story-8-7-g5-2026-12-01-72f56708/audit.py` | `low` | `patch` | Verified (overlaps EC-2/EC-4/EC-5/EC-6): add direct assertions for unchanged non-EventStore gitlinks, all cohort/CLI pins, EventStore `8-12: done`, DW-97 & Epic 7 retention `open`, anchored YAML checks, and clean `src/`/`Directory.Packages.props`/`.config/dotnet-tools.json`. |
| BH-7 | blind-hunter | `tests/story-8-7-g5-2026-12-01-72f56708/msbuild-release.properties.json` | `medium` | `patch` | Verified: receipts report `HexalithCatalogEventStoreVersion=5.6.0` and all cohort pins as verified, but `audit.json` stores unevaluated `$(HexalithEventStoreVersion)` and `msbuild-release.properties.json` queried only 4 properties; re-capture all 8 properties via `dotnet msbuild`. |
| BH-8 | blind-hunter | `tests/story-8-7-g5-2026-12-01-72f56708/harness-tests-release.txt` | `medium` | `patch` | Verified: contains raw `\x1b[37m`/`\x1b[0m` ANSI escapes and lacks a trailing newline (violating `.editorconfig` `insert_final_newline = true`); re-capture cleanly with `-nocolor` and trailing newline. |
| BH-9 | blind-hunter | `tests/story-8-7-g5-2026-12-01-72f56708/README.md` & `git-diff-check.txt` | `low` | `patch` | Verified: `README.md` omits `git add references/Hexalith.EventStore`, `--cached --check`, and `bash` fence tag, and `git-diff-check.txt` is a hand-written summary rather than captured output (spec-edit portion rejected per review rules). |
| BH-10 | blind-hunter | `tests/story-8-7-g5-2026-12-01-72f56708/audit.py:266` | `medium` | `patch` | Verified: re-running `audit.py` unconditionally overwrites `audit.json` in place, dirtying committed evidence; make writing opt-in via `--write` so bare runs reproduce checks read-only. |
| BH-11 | blind-hunter | `tests/story-8-7-g5-2026-12-01-72f56708/audit.py:143-147` | `low` | `patch` | Verified: root submodule discovery scans `references/` and skips missing dirs silently instead of reading root `.gitmodules`; switch root submodule discovery to `git config -f .gitmodules`. |
| BH-12 | blind-hunter | `tests/story-8-7-g5-2026-12-01-72f56708/*`, `test-summary.md`, `8-7-data-protection-extraction.md` | `low` | `patch` | Verified: `.editorconfig` sets `end_of_line = crlf` and prior `story-8-7-g5-2026-12-01/` is CRLF, whereas new evidence files and inserted lines in `test-summary.md` and `8-7-data-protection-extraction.md` used LF; normalize touched sections and new files to CRLF. |

## Design Notes

Fetched EventStore origin on 2026-12-01: `40bd77cb`..`72f56708a` is four commits (`fix(queries)` already at HEAD, then two `build: sync` commits, CiCd pointer sync, and `docs(queries)` story 2.18 review). Origin/main still has no 8.11 packet, still `IsPackable=false`, still Server no-op, still `Enabled==true` admission unavailable. The gitlink update is for a current G5 receipt, not adoption. Parties keeps its signed `5.6.0` pin; Builds catalog `5.8.0` is observed, not adopted.

## Verification

**Commands:**
- `git -C references/Hexalith.EventStore fetch origin --tags --prune && git -C references/Hexalith.EventStore checkout 72f56708a3e5697456453e0a2a8324e30b0cdbb2` -- checkout equals target; `git status --porcelain` in EventStore empty; no nested submodule dirs initialized.
- `git ls-tree HEAD references/Hexalith.EventStore` after the index records the pointer -- `160000 commit 72f56708a3e5697456453e0a2a8324e30b0cdbb2`.
- `python3 _bmad-output/implementation-artifacts/tests/story-8-7-g5-2026-12-01-72f56708/audit.py` -- exit 0; 32/32 structural; retained files match `869bd043`; gitlinks clean.
- `dotnet test tests/Hexalith.Parties.Security.Tests/Hexalith.Parties.Security.Tests.csproj --configuration Release -p:MinVerVersionOverride=1.0.0` -- 334 passed; harness 19/19; EventStore version `5.6.0`.
- `bash scripts/check-no-warning-override.sh && git -c core.whitespace=blank-at-eol,blank-at-eof,space-before-tab,cr-at-eol diff --check` -- expected after docs and gitlink staging.
