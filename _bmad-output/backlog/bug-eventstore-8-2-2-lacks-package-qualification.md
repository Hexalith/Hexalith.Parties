---
id: 21
type: bug
title: "EventStore 8.2.2 lacks complete package and native UI qualification"
covers: []
invariants: []
context:
  - "_bmad-output/initiative-parties/initiative-parties.md"
  - "_bmad-output/backlog/bug-package-build-fails-with-eventstore-8-2-0.md"
  - "_bmad-output/backlog/bug-package-build-fails-with-eventstore-8-2-0-result.md"
  - "_bmad-output/backlog/story-verify-eventstore-sdk-selection-in-package-mode.md"
  - "docs/ci.md"
  - "docs/development-guide.md"
after: []
refined: true
hitl: false
risk: medium
severity: P1
---

# EventStore 8.2.2 lacks complete package and native UI qualification

## Description

`origin/main` `1a999052` delivered `Hexalith.Builds v6.28.0` (`50bc1e26`), which advances the centralized package catalog from EventStore `8.2.0` to `8.2.2` (`8661a6bb00d325b47e5790bdee3bf254c1a3d1ea`). On `origin/main` `1a999052`, package-mode builds leave EventStore `8.2.2` unqualified (omitting the EventStore 8 pipeline, JWT inventory, and retired-callback constants and refusing `8.2.2` in private native Admin UI preparation). Local unpushed commit `949c233a` added `8.2.2` to the MSBuild targets, native preparer allowlist, `AspireRuntimePreparationTests`, and `ProjectionTransportPackageTests`, but left `NativeAdminUiBuildProfileTests` pinned to `8.2.0` with no `8.2.2` native-artifact positive or negative controls, omitted adjacent unqualified `8.2.1` and `8.2.3` matrix controls, and recorded no EventStore `8.2.2` verification receipt. Qualify exact EventStore `8.2.2` end to end in package mode with full positive controls, negative refusals, five-archive native Admin UI authentication, gateway routing and transport regressions, and an independent high-depth verification receipt while preserving all retained older controls.

## Reproduction

Verified on Linux with .NET SDK `11.0.101` against `origin/main` `1a999052` and local `HEAD` `768dfa09` (inheriting unpushed `949c233a`):

1. Inspect `origin/main` `1a999052` EventStore package qualification:

   ```bash
   git show 1a999052:Directory.Build.targets | sed -n '1,6p'
   git show 1a999052:scripts/prepare-native-admin-ui-artifact.py | sed -n '10,16p'
   ```

   Actual output: `_PartiesQualifiedEventStore8` checks only `8.0.0` and `8.2.0`, and `QUALIFIED_SDK_VERSIONS` ends at `"8.2.0"`, while `references/Hexalith.Builds/Props/Directory.Packages.props` selects `HexalithEventStoreVersion=8.2.2`. Package-mode Release compilation of `Hexalith.Parties.Tests` and native Admin UI preparation fail for `8.2.2`.

2. Inspect `HEAD` `768dfa09` native Admin UI and SDK matrix qualification coverage:

   ```bash
   grep -n "8\.2\." tests/Hexalith.Parties.Ci.Tests/NativeAdminUiBuildProfileTests.cs \
     tests/Hexalith.Parties.Ci.Tests/AspireRuntimePreparationTests.cs
   ```

   Actual output:
   - `NativeAdminUiBuildProfileTests.MappedPackageArtifactQualifiesTheDeliveredOwner` (line 154) calls `VerifyNativeArtifact("8.2.0", historicalOwner: false)` and never authenticates the delivered `8.2.2` SDK archives (`Admin.Abstractions`, `Client`, `Contracts`, `ServiceDefaults`, `SignalR`).
   - `NativeAdminUiBuildProfileTests.RunCleanHostedPackageRebuild` (line 175) hardcodes `HexalithEventStoreVersion = "8.2.0"` for explicit empty-mode rebuilds instead of exercising `8.2.2`.
   - `NativeAdminUiBuildProfileTests.MappedPackageArtifactRejectsUnqualifiedSdkVersions` (lines 358–363) contains zero `8.2.1`, `8.2.3`, `8.2.2-preview.1`, `8.2.2+foreign`, or `8.2.2.0` refusal controls.
   - `AspireRuntimePreparationTests` omits `8.2.1` and `8.2.3` unqualified controls and catalog-vs-override conflict rows for `8.2.2` matching the `8.2.0` matrix (`("7.5.1", "8.2.2", "7.5.1", true)`, `("8.2.2", "7.5.1", null, true)`, `("8.2.2.0", null, null, false)`, `("8.2.2-preview.1", null, null, false)`, `("8.2.2", "8.2.2-preview.1", "8.2.2", false)`, `("8.2.2+foreign", null, null, false)`, `("8.2.2", "8.2.2+foreign", "8.2.2", false)`).
   - No `_bmad-output/backlog/bug-eventstore-8-2-2-lacks-package-qualification-result.md` verification receipt exists for `8.2.2`.

