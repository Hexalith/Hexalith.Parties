---
id: 20
type: bug
title: "FrontComposer 6.6.2 disables shared UI and fails the browser gate"
covers: []
invariants: []
context:
  - "_bmad-output/initiative-parties/initiative-parties.md"
  - "_bmad-output/initiative-parties/ux-parties-2026-06-09/DESIGN.md"
  - "_bmad-output/initiative-parties/ux-parties-2026-06-09/EXPERIENCE.md"
  - "docs/accessibility.md"
  - "docs/ci.md"
  - "docs/development-guide.md"
  - "tests/README.md"
after: []
refined: true
hitl: false
risk: medium
severity: P1
---

# FrontComposer 6.6.2 disables shared UI and fails the browser gate

## Description

The delivered Hexalith.Builds package catalog selects FrontComposer `6.6.2`, but Parties package-mode builds disable shared FrontComposer UI primitives and reconciliation readiness for `6.6.2`. In addition, the browser asset verifier refuses `6.6.2` before checking served shell files, which breaks the blocking UI and accessibility browser gate. Qualify exact FrontComposer `6.6.2` in package mode while keeping unqualified versions refused and preserving existing exact qualified controls (`4.7.1`–`6.6.1` in MSBuild, `5.0.0`–`6.6.1` in browser verification) and intermediate negative controls.

## Reproduction

Verified on Linux with .NET SDK `11.0.101`, Node `26.13.1`, npm `11.20.0`, and Parties `HEAD` `d5265743` (committed Builds `v6.27.2` gitlink `a075c396` and local `v6.27.1` checkout `2d3665a6`, both selecting `HexalithFrontComposerVersion=6.6.2`):

1. Evaluate package-mode Release capabilities on the Parties UI host:

   ```bash
   dotnet msbuild src/Hexalith.Parties.UI/Hexalith.Parties.UI.csproj -nologo \
     -p:Configuration=Release -p:HexalithSourceMappingMode=package \
     -p:UseHexalithProjectReferences=false -p:UseNuGetDeps=true \
     -t:ConfigureFrontComposerFeedbackCandidate \
     -getProperty:HexalithFrontComposerVersion,DefineConstants
   ```

   Actual output: `"HexalithFrontComposerVersion": "6.6.2"` with `DefineConstants` omitting both `HFC_SHARED_UI` and `HFC_SHARED_RECONCILE_READINESS`. Expected output: `6.6.2` enables both shared UI and shared reconciliation readiness constants.

2. Run the browser configuration and asset-guard suite from the repository root:

   ```bash
   npm --prefix tests/e2e run test:config
   ```

   Actual output: `test:config` passes (`36/36`) only because the guard suite explicitly asserts `unqualified 6.6.2 refuses before served-asset access` with `The selected FrontComposer package version must be qualified.` As a direct consequence of that allowlist guard, running `CI=true npm --prefix tests/e2e run test:ui -- --retries=0` against a `6.6.2` package-mode Release UI build fails before served-asset comparison completes. Expected output: exact `6.6.2` passes served-asset hash verification and the complete browser UI/accessibility suite.

## Cause Hypothesis

Both the exact-version FrontComposer capability selector and the browser package-qualification allowlist stop at `6.6.1`, while the delivered Hexalith.Builds catalog has moved to `6.6.2`. Inspecting the upstream `v6.6.1..v6.6.2` delta shows zero changes in `Hexalith.FrontComposer.Contracts.UI` and four changed files in `Hexalith.FrontComposer.Shell`, including `fc-keyboard.js` (one of the four browser-verified static assets).

## Acceptance Criteria

- **BUG-01** WHEN package-mode Release builds evaluate FrontComposer `6.6.2`, the Parties UI build shall enable shared FrontComposer UI primitives.
- **BUG-02** WHEN package-mode Release builds evaluate FrontComposer `6.6.2`, the Parties UI build shall enable shared FrontComposer reconciliation readiness.
- **BUG-03** IF a package-mode build selects an unqualified FrontComposer version (including `6.6.3`, prerelease, foreign metadata, or four-part version strings), THEN the Parties UI build shall leave shared FrontComposer UI primitives disabled.
- **BUG-04** IF a package-mode build selects an unqualified FrontComposer version (including `6.6.3`, prerelease, foreign metadata, or four-part version strings), THEN the Parties UI build shall leave shared FrontComposer reconciliation readiness disabled.
- **BUG-05** WHEN the browser asset verifier checks a `6.6.2` package build, the verifier shall accept `6.6.2` after matching served `fc-focus.js`, `fc-keyboard.js`, `fc-download.js`, and `fc-shell.css` bytes against restored `6.6.2` package files.
- **BUG-06** IF served bytes for any verified FrontComposer `6.6.2` asset differ from restored `6.6.2` package bytes, THEN the browser asset verifier shall reject the run.
- **BUG-07** IF the browser asset verifier receives an unqualified FrontComposer version (including `6.6.3`, `6.6.2-beta.1`, or `6.6.2+foreign`), THEN the verifier shall reject the run before requesting served assets.
- **BUG-08** WHEN the blocking Release package UI browser suite runs against FrontComposer `6.6.2`, every accessibility, admin, consumer, picker, and shared display formatter check shall pass without skips.
- **BUG-09** WHEN the FrontComposer capability-matrix and browser asset-guard suites run, new `6.6.2` regression checks shall fail before the fix and pass afterward without skips.
- **BUG-10** WHEN the capability-matrix, UI component, restored-asset, browser-config, and TypeScript suites run, all existing qualified controls (exact MSBuild `4.7.1`–`6.6.1` and source controls, exact browser `5.0.0`–`6.6.1` controls, and retained intermediate negative refusals) shall pass without skips.
- **BUG-11** IF the current revision already satisfies `BUG-01` through `BUG-08` and `BUG-10`, THEN the implementer shall record reproducible no-change proof in `bug-frontcomposer-6-6-2-fails-ui-qualification-result.md` without editing product files or this ticket file.

