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

`Hexalith.Builds v6.28.0` (delivered on `origin/main` `1a999052`) advances the centralized package catalog from EventStore `8.2.0` to `8.2.2` (`8661a6bb00d325b47e5790bdee3bf254c1a3d1ea`). On `origin/main` `1a999052`, package-mode builds leave EventStore `8.2.2` unqualified, omitting EventStore 8 pipeline, JWT inventory, and callback-retirement capabilities and failing private native Admin UI preparation before compilation. On local `main`, unpushed commit `949c233a` added `8.2.2` to build targets and scripts without qualifying the delivered native Admin UI checkout against `8.2.2`, without adding `8.2.1`/`8.2.3`/`8.2.2-*` native refusal or full catalog-vs-override conflict controls, and without recording executed qualification evidence. Qualify exact EventStore `8.2.2` end to end in package mode while keeping unqualified versions refused and preserving all retained `4.2.0`–`8.2.0` controls.

## Reproduction

Verified on Linux with .NET SDK `11.0.101` on 2 January 2027 against `origin/main` `1a999052` (using a disposable temp copy) and local `HEAD` `768dfa09`:

1. **Private native Admin UI preparation on `origin/main` `1a999052` (`--version 8.2.2`):**

   Running `prepare-native-admin-ui-artifact.py` from `1a999052` with `--configuration Release --version 8.2.2 --target-framework net11.0` exited `1` with verbatim error:

   ```text
   Private native Admin UI qualification failed: The mapped private native UI boundary requires an exact SDK version from 4.2.0, 5.4.0, 5.5.2, 5.6.0, 5.8.0, 6.0.0, 7.0.1, 7.1.0, 7.2.0, 7.4.0, 7.5.0, 7.5.1, 7.6.0, 7.7.0, 8.0.0, 8.2.0, got '8.2.2'
   ```

   Expected: exit `0` with all five published `8.2.2` SDK archives authenticated.

2. **MSBuild capability evaluation on `origin/main` `1a999052` (`EventStore 8.2.2`):**

   Evaluating `1a999052` build targets with `HexalithEventStoreFromSource=false` and `HexalithEventStoreVersion=8.2.2` produced:
   - Catalog selection (`HexalithCatalogEventStoreVersion=8.2.2`): `"DefineConstants": ";HEXALITH_EVENTSTORE_CATALOG_API;HEXALITH_EVENTSTORE_QUERY_SELECTOR_BINDINGS;HEXALITH_EVENTSTORE_CATALOG_HOSTS"` — omits `HEXALITH_EVENTSTORE_REQUEST_PIPELINE`, `HEXALITH_EVENTSTORE_JWT_INVENTORY`, and `HEXALITH_EVENTSTORE_RETIRED_PROJECTION_CALLBACK`.
   - Caller override (`HexalithCatalogEventStoreVersion=""`): `"DefineConstants": ""` — omits all EventStore capabilities.

   Expected: both paths enable the EventStore 8 request pipeline, JWT inventory, retired projection callback, and all four catalog capabilities.

3. **Incomplete native UI and matrix coverage on local `HEAD` `768dfa09` (inheriting unpushed `949c233a`):**

   - Delivered-owner native Admin UI qualification still authenticates only `8.2.0` and never qualifies `8.2.2`.
   - Explicit empty-mode clean hosted rebuild still tests only `8.2.0` and never exercises explicit `8.2.2`.
   - Unqualified native-artifact pre-compiler refusal cases contain no `8.2.1`, `8.2.3`, `8.2.2-preview.1`, `8.2.2+foreign`, or `8.2.2.0` entries.
   - Package-mode capability and selection matrices omit `8.2.1` and `8.2.3` negative controls and omit conflicting catalog-identity rows for `8.2.2` matching the `8.2.0` matrix.
   - No verification receipt exists for EventStore `8.2.2`.

## Cause Hypothesis

