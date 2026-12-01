---
title: 'EXT-PARTIES-1 Live qualification blocker reconciliation (2026-12-01)'
type: 'chore'
created: '2026-12-01'
status: 'done'
route: 'dispatch'
baseline_commit: '10a4fc05197f6b7ec7df885b0916dfc2fe3f9d7c'
review_loop_iteration: 0
context:
  - '_bmad-output/planning-artifacts/actor-history-retention-policy-v1.md'
  - '_bmad-output/planning-artifacts/adr-consumer-party-id-binding.md'
  - 'docs/implementation/ext-parties-1-readiness-2026-11-08/README.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** `EXT-PARTIES-1` remains `Committed` and unavailable at commit `56cb4401c4179d431385ad3d931fefa402e4fc5a` (`2026-10-08`), blocking Agents Story 5.4 and `RQ-1`. Fresh inspection on `2026-12-01` confirms the precondition (*after the required Platform custody/host bindings exist*) is unmet: `Hexalith.Platform` (`bc1331b5`) has no production `IIdentityHistoryCustody` provider or Parties host binding, cluster `192.168.1.30` hosts zero Parties workloads, and `owner-inputs.md` / `owner-decisions.json` retain all live runtime references as `Pending` / `null`.

**Approach:** Apply **Option A** (human decision `2026-12-01`: *"apply recommended"*). Keep `src/Hexalith.Parties/` and `eng/verify-ext-parties-1.ps1 -Mode Live` strictly fail-closed, run focused Parties identity and verifier checks on current `HEAD` (`10a4fc05`), and record a single concise dated blocker reconciliation at `docs/implementation/ext-parties-1-readiness-2026-12-01.md` without fabricating custody bindings, speculative Live runner code, or `Available` claims.

## Boundaries & Constraints

**Always:**
- Preserve Branch B Organization provisioning by immutable tenant/id (`AgentPartyIdMapping`), pure historical folds, and `Parties:Identity` (`party-actor-retention-v1`, `365.00:00:00`, `binding-effective-at`, exclusive expiry, purpose `party-actor-history-v1`).
- Keep `AddParties` fail-closed when host-supplied `IIdentityHistoryCustody` or `IRetainedIdentityHistoryReader` is absent (`MissingHostRegistrations_FailClosed`).
- Keep Consumer UI login aliases (`Issuer`/`Subject`) isolated from `Contracts`, `Domain`, `Projections`, and `accesscontrol.parties.yaml`.
- Keep `eng/verify-ext-parties-1.ps1` exclusive `.ext-parties-1-attempt` reservation, Local source-graph checks, and fail-closed Live gating intact.
- Preserve all historical receipts, ledgers, and pre-existing `docs/implementation/ext-parties-1-*` evidence unchanged.

**Never:**
- Modify `src/`, `eng/verify-ext-parties-1.ps1`, `eng/verify-ext-parties-history-readiness.ps1`, or `../agents/_bmad-output/planning-artifacts/external-dependency-register.md`.
- Register a fake, dev, or in-memory `IIdentityHistoryCustody` / `IRetainedIdentityHistoryReader` in `src/Hexalith.Parties/`.
- Claim `Available`, emit passing Live Level 4 evidence, or draft a fabricated replacement target/command packet without real installed Platform custody/host bindings.
- Treat generic OpenBao key deletion or generic restore as irreversible all-copy erasure or actor-history non-revival proof.
- Commit bulk diagnostic archives or temporary `/tmp` outputs into the repository.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Live gate check (`-Mode Live`) | Unset `EXT_PARTIES_*` env vars, fresh `/tmp` evidence dir | Creates `.ext-parties-1-attempt` and `live-gate.txt` naming missing live inputs; exits `1` | Fail closed; never contacts unverified endpoints |
| Verifier harness regression (`ExtPartiesVerifierEvidenceTests`) | Built `Hexalith.Parties.Ci.Tests` assembly | All attempt-exclusivity, source-graph, and Live-refusal tests pass | Non-zero exit or skipped test blocks completion |
| Persisted P-01–P-10 & fail-closed DI (`PartyIdentityPersistedVerifierTests`) | Built `Hexalith.Parties.IntegrationTests` assembly | `MissingHostRegistrations_FailClosed`, `P01`–`P10`, and post-expiry fail-closed test pass | Non-zero exit or skipped test blocks completion |
| Optional Local source-graph probe (`-Mode Local`) | Fresh `/tmp` evidence dir against `../eventstore` and `../platform` | Either all 13 Local lanes pass or exact source-graph precondition refusal is recorded verbatim | Never bypass or weaken `-Mode Local` source-graph enforcement |