Expected behavior: exact `8.2.2` is qualified and proven across package-mode Release compilation, gateway routing, projection transport, SDK selection matrices, and five-archive native Admin UI artifact authentication, with complete `8.2.2` negative refusal controls and retained `8.2.0`/historical controls.

## Cause Hypothesis

`Hexalith.Builds v6.28.0` moved `HexalithEventStoreVersion` from `8.2.0` to `8.2.2` (14 upstream commits including gateway error HTTP status/retry hints in `Hexalith.EventStore.Client` and current-binding checks during admission/replay in `Hexalith.EventStore.Server`). Exact-version admission gates on `origin/main` stop at `8.2.0`, and the partial allowlist addition in local `949c233a` updated MSBuild/script strings without updating native-artifact verification, complete `8.2.2` matrix controls, or recording executed qualification proof.

## Acceptance Criteria

- **BUG-01** WHEN package-mode Release builds evaluate the delivered `Hexalith.Builds v6.28.0` catalog (`EventStore 8.2.2`) without an SDK override, the Parties test and host projects shall compile with zero warnings and zero errors under all-level NuGet audit (`low`).
- **BUG-02** WHEN package-mode Release builds evaluate exact `EventStore 8.2.2`, the Parties build shall enable the EventStore 8 request pipeline, JWT inventory, retired projection callback, query selector bindings, catalog API, catalog hosts, and cancellable projection capabilities.
- **BUG-03** WHEN `EventStoreGatewayRoutingTests` executes on catalog `8.2.2`, explicit `8.2.2`, and standalone fallback builds, every routing case shall pass without skips.
- **BUG-04** WHEN the EventStore SDK selection matrix distinguishes catalog defaults from caller overrides for `8.2.2`, the matrix shall verify exact `8.2.2` admission, conflicting catalog-identity overrides, and refusal of `8.2.1`, `8.2.3`, `8.2.2-preview.1`, `8.2.2+foreign`, and `8.2.2.0`.
- **BUG-05** WHEN private native Admin UI preparation qualifies the delivered EventStore owner against exact `8.2.2`, the verifier shall authenticate all five published `8.2.2` SDK archives (`Admin.Abstractions`, `Client`, `Contracts`, `ServiceDefaults`, `SignalR`) and reject post-build input drift.
- **BUG-06** WHEN private native Admin UI clean hosted rebuild runs in both catalog `package` mode and explicit `8.2.2` empty mode, the rebuild shall exit `0` with warnings as errors and match the authenticated native owner binary and FrontComposer package identities.
- **BUG-07** IF private native Admin UI preparation receives an unqualified EventStore version (`8.2.1`, `8.2.3`, `8.2.2-preview.1`, `8.2.2+foreign`, or `8.2.2.0`), THEN preparation shall exit `1` before invoking `dotnet` and remove stale manifest and target markers.
- **BUG-08** WHEN projection transport, authentication composition, health, and gateway security suites execute against the `8.2.2` package-mode Release build, every test shall pass without skips.
- **BUG-09** WHEN all retained EventStore SDK controls (`4.2.0`–`8.2.0` historical and current native controls, older matrix controls, and standalone fallback `8.0.0` controls) execute, every retained control shall pass without skips or weakened assertions.
- **BUG-10** IF the current revision already satisfies `BUG-01` through `BUG-09` with no product or test edits needed, THEN the implementer shall record reproducible no-change proof in `_bmad-output/backlog/bug-eventstore-8-2-2-lacks-package-qualification-result.md` without editing product files or this ticket file.

## Verification

