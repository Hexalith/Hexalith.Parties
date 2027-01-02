---
title: "FrontComposer 6.6.2 disables shared UI and fails the browser gate"
ticket: 20
status: built
interactive: true
review: high
baseline_revision: "169ad97a89b8436025282835631e20dcca5d82e0"
---

# FrontComposer 6.6.2 UI qualification · 2 January 2027

**All 86 blocking browser checks, 1,128 UI/portal tests, 254 CI preparation tests, 51 browser-config tests, and 5 restored-asset scenarios passed with zero skips.** Package-mode Release builds now qualify exact FrontComposer `6.6.2` for both `HFC_SHARED_UI` and `HFC_SHARED_RECONCILE_READINESS`, admit exact `6.6.2` in served-asset SHA-256 verification, guard split `Hexalith.FrontComposer.*` CPM selections and stale `--no-restore` references/analyzers, and preserve every retained qualified and negative control.

## Candidate and evaluated versions

- **Environment:** Linux, .NET SDK `11.0.101`, Node `v26.4.0`, npm `11.18.0`.
- **Revision:** Parties `HEAD` `169ad97a89b8436025282835631e20dcca5d82e0` (`main`, ahead 1 of `origin/main` `d5265743`).
- **Builds submodule:** Committed gitlink `a075c39633016a6fd249d6afef4a844c9b009f50` (`v6.27.2`); pre-existing local checkout `2d3665a65ca6647b57537dffa4351f0e4e8e659d` (`v6.27.1`, untouched and unstaged). Both select `HexalithFrontComposerVersion=6.6.2`.
- **Resolved FrontComposer packages (`project.assets.json`, package-mode Release):**
  - `src/Hexalith.Parties.UI`: `Hexalith.FrontComposer.Contracts/6.6.2`, `Contracts.UI/6.6.2`, `Mcp/6.6.2`, `Schema/6.6.2`, `Shell/6.6.2`, `SourceTools/6.6.2`.
  - `tests/Hexalith.Parties.UI.Tests`: `Contracts/6.6.2`, `Contracts.UI/6.6.2`, `Mcp/6.6.2`, `Schema/6.6.2`, `Shell/6.6.2`.
  - `tests/Hexalith.Parties.AdminPortal.Tests` and `tests/Hexalith.Parties.ConsumerPortal.Tests`: `Contracts/6.6.2`, `Contracts.UI/6.6.2`, `Shell/6.6.2`.
- **Scoped diff SHA-256** (`git diff -- Directory.Build.targets tests/Hexalith.Parties.Ci.Tests/AspireRuntimePreparationTests.cs tests/e2e/config-tests/frontcomposer-assets.test.mjs tests/e2e/helpers/frontcomposer-assets.ts`): `01bdd57d11ed9e0d314d20eff3950c030ff8821292a8b6f3ad91877a2da5d758`.
- **Hygiene:** `bash scripts/check-no-warning-override.sh` passed, `git diff --check` passed, and CRLF/LF line endings were preserved across all four edited files. `python3 references/Hexalith.Builds/check.py` reported only the pre-existing `references/Hexalith.Builds` checkout mismatch (`2d3665a6` vs committed `a075c396`).

## Before, red, and final test counts

All Release package-mode builds used `-c Release --no-incremental -p:HexalithSourceMappingMode=package -p:UseHexalithProjectReferences=false -p:UseNuGetDeps=true -p:NuGetAudit=true -p:NuGetAuditMode=all -p:NuGetAuditLevel=low -warnaserror` and exited `0` with `0` warnings and `0` errors. All final test runs exited `0` with `0` failed, `0` errors, and `0` skipped.