</frozen-after-approval>

## Code Map

- `src/Hexalith.Parties/Program.cs` (L16–L86) -- Host startup; wires `AddParties` and `IAuthoritativeEventStreamReader`, omits `IIdentityHistoryCustody` and `IRetainedIdentityHistoryReader` (do not modify).
- `src/Hexalith.Parties/Extensions/PartiesServiceCollectionExtensions.cs` (L47–L160) -- Fail-closed DI registration for `PartyIdentityOptions`, `IPartyIdentityAuthority`, `PartyIdentityQueryService`, `PartyDomainProcessor` (do not modify).
- `src/Hexalith.Parties/appsettings.json` -- Configures `Parties:Identity` (`party-actor-retention-v1`, `365.00:00:00`, `binding-effective-at`) (do not modify).
- `eng/verify-ext-parties-1.ps1` (L1–L155) -- Verifier orchestrator: `-Mode Local` (13 lanes), `-Mode LiveReadiness`, `-Mode Live` (fail-closed gate) (do not modify).
- `tests/Hexalith.Parties.Ci.Tests/ExtPartiesVerifierEvidenceTests.cs` -- Pins verifier attempt exclusivity, Local source-graph checks, and Live refusal.
- `tests/Hexalith.Parties.IntegrationTests/Identity/PartyIdentityPersistedVerifierTests.cs` -- Local persisted P-01–P-10 suite + `MissingHostRegistrations_FailClosed`.
- `docs/implementation/ext-parties-1-readiness-2026-11-08/README.md` -- Prior readiness baseline (preserve unchanged; reference from new report).
- `../platform/src/Hexalith.Platform.Custody/PlatformCustodyServiceCollectionExtensions.cs` (L20–L21) -- Only registers `IdentityHistoryCleanup` with optional `GetService<IIdentityHistoryCustody>()`.
- `../platform/docs/implementation/story-5-4-coupled-delivery-2026-10-25/owner-decisions.json` -- `installationAuthorized: false`, `qualificationAuthorized: false`, `dependencyAvailable: false`; `D2`–`D9` still `null`.

## Tasks & Acceptance

**Execution:**
- [x] `tests/Hexalith.Parties.Ci.Tests/Hexalith.Parties.Ci.Tests.csproj` -- Build and run `ExtPartiesVerifierEvidenceTests` via direct xUnit v3 assembly invocation (`-class *ExtPartiesVerifierEvidenceTests`) -- Prove verifier exclusivity, source-graph, and Live-refusal invariants remain green on `HEAD` `10a4fc05`.
- [x] `tests/Hexalith.Parties.IntegrationTests/Hexalith.Parties.IntegrationTests.csproj` -- Build and run `PartyIdentityPersistedVerifierTests` via direct xUnit v3 assembly invocation (`-class *PartyIdentityPersistedVerifierTests`) -- Prove persisted P-01–P-10, Branch B, 365-day policy, and `MissingHostRegistrations_FailClosed` remain green on `HEAD` `10a4fc05`.
- [x] `eng/verify-ext-parties-1.ps1` -- Execute `-Mode Live` against a fresh `/tmp` directory (and probe `-Mode Local` status without altering the script) -- Capture fresh `2026-12-01` fail-closed Live gate evidence (`live-gate.txt`, exit `1`) and exact Local lane/source-graph status.
- [x] `docs/implementation/ext-parties-1-readiness-2026-12-01.md` -- Create one concise dated readiness/blocker reconciliation report -- Record exact verified repo `HEAD`s (`parties` `10a4fc05`, `platform` `bc1331b5`, `eventstore` `27ff317a2`, `agents` `6a7485e`), cluster `192.168.1.30` observation, unmet Platform/owner prerequisites, fresh test results, and exact next upstream actions before `-Mode Live` can be implemented or run.