1. Build `Hexalith.Parties.Tests` and `Hexalith.Parties.Ci.Tests` in package-mode Release with `-c Release --no-incremental -p:HexalithSourceMappingMode=package -p:HexalithSourceMappingApplies=true -p:UseHexalithProjectReferences=false -p:UseNuGetDeps=true -p:NuGetAudit=true -p:NuGetAuditMode=all -p:NuGetAuditLevel=low -warnaserror`, confirming effective `HexalithEventStoreVersion=8.2.2` (`0` warnings, `0` errors).
2. Run `EventStoreGatewayRoutingTests` against catalog `8.2.2`, explicit `-p:HexalithEventStoreVersion=8.2.2`, and standalone fallback (`8.0.0`) builds, confirming identical full pass counts with zero skips.
3. Run `AspireRuntimePreparationTests` and `NativeAdminUiBuildProfileTests` (including delivered `8.2.2` five-archive verification, clean hosted rebuild in `package` and explicit `8.2.2` modes, post-build drift rejection, and `8.2.1` / `8.2.3` / `8.2.2-preview.1` / `8.2.2+foreign` / `8.2.2.0` pre-compiler refusal controls, plus all retained `4.2.0`–`8.2.0` controls).
4. Run `ProjectionTransportPackageTests`, `PartiesAuthenticationCompositionTests`, `PartiesDomainServiceSecurityTests`, `PartiesProcessEndpointTests`, `HealthEndpointIntegrationTests`, and `ExternalRuntimeGraphTests` on the `8.2.2` package-mode Release build with zero skips.
5. Verify `bash scripts/check-no-warning-override.sh`, `git diff --check`, and independent five-archive SHA-256 and repository commit (`8661a6bb00d325b47e5790bdee3bf254c1a3d1ea`) provenance for published `Hexalith.EventStore.*` `8.2.2` packages.
6. Record exact revisions, effective versions, five-archive SHA-256 digests, before/after test counts, independent high-depth review findings, and `NOT VERIFIED` boundaries in `_bmad-output/backlog/bug-eventstore-8-2-2-lacks-package-qualification-result.md`.

## References

- parent — none
- Scope — _bmad-output/initiative-parties/initiative-parties.md, Package compatibility order
- Prior SDK qualification — _bmad-output/backlog/bug-package-build-fails-with-eventstore-8-2-0.md, Acceptance criteria
- Prior SDK receipt — _bmad-output/backlog/bug-package-build-fails-with-eventstore-8-2-0-result.md, Verification & AC Proof
- Package-mode selection baseline — _bmad-output/backlog/story-verify-eventstore-sdk-selection-in-package-mode.md, Verification
- CI boundary — docs/ci.md, Product boundary
- Build & test guide — docs/development-guide.md, 2. Build

## Notes

- Decision: 2027-01-02 — Opened as the single next unblocked P1 Parties ticket after accepting Bug #20 and reconciling against `origin/main` `1a999052` (`Hexalith.Builds v6.28.0`).
- P1 severity because `origin/main` `1a999052` fails package compilation and native Admin UI preparation on `EventStore 8.2.2`, and local `949c233a` lacks native-artifact `8.2.2` controls and verification evidence.
- Medium risk because EventStore `8.2.0` → `8.2.2` includes gateway error HTTP status/retry hint changes and server current-binding admission/replay checks; exact-version admission must prove both positive compatibility and unqualified refusal.
- **Guardrails & scope boundaries:**
  - Keep exact-version admission only (no wildcard or range expansion); keep unmapped standalone fallback `Directory.Packages.props` at `8.0.0` unless separately authorized.
  - Do not touch `Hexalith.CiCd`-owned files, `references/Hexalith.Builds`, `references/Hexalith.EventStore`, `references/Hexalith.Memories`, `references/Hexalith.Platform`, or `.gitlink-signoff.tsv`.
  - Keep Bug #14's independent Platform `HXW011` managed-preparation hold, Bug #19's Memories `4.7.0` owner sign-off hold (do not credit `949c233a`'s unapproved `4.7.0` toggle as Bug #19 completion), Bug #18's hold on #19, Story #9's erasure hold (`PostShredDeliveryQualified=false`), and Epic 8 (`8.7`–`8.9`) holds unchanged.
  - The routine `6.27.1` → `6.28.0` module CLI and guide pin sync (`.config/dotnet-tools.json`, `README.md`, `docs/getting-started.md`, `docs/development-guide.md`) is tracked outside this ticket as a separate no-ticket mechanical sync per the 2026-12-26 board decision.
  - Preserve `EventStore` `8.2.0` native-artifact and matrix controls alongside `8.2.2` so regressions on `8.2.0` remain detectable.