| Suite or check | Before (baseline) | TDD red (pre-fix) | Final (post-fix) | Notes |
| --- | --- | --- | --- | --- |
| `Hexalith.Parties.UI` MSBuild eval (`ConfigureFrontComposerFeedbackCandidate`) | `6.6.2`; both `HFC_SHARED_*` absent | — | `6.6.2`; `HFC_SHARED_UI` + `HFC_SHARED_RECONCILE_READINESS` present | Package-mode Release (`0` warn / `0` err) |
| `AspireRuntimePreparationTests.FrontComposerExactSelectionPreservesUiAndReadinessBoundaries` | 36 / 36 (`6.6.2` disabled) | 39 / 40 (1 fail: `6.6.2`) | 40 / 40 | +4 refusals (`6.6.3`, `6.6.2-preview.1`, `6.6.2+build.1`, `6.6.2.0`) |
| `AspireRuntimePreparationTests.PackageModeDefaultCatalogEnablesFrontComposerCapabilitiesAndRefusesSplitPackages` | — | wave-2 red: 1 / 3 (2 split-CPM fails) | 6 / 6 | Delivered `6.6.2` catalog + `Contracts` / `Contracts.UI` / `Mcp` / `Shell` / `SourceTools` split refusals (isolated from ambient env vars, verified under `HexalithFrontComposerVersion=9.9.9`) |
| `AspireRuntimePreparationTests.StaleFrontComposerReferencesBlockSharedUiCompilation` | — | wave-2 red: 0 / 4 (4 stale-ref fails) | 6 / 6 | Runs via `PrepareForBuild` -> `ResolveReferences` (`Contracts.UI`/`Shell` references + `SourceTools` analyzer), plus real `--artifacts-path` `--no-restore` `6.6.1 -> 6.6.2` exit `1` |
| `AspireRuntimePreparationTests.FrontComposerReferenceValidationAllowsMatchingFallbackAndSourceBuilds` | — | — | 4 / 4 | Matching `6.6.2` + unrelated local ref/analyzer, split-CPM fallback, unqualified `6.6.3` fallback, and source-mode pass-through |
| `AspireRuntimePreparationTests` (full class) | 234 / 234 | — | 254 / 254 | All retained controls intact |
| `Hexalith.Parties.UI.Tests` (package Release) | 537 / 537 | — | 552 / 552 | +13 `HFC_SHARED_UI` + 2 `HFC_SHARED_RECONCILE_READINESS` tests activated (incl. `RegisteredReconciliationActuallyExecutesTheSelectedSharedAssembly` 2/2) |
| `Hexalith.Parties.AdminPortal.Tests` (package Release) | 422 / 422 | — | 427 / 427 | +5 `HFC_SHARED_UI` tests activated |
| `Hexalith.Parties.ConsumerPortal.Tests` (package Release) | 137 / 137 | — | 149 / 149 | +12 `HFC_SHARED_UI` tests activated |
| `python3 tests/Hexalith.Parties.UI.Tests/verify-restored-assets.py` | 5 / 5 | — | 5 / 5 | `configuration`, `restore-property`, `environment`, `empty-environment`, `fallback` |
| `tests/e2e` `npm run test:config` | 36 / 36 (`6.6.2` refused) | 39 / 44 (5 fails on `6.6.2`); wave-2 red 45 / 47 (2 fails on leading whitespace) | 51 / 51 | Exact `6.6.2`, CRLF metadata, 4 `6.6.2` mismatch refusals, `6.6.3`/prerelease/metadata/4-part/whitespace refusals (Windows-safe fixture paths), and 3 padded `source-metadata.txt` refusal cases |
| `tests/e2e` `npm run typecheck` | exit 0 | — | exit 0 | `tsc --noEmit` clean |
| `tests/e2e` `CI=true npm run test:a11y -- --retries=0` | 14 / 17 (3 failed at `frontcomposer-assets.ts:21`) | — | — | Reproduced pre-fix refusal of `"6.6.2"` |
| `tests/e2e` `CI=true npm run test:ui -- --retries=0` | — | — | 86 / 86 | `admin-parties-list` 26, `consumer-portal-routes` 38, `parties-accessibility` 17, `party-picker` 3, `shared-portal-display-formatters` 2 |

## Served-vs-restored FrontComposer 6.6.2 asset digests

All six Playwright `frontcomposer-assets.json` attachments emitted during `CI=true npm run test:ui -- --retries=0` (three in `parties-accessibility.spec.ts`, one in `admin-parties-list.spec.ts`, and two in `consumer-portal-routes.spec.ts`, plus the unattached check in `admin-parties-list.spec.ts`) recorded `mode: "package"`, `version: "6.6.2"`, `sourceRoot: null`, and matched the restored `${NUGET_PACKAGES}/hexalith.frontcomposer.shell/6.6.2/staticwebassets/` files byte-for-byte:

| Served path | Restored relative path | Bytes | Served & restored SHA-256 |
| --- | --- | ---: | --- |
| `/_content/Hexalith.FrontComposer.Shell/js/fc-focus.js` | `hexalith.frontcomposer.shell/6.6.2/staticwebassets/js/fc-focus.js` | 79,968 | `1fef9b659f631c4153a3458a7fa9a5243788df7da3bfa987d250d92a29c885cd` |
| `/_content/Hexalith.FrontComposer.Shell/js/fc-keyboard.js` | `hexalith.frontcomposer.shell/6.6.2/staticwebassets/js/fc-keyboard.js` | 49,239 | `e03dcd9cfec2ba7e85732d45fe35d5dd63adcbdd27a8a79a41432c869f6f6491` |
| `/_content/Hexalith.FrontComposer.Shell/js/fc-download.js` | `hexalith.frontcomposer.shell/6.6.2/staticwebassets/js/fc-download.js` | 1,196 | `ce8a8f32468f1d1fd5a84fdc0667d7ba8f792f49c4be36880db5b8a8ac3a0181` |
| `/_content/Hexalith.FrontComposer.Shell/css/fc-shell.css` | `hexalith.frontcomposer.shell/6.6.2/staticwebassets/css/fc-shell.css` | 2,263 | `a4014316ea8bc33e5052215dbdf7222e707e17a721673a779fa146f89ceb13f9` |

Cross-checking against restored `6.6.1` confirmed `js/fc-keyboard.js` changed from `48,991` bytes (`0dad3014e53d8c56fa0018f27c64f3ff6a9cd8b30662183817fff3718e615712`) to `49,239` bytes (`e03dcd9cfec2ba7e85732d45fe35d5dd63adcbdd27a8a79a41432c869f6f6491`), proving the live Release host served the genuine `6.6.2` script.

## Verification & AC Proof