## Verification

1. Build `src/Hexalith.Parties.UI/Hexalith.Parties.UI.csproj` in Release with `-p:HexalithSourceMappingMode=package -p:UseHexalithProjectReferences=false -p:UseNuGetDeps=true -p:NuGetAudit=true -p:NuGetAuditMode=all -p:NuGetAuditLevel=low -warnaserror`, confirming `HexalithFrontComposerVersion=6.6.2` and both shared UI and reconciliation constants enabled.
2. Run the FrontComposer capability-matrix tests in `Hexalith.Parties.Ci.Tests` (`AspireRuntimePreparationTests`), verifying `6.6.2` enabled, retained exact MSBuild controls (`4.7.1`, `4.7.3`–`4.7.6`, `5.0.0`, `6.0.0`, `6.0.1`, `6.1.0`, `6.2.0`, `6.4.0`, `6.5.0`, `6.6.0`, `6.6.1`, plus source controls), retained intermediate negative controls (`5.0.1`, `5.9.9`, `6.3.0`, `6.4.1`, `6.5.1`), and new `6.6.3`, `6.6.2-preview.1`, `6.6.2+build.1`, and `6.6.2.0` refusals.
3. Build and run `Hexalith.Parties.UI.Tests`, `Hexalith.Parties.AdminPortal.Tests`, and `Hexalith.Parties.ConsumerPortal.Tests` in package-mode Release (`6.6.2`), verifying previously compiled-out shared-UI and reconciliation tests execute and pass without skips.
4. Run `python3 tests/Hexalith.Parties.UI.Tests/verify-restored-assets.py` from the repository root.
5. In `tests/e2e`, run `npm run test:config` (verifying exact `6.6.2` accepted, retained exact `5.0.0`–`6.6.1` controls, retained intermediate refusals including `6.0.2`, `6.3.0`, `6.4.1`, `6.5.1`, and new `6.6.3` / `6.6.2-beta.1` / `6.6.2+foreign` refusals), `npm run typecheck`, and `CI=true npm run test:ui -- --retries=0` against the built `6.6.2` Release UI host, confirming exact served-vs-restored SHA-256 matches for `fc-focus.js`, `fc-keyboard.js`, `fc-download.js`, and `fc-shell.css` and zero accessibility or portal regressions.
6. Record the revision, evaluated versions, before/after test counts, served asset SHA-256 digests, and independent review findings in `_bmad-output/backlog/bug-frontcomposer-6-6-2-fails-ui-qualification-result.md`.

## References

- parent — none
- Scope — _bmad-output/initiative-parties/initiative-parties.md, Separate qualification gaps
- UX design — _bmad-output/initiative-parties/ux-parties-2026-06-09/DESIGN.md, Colors
- UX experience — _bmad-output/initiative-parties/ux-parties-2026-06-09/EXPERIENCE.md, Foundation and Accessibility Floor
- Accessibility contract — docs/accessibility.md, Shell Primitives
- CI & browser gate — docs/ci.md, Local verification
- Build & test guide — docs/development-guide.md, 4. Test and FrontComposer shared UI qualification
- Test harness — tests/README.md, Published FrontComposer UI qualification (DW-91/100/101/102/112)

## Notes

- Decision: 2027-01-02 — Prioritized as the sole unblocked P1 Parties ticket before parking Parties until Bugs #19 and #14 unblock.
- P1 severity because the delivered package catalog breaks the blocking UI/accessibility browser gate with no package-mode workaround.
- Medium risk because admitting an unqualified FrontComposer package or unverified shell script could silently break WCAG 2.2 AA focus, keyboard, or reconciliation behavior, while zero `Contracts.UI` API changes occurred in `6.6.2`.
- Keep exact-version admission only: no blanket allowlist expansion, no Epic 8 Story 8.9 UI consolidation or fallback retirement, no `FcEntityPicker<T>` work, and no edits to `Hexalith.CiCd`-owned files or `references/Hexalith.Builds`.
- Keep `Parties:FrontComposer:UseSharedUiPrimitives` defaulting to `false` for local rollback, and do not modify unmapped standalone fallback defaults outside package mode unless separately authorized.