`Hexalith.Builds v6.28.0` moved `HexalithEventStoreVersion` from `8.2.0` to `8.2.2` (upstream delta [`v8.2.0...v8.2.2`](https://github.com/Hexalith/Hexalith.EventStore/compare/v8.2.0...v8.2.2), including gateway client HTTP status/retry hints and server current-binding checks during admission and replay). Exact-version qualification gates on `origin/main` stop at `8.2.0`, and the partial allowlist edit in unpushed local `949c233a` did not complete native-artifact qualification, full `8.2.2` negative/conflict controls, or executed verification evidence.

## Acceptance Criteria

- **BUG-01** WHEN the Parties package-mode Release build evaluates the delivered `Hexalith.Builds v6.28.0` catalog (`EventStore 8.2.2`) without an SDK override, the build shall compile the Parties host and test projects with zero warnings and zero errors under all-level NuGet audit (`low`).
- **BUG-02** WHEN package-mode Release evaluation selects `EventStore 8.2.2` via the delivered catalog, the Parties build shall enable the EventStore 8 request pipeline, JWT inventory, retired projection callback, query selector bindings, catalog API, catalog hosts, and cancellable projection capabilities.
- **BUG-03** WHEN package-mode Release evaluation selects exact `EventStore 8.2.2` via a caller override, the Parties build shall enable all seven EventStore package capabilities while retaining an absent or conflicting catalog identity.
- **BUG-04** IF a package-mode build selects an unqualified EventStore version (`8.2.1`, `8.2.3`, `8.2.2-preview.1`, `8.2.2+foreign`, or `8.2.2.0`), THEN the Parties build shall leave the EventStore 8 request pipeline, JWT inventory, and retired projection callback capabilities disabled.
- **BUG-05** WHEN the gateway routing test suite runs on catalog `8.2.2`, explicit `8.2.2`, and standalone fallback (`8.0.0`) builds, the suite shall pass all routing cases without skips.
- **BUG-06** WHEN private native Admin UI preparation qualifies the delivered EventStore owner checkout against exact `8.2.2`, the verifier shall authenticate all five published `8.2.2` SDK archives (`Admin.Abstractions`, `Client`, `Contracts`, `ServiceDefaults`, `SignalR`) against restored and deployed artifacts.
- **BUG-07** IF an evaluated native Admin UI input changes after completed `8.2.2` qualification, THEN the runtime cohort verifier shall reject the prepared manifest with a non-zero exit code.
- **BUG-08** WHEN clean hosted native Admin UI rebuild runs in catalog `package` mode and explicit `8.2.2` empty mode, the build shall exit `0` under warnings as errors.
- **BUG-09** WHEN clean hosted native Admin UI rebuild completes for `8.2.2`, the test host output shall match the authenticated native owner binary byte-for-byte and bind FrontComposer `Contracts`, `Contracts.UI`, and `Shell` as packages.
- **BUG-10** IF private native Admin UI preparation receives an unqualified EventStore version (`8.2.1`, `8.2.3`, `8.2.2-preview.1`, `8.2.2+foreign`, or `8.2.2.0`), THEN preparation shall exit `1` before invoking `dotnet`.
- **BUG-11** IF private native Admin UI preparation rejects an unqualified EventStore version (`8.2.1`, `8.2.3`, `8.2.2-preview.1`, `8.2.2+foreign`, or `8.2.2.0`), THEN preparation shall remove pre-existing manifest and target markers.
- **BUG-12** WHEN the projection transport, authentication composition, gateway security, process endpoint, health endpoint, and external runtime graph suites run on the `8.2.2` package-mode Release build, each suite shall pass all cases without skips.
- **BUG-13** WHEN all retained EventStore SDK control suites (`4.2.0`–`8.2.0` historical and current native artifacts, explicit `8.2.0` hosted rebuild, older SDK matrix controls, and standalone `8.0.0` fallback) execute, each suite shall pass all cases without skips.
- **BUG-14** WHEN the new `8.2.2` capability-matrix and native-artifact regression checks run against the unqualified `origin/main` `1a999052` targets and native preparer, the regression checks shall fail before the fix and pass afterward without skips.
- **BUG-15** IF the evaluated revision already satisfies `BUG-01` through `BUG-13` with no product or test edits required, THEN the implementer shall record reproducible no-change proof in `_bmad-output/backlog/bug-eventstore-8-2-2-lacks-package-qualification-result.md` without editing product files or this ticket file (superseding `BUG-14`).

## Verification

Run verification on Linux with .NET SDK `11.0.101` inside `run-with-temp` (`$TMPDIR` isolation) and filter single test classes with `--filter-class` (or direct xUnit v3 `-class`), never classic `dotnet test --filter`:

1. Build `src/Hexalith.Parties/Hexalith.Parties.csproj`, `src/Hexalith.Parties.UI/Hexalith.Parties.UI.csproj`, `tests/Hexalith.Parties.Tests/Hexalith.Parties.Tests.csproj`, `tests/Hexalith.Parties.Ci.Tests/Hexalith.Parties.Ci.Tests.csproj`, and `tests/Hexalith.Parties.UI.Tests/Hexalith.Parties.UI.Tests.csproj` in package-mode Release with `-c Release --no-incremental -p:HexalithSourceMappingMode=package -p:HexalithSourceMappingApplies=true -p:UseHexalithProjectReferences=false -p:UseNuGetDeps=true -p:NuGetAudit=true -p:NuGetAuditMode=all -p:NuGetAuditLevel=low -warnaserror`, confirming effective `HexalithEventStoreVersion=8.2.2` (`0` warnings, `0` errors).
2. Run `Hexalith.Parties.Tests.Gateway.EventStoreGatewayRoutingTests` on catalog `8.2.2`, explicit `-p:HexalithEventStoreVersion=8.2.2`, and standalone fallback (`8.0.0`) builds, confirming full pass counts with zero skips.
3. Run `Hexalith.Parties.Ci.Tests.AspireRuntimePreparationTests` (including `8.2.1` and `8.2.3` refusals and full `8.2.2` catalog-vs-override conflict rows) and `Hexalith.Parties.Ci.Tests.NativeAdminUiBuildProfileTests` (including `8.2.2` five-archive authentication, post-build drift rejection, clean hosted rebuild in `package`, explicit `8.2.2`, and retained explicit `8.2.0` modes, `8.2.1`/`8.2.3`/`8.2.2-preview.1`/`8.2.2+foreign`/`8.2.2.0` pre-compiler refusals, and all retained `4.2.0`–`8.2.0` controls).
4. Run `Hexalith.Parties.UI.Tests.ProjectionTransportPackageTests`, `Hexalith.Parties.Tests.Gateway.PartiesDomainServiceSecurityTests`, `Hexalith.Parties.Tests.Gateway.PartiesProcessEndpointTests`, `Hexalith.Parties.Tests.HealthChecks.HealthEndpointIntegrationTests`, `Hexalith.Parties.Tests.FitnessTests.ExternalRuntimeGraphTests`, and `PartiesAuthenticationCompositionTests` on the `8.2.2` package-mode Release build with zero skips.
5. Verify `bash scripts/check-no-warning-override.sh`, `git diff --check`, and independent SHA-256 + repository commit (`8661a6bb00d325b47e5790bdee3bf254c1a3d1ea`) provenance for all five published `Hexalith.EventStore.*` `8.2.2` archives.
6. Record revisions, evaluated versions, five-archive SHA-256 digests, before/after test counts, independent high-depth review findings, and `NOT VERIFIED` boundaries in `_bmad-output/backlog/bug-eventstore-8-2-2-lacks-package-qualification-result.md`.

## References

- parent — none
- Scope — _bmad-output/initiative-parties/initiative-parties.md, Package compatibility order
- Verification rules — _bmad-output/initiative-parties/initiative-parties.md, Compatibility verification
- Prior SDK qualification — _bmad-output/backlog/bug-package-build-fails-with-eventstore-8-2-0.md, Acceptance criteria
- Prior SDK receipt — _bmad-output/backlog/bug-package-build-fails-with-eventstore-8-2-0-result.md, Verification & AC Proof
- Package-mode selection baseline — _bmad-output/backlog/story-verify-eventstore-sdk-selection-in-package-mode.md, Verification
- CI boundary & local checks — docs/ci.md, Product boundary
- Build & test guide — docs/development-guide.md, 2. Build

## Notes

- Decision: 2027-01-02 — Opened as the single next unblocked P1 Parties ticket after accepting Bug #20 and reconciling against `origin/main` `1a999052` (`Hexalith.Builds v6.28.0`).
- P1 severity because `origin/main` `1a999052` fails package compilation and native Admin UI preparation on `EventStore 8.2.2`, and local `949c233a` lacks native-artifact `8.2.2` controls and verification evidence.
- Medium risk because EventStore `8.2.0` → `8.2.2` carries gateway client HTTP status/retry hint changes and server current-binding admission/replay checks; exact-version admission must prove both positive compatibility and unqualified refusal.
- **Observed gap locations on local `HEAD` `768dfa09` (inheriting unpushed `949c233a`):**
  - `tests/Hexalith.Parties.Ci.Tests/NativeAdminUiBuildProfileTests.cs`: `MappedPackageArtifactQualifiesTheDeliveredOwner` (line 154) pins `8.2.0`; `RunCleanHostedPackageRebuild` (line 175) pins `8.2.0` in empty mode; `MappedPackageArtifactRejectsUnqualifiedSdkVersions` (`[InlineData]` lines 352–368, method lines 351–378) omits `8.2.1`, `8.2.3`, `8.2.2-preview.1`, `8.2.2+foreign`, and `8.2.2.0`.
  - `tests/Hexalith.Parties.Ci.Tests/AspireRuntimePreparationTests.cs`: omits `8.2.1` and `8.2.3` negative controls across the EventStore matrices and omits the seven `8.2.2` catalog-vs-override conflict rows matching the `8.2.0` matrix.
- **Baseline note:** Local `main` carries unpushed `949c233a` (partial `8.2.2` edits plus unapproved `Memories 4.7.0` toggle) and `2df87ca6` (unapproved `references/Hexalith.Platform` `v2.35.1` bump). Implement on the chosen baseline (either clean from `origin/main` `1a999052` per `Hexalith.CiCd` branch rules, or on top of current local `main` while explicitly bounding Bug #21's receipt to EventStore `8.2.2` only).
- **Guardrails & scope boundaries:**
  - Keep exact-version admission only (no wildcard or range expansion); keep unmapped standalone fallback `Directory.Packages.props` at `8.0.0` unless separately authorized.
  - Do not touch `Hexalith.CiCd`-owned files, `references/Hexalith.Builds`, `references/Hexalith.EventStore`, `references/Hexalith.Memories`, `references/Hexalith.Platform`, or `.gitlink-signoff.tsv`.
  - Preserve `EventStore 8.2.0` native-artifact and explicit hosted-rebuild controls alongside `8.2.2`.
  - Keep Bug #14's independent Platform `HXW011` managed-preparation hold, Bug #19's Memories `4.7.0` owner sign-off hold (do not credit `949c233a`'s unapproved `4.7.0` toggle as Bug #19 completion), Bug #18's hold on #19, Story #9's erasure hold (`PostShredDeliveryQualified=false`), and Epic 8 (`8.7`–`8.9`) holds unchanged.
  - The routine `6.27.1` → `6.28.0` module CLI and guide pin sync (`.config/dotnet-tools.json`, `README.md`, `docs/getting-started.md`, `docs/development-guide.md`) stays outside this ticket as a separate no-ticket mechanical sync per the 2026-12-26 board decision.