| ID | Implementation (`file:line`) | Executed test / command | Observed result |
| --- | --- | --- | --- |
| BUG-01 | [Directory.Build.targets](../../Directory.Build.targets#L62-L65) | `dotnet msbuild ... -t:ConfigureFrontComposerFeedbackCandidate`, `UI.Tests` 552/552, `AdminPortal.Tests` 427/427, `ConsumerPortal.Tests` 149/149 | `HexalithFrontComposerVersion=6.6.2` defines `HFC_SHARED_UI`; +30 previously compiled-out `HFC_SHARED_UI` component/host tests executed and passed (+32 total with the 2 `BUG-02` reconciliation tests). |
| BUG-02 | [Directory.Build.targets](../../Directory.Build.targets#L68-L70) | Same MSBuild eval + `OptimisticReconcileTests.RegisteredReconciliationActuallyExecutesTheSelectedSharedAssembly` | `HexalithFrontComposerVersion=6.6.2` defines `HFC_SHARED_RECONCILE_READINESS`; shared `FcOptimisticReconciler` execution test passed 2/2. |
| BUG-03 | [Directory.Build.targets](../../Directory.Build.targets#L55-L65), [ValidateFrontComposerReferences](../../Directory.Build.targets#L73-L83) | [AspireRuntimePreparationTests.cs](../../tests/Hexalith.Parties.Ci.Tests/AspireRuntimePreparationTests.cs#L1116-L1120) + split-CPM (`#L1169-L1214`) + stale-ref/analyzer (`#L1220-L1264`) | `6.6.3`, `6.6.2-preview.1`, `6.6.2+build.1`, `6.6.2.0`, split `Hexalith.FrontComposer.*` CPM overrides (`6.6.2+foreign`), and all retained negatives leave `HFC_SHARED_UI` disabled; stale `--no-restore` references and `SourceTools` analyzers fail before compile. |
| BUG-04 | [Directory.Build.targets](../../Directory.Build.targets#L55-L70), [ValidateFrontComposerReferences](../../Directory.Build.targets#L73-L83) | Same capability-matrix, split-CPM, and stale-reference/analyzer suites | `6.6.3`, `6.6.2-preview.1`, `6.6.2+build.1`, `6.6.2.0`, split `Hexalith.FrontComposer.*` CPM overrides, and all retained negatives leave `HFC_SHARED_RECONCILE_READINESS` disabled. |
| BUG-05 | [frontcomposer-assets.ts](../../tests/e2e/helpers/frontcomposer-assets.ts#L12-L45) | [frontcomposer-assets.test.mjs](../../tests/e2e/config-tests/frontcomposer-assets.test.mjs#L52-L78) + `CI=true npm run test:ui -- --retries=0` | `6.6.2` accepted (including CRLF metadata) after matching all four served files byte-for-byte against restored `6.6.2` package files across all 6 Playwright receipts. |
| BUG-06 | [frontcomposer-assets.ts](../../tests/e2e/helpers/frontcomposer-assets.ts#L39-L42) | [frontcomposer-assets.test.mjs](../../tests/e2e/config-tests/frontcomposer-assets.test.mjs#L103-L112) | Foreign served bytes on each of `fc-focus.js`, `fc-keyboard.js`, `fc-download.js`, and `fc-shell.css` for `6.6.2` (and retained `6.0.1`) reject with `/Served package bytes/` and `0` attachments. |
| BUG-07 | [frontcomposer-assets.ts](../../tests/e2e/helpers/frontcomposer-assets.ts#L12-L22) | [frontcomposer-assets.test.mjs](../../tests/e2e/config-tests/frontcomposer-assets.test.mjs#L80-L101) | `6.6.3`, `6.6.2-beta.1`, `6.6.2+foreign`, `6.6.2.0`, `' 6.6.2'`, `'\t6.6.2'`, `'6.6.2 '`, and whitespace/newline-prefixed `source-metadata.txt` inputs reject before served-asset access (`requests() === 0`, `0` attachments). |
| BUG-08 | [Directory.Build.targets](../../Directory.Build.targets#L62-L70), [frontcomposer-assets.ts](../../tests/e2e/helpers/frontcomposer-assets.ts#L21) | `CI=true npm run test:ui -- --retries=0` against built Release `6.6.2` UI host | 86/86 passed with 0 retries and 0 skips across accessibility, admin, consumer, picker, and shared display formatter specs. |
| BUG-09 | [AspireRuntimePreparationTests.cs](../../tests/Hexalith.Parties.Ci.Tests/AspireRuntimePreparationTests.cs#L1116-L1120), [frontcomposer-assets.test.mjs](../../tests/e2e/config-tests/frontcomposer-assets.test.mjs#L52-L112) | Pre-fix red run vs post-fix green run | Before production edits: capability matrix failed 1/40 on `6.6.2` and `test:config` failed 5/44 on `6.6.2` accept + 4 mismatch cases; after edits: 40/40 and 51/51 passed with 0 skips. |
| BUG-10 | All four edited files | `AspireRuntimePreparationTests` (254/254), `UI.Tests` (552/552), `AdminPortal.Tests` (427/427), `ConsumerPortal.Tests` (149/149), `verify-restored-assets.py` (5/5), `test:config` (51/51), `typecheck` | All retained exact MSBuild (`4.7.1`–`6.6.1`, source), browser (`5.0.0`–`6.6.1`, `6.0.1` mismatch), and intermediate negative controls (`5.0.1`, `5.9.9`, `6.0.2`, `6.3.0`, `6.4.1`, `6.5.1`) passed with 0 skips. |
| BUG-11 | N/A | Baseline reproduction on `169ad97a` | No-change condition did not apply: baseline `6.6.2` omitted `HFC_SHARED_UI` and `HFC_SHARED_RECONCILE_READINESS` and failed 3/17 `test:a11y` checks. Ticket file left unmodified. |

## Independent review

High depth. Two independent read-only reviewers (AC & Verification Auditor + Adversarial Edge-Case Reviewer across two waves) inspected the diff, build outputs, Playwright attachments, guardrails, and edge cases. Confirmed and fixed all three Wave 1 findings with TDD red-before-green, then re-ran the complete verification suite and obtained a clean Wave 2 **PASS** with zero remaining findings:

- **Split-CPM and stale `--no-restore` FrontComposer guard (Medium):** `ConfigureFrontComposerFeedbackCandidate` originally checked only `$(HexalithFrontComposerVersion)`, leaving split CPM pins and stale `--no-restore` `ReferencePath`/`Analyzer` builds unguarded. Added `_PartiesFrontComposerCpmMismatch` (covering all `Hexalith.FrontComposer.*` `PackageVersion` entries) and `ValidateFrontComposerReferences` (`AfterTargets="ResolveReferences"`, covering both `@(ReferencePath)` and `@(Analyzer)` items) in [Directory.Build.targets](../../Directory.Build.targets#L55-L83), plus unit coverage and a real disposable `--artifacts-path` replay (`6.6.1` restore followed by `--no-restore` `6.6.2` build) that exited `1` naming `Restore FrontComposer 6.6.2` before compilation.
- **Leading-whitespace metadata normalization bypass (Low):** `frontcomposer-assets.ts` used `.trim().split(/\r?\n/)`, which stripped leading whitespace from the first line of `package-metadata.txt` (`" 6.6.2"` / `"\t6.6.2"`) and bypassed the exact allowlist check before asset lookup. Replaced `.trim()` with newline-only `.replace(/(?:\r?\n)+$/, '')` in [frontcomposer-assets.ts](../../tests/e2e/helpers/frontcomposer-assets.ts#L12-L15) and added Windows-safe `' 6.6.2'`, `'\t6.6.2'`, `'6.6.2 '`, CRLF, and padded `source-metadata.txt` tests in [frontcomposer-assets.test.mjs](../../tests/e2e/config-tests/frontcomposer-assets.test.mjs#L67-L101).
- **Package-mode default catalog and reference-validation coverage (Low):** Added `PackageModeDefaultCatalogEnablesFrontComposerCapabilitiesAndRefusesSplitPackages`, `StaleFrontComposerReferencesBlockSharedUiCompilation`, and `FrontComposerReferenceValidationAllowsMatchingFallbackAndSourceBuilds` in [AspireRuntimePreparationTests.cs](../../tests/Hexalith.Parties.Ci.Tests/AspireRuntimePreparationTests.cs#L1169-L1318), isolated from ambient `HexalithFrontComposerVersion`/catalog env vars and scheduled through `PrepareForBuild` -> `ResolveReferences`.
- **Follow-up 4-layer code review (Medium depth):** Independent Blind Hunter, Edge Case Hunter, Verification Gap Reviewer, and Acceptance Auditor review surfaced 12 patch items (Windows-unsafe `\t`/`'6.6.2 '` `mkdir` fixture path, ambient `HexalithFrontComposerVersion` env leak in catalog-default test, `PrepareForBuild` -> `ResolveReferences` target scheduling test gap, untested `ValidateFrontComposerReferences` guard/positive controls, prefix-wide `Hexalith.FrontComposer.*` CPM check, analyzer-only `SourceTools` stale check, CRLF + `source-metadata.txt` whitespace test gaps, and 4 report accuracy/anchor fixes) plus 2 pre-existing deferred items (`package-metadata.txt` split-CPM metadata contract and duplicated `4.7.5`–`6.6.2` list). All 12 patches were applied and verified across `AspireRuntimePreparationTests` (`254/254`, plus `16/16` under poisoned `HexalithFrontComposerVersion=9.9.9`), `UI.Tests` (`552/552`), `AdminPortal.Tests` (`427/427`), `ConsumerPortal.Tests` (`149/149`), `verify-restored-assets.py` (`5/5`), `test:config` (`51/51`), `typecheck`, and `test:ui` (`86/86`).

## Guardrails & NOT VERIFIED

- **Guardrails preserved:** Exact-version admission only; no blanket allowlist expansion; no Epic 8 Story 8.9 retirement; no `FcEntityPicker<T>` work; `Parties:FrontComposer:UseSharedUiPrimitives` remains default `false` ([ProjectionFreshnessServiceCollectionExtensions.cs](../../src/Hexalith.Parties.UI/Services/ProjectionFreshnessServiceCollectionExtensions.cs#L40)); unmapped standalone fallback defaults in [Directory.Packages.props](../../Directory.Packages.props#L27) remain untouched (`6.6.1`); zero edits to `Hexalith.CiCd`-owned files or `references/Hexalith.Builds`.
- **Operational note:** Stage only explicit paths if committing; do not stage the pre-existing `references/Hexalith.Builds` local checkout drift (`2d3665a6` vs committed `a075c396`), and align that checkout to `a075c396` before running pre-push `python3 references/Hexalith.Builds/check.py`.
- **NOT VERIFIED:** Hosted GitHub Actions CI, `tests/e2e` execution on the pinned `Node 26.13.1 / npm 11.20.0` toolchain (`package.json` `engines`; local host ran `Node v26.4.0 / npm 11.18.0`), FrontComposer `source`-mode (`test:source-feedback`) qualification, live distributed Aspire/Dapr topology, and separate upstream-blocked Bugs #14 and #19.