**Acceptance Criteria:**
- Given `Hexalith.Platform` lacks production `IIdentityHistoryCustody` and Parties host bindings on `2026-12-01`, when verification completes, then `ExtPartiesVerifierEvidenceTests` and `PartyIdentityPersistedVerifierTests` pass with zero failures/skips and `eng/verify-ext-parties-1.ps1 -Mode Live` exits `1` with `live-gate.txt`.
- Given the human decision to apply Option A, when `docs/implementation/ext-parties-1-readiness-2026-12-01.md` is written, then no files under `src/`, `eng/`, `../agents/`, or historical `docs/implementation/ext-parties-1-*` receipts are modified, and `EXT-PARTIES-1` remains accurately recorded as `Committed` (unavailable) at `56cb4401c4179d431385ad3d931fefa402e4fc5a`.

## Implementation Notes

- Executed on `2026-12-01` against `Hexalith.Parties` `HEAD` `10a4fc05197f6b7ec7df885b0916dfc2fe3f9d7c` (sibling checkouts verified at `platform` `001bec25` [ancestor `bc1331b5`], `eventstore` `c9098cd83` [ancestor `27ff317a2`], and `agents` `7ade069` [ancestor `6a7485e`]; none added production `IIdentityHistoryCustody`, `IRetainedIdentityHistoryReader`, or Parties host bindings).
- `ExtPartiesVerifierEvidenceTests`: 18/18 passed (0 errors/failed/skipped/not run, `73.353s`).
- `PartyIdentityPersistedVerifierTests`: 13/13 passed (0 errors/failed/skipped/not run, `1.050s`).
- `eng/verify-ext-parties-1.ps1 -Mode Live`: exited `1` with `.ext-parties-1-attempt` and `live-gate.txt` naming all 12 missing `EXT_PARTIES_*` inputs.
- `eng/verify-ext-parties-1.ps1 -Mode Local`: exited `1` before build (line 75) because `Hexalith.Parties` currently evaluates package references (`HexalithEventStoreVersion = 5.8.0`, `HexalithSourceMappingMode = ""`, `HexalithEventStoreFromSource = ""`).
- Wrote `docs/implementation/ext-parties-1-readiness-2026-12-01.md` (CRLF, verified relative links). Zero files under `src/`, `eng/`, `../agents/`, or pre-existing `docs/implementation/ext-parties-1-*` were modified.

## Spec Change Log

## Review Triage Log

| Finding | Source | Verdict | Route | Evidence |
| --- | --- | --- | --- | --- |
| BH-1 (`Code Map` L47–L160 anchor in spec) | `blind-hunter` | `low` | rejected (spec edit) | Verified true (`PartyIdentityOptions` L193, `IPartyIdentityAuthority` L195, `PartyIdentityQueryService` L203–L209, `CreatePartyDomainProcessor` L431–L441); rejected because fix edits this build's spec. |
| ECH-1 (`Code Map` L47–L160 anchor in spec) | `edge-case-hunter` | `low` | rejected (spec edit) | Same verified spec anchor inaccuracy as BH-1; rejected because fix edits this build's spec. |
| BH-2 (LF line endings in spec file) | `blind-hunter` | `low` | rejected (spec edit) | Verified spec file uses LF while `.editorconfig` specifies CRLF; rejected because fix edits this build's spec. |
| BH-3 (stale `../platform` HEAD, missing dirty status & `references/` pins) | `blind-hunter` | `medium` | `patch` | Verified `../platform` is `48560933950907204433377fb590fd4858aa01a7` (dirty, untracked `Hexalith.Platform.Agents.Host/`), `../eventstore` is dirty, `../agents` is clean, and `references/Hexalith.Platform` (`e1be7961`) / `references/Hexalith.EventStore` (`72f56708`) were omitted; `../platform/src` still has zero production `IIdentityHistoryCustody`/`IRetainedIdentityHistoryReader`. |
| ECH-2 (stale `../platform` HEAD `001bec25` vs `48560933`) | `edge-case-hunter` | `medium` | `patch` | Grouped with BH-3 (same root cause); audit report should record `48560933950907204433377fb590fd4858aa01a7` and worktree cleanliness. |
| ECH-3 (overbroad "zero Parties host composition" claim) | `edge-case-hunter` | `medium` | `patch` | Verified `../platform/src/Hexalith.Platform.Composition/PlatformServerBindings.cs:13` and `AgentsHostComposition.cs:42,292` wire `Hexalith.Parties` into Aspire composition; only production `IIdentityHistoryCustody`/`IRetainedIdentityHistoryReader` providers and installed cluster Parties bindings are absent. |
| BH-4 (omitted post-2026-11-08 `verify-readiness.py` 1/21 drift) | `blind-hunter` | `medium` | `patch` | Verified `python3 -B docs/implementation/ext-parties-1-readiness-2026-11-08/verify-readiness.py` passes 20/21 and flags 3 expected post-Nov-8 tracked changes (`PartyIdentityQueryService.cs`, `external-dependency-register.md`, `references/Hexalith.Platform/.../owner-decisions.json`). |
| BH-5 (missing `-Mode LiveReadiness` disposition & unset-env `-Mode Live` branch note) | `blind-hunter` | `low` | `patch` | Verified report omits that `-Mode LiveReadiness` was not run and `-Mode Live` exercised the missing-inputs branch (spec portion rejected per spec-edit rule). |
| BH-6 (Actions 1–2 alignment with `applied-direction.md`, `conditionalV2DesignDirectionApproved`, Branch B spec, `DEC-5.4-MVP-CUSTODY-2026-10-28`) | `blind-hunter` | `medium` | `patch` | Verified `owner-decisions.json` records `differentHumanDeputyAvailable: false`, `conditionalV2DesignDirectionApproved: true`, and single-contributor deferral; report should reflect these and link `spec-ext-parties-1-branch-b-authoritative-identity.md` and `DEC-5.4-MVP-CUSTODY-2026-10-28`. |
| BH-7 (ephemeral `/tmp` paths unmarked & `live-gate.txt` not quoted verbatim in report) | `blind-hunter` | `low` | `patch` | Verified report cites `/tmp` directories without marking them ephemeral session-local scratch paths or quoting `live-gate.txt` verbatim (spec portion rejected per spec-edit rule). |
| BH-8 (undisclosed unexecuted Parties & sibling Local lanes) | `blind-hunter` | `medium` | `patch` | Verified only 2 of 13 `eng/verify-ext-parties-1.ps1` lanes ran (`Ci.Tests`, `IntegrationTests`); remaining 11 lanes including `Hexalith.Parties.Tests` (covering `PartyIdentityQueryService.cs`) were not run and must be explicitly disclosed. |
| BH-9 (pod-only `kubectl` grep backing namespace/deployment/statefulset claim; missing K5/K6 caveat) | `blind-hunter` | `medium` | `patch` | Verified report cited pod-only grep for broader resources; broader `kubectl get namespaces,deployments,statefulsets,pods,services,ingresses,components.dapr.io -A --no-headers` returned zero `parties` matches; cite broader command and retain K5/K6 non-Kubernetes host-side caveat. |

## Verification

**Commands:**
- `dotnet build tests/Hexalith.Parties.Ci.Tests/Hexalith.Parties.Ci.Tests.csproj -c Debug -m:1` + invoke built assembly with `-class *ExtPartiesVerifierEvidenceTests` -- expected: all tests pass, 0 failed/skipped.
- `dotnet build tests/Hexalith.Parties.IntegrationTests/Hexalith.Parties.IntegrationTests.csproj -c Debug -m:1` + invoke built assembly with `-class *PartyIdentityPersistedVerifierTests` -- expected: all tests pass, 0 failed/skipped.
- `pwsh -NoProfile -File eng/verify-ext-parties-1.ps1 -Mode Live -EvidenceDirectory /tmp/ext-parties-1-live-20261201-<ts>` -- expected: exit code `1`, fresh `.ext-parties-1-attempt`, and `live-gate.txt` naming missing live inputs.
- `git status --short` -- expected: only the spec file and `docs/implementation/ext-parties-1-readiness-2026-12-01.md` added; zero unintended edits.
