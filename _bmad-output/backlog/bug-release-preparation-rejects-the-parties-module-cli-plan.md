---
title: 'Restore the Parties release tool identity'
type: bugfix
ticket: 5
created: '2026-12-20'
status: built
baseline_revision: '770a976d926ea759c149f84380d301f35edae790'
route: oneshot
route_source: auto
risk: medium
review: thorough
review_source: pinned
lenses_ran: [blind-hunter, edge-case-hunter, verification-gap, intent-alignment]
review_loop_iteration: 0
context:
  - _bmad-output/initiative-parties/sprint-change-proposal-2026-11-20/sprint-change-proposal-2026-11-20.md
  - docs/ci.md
  - docs/development-guide.md
  - docs/getting-started.md
  - README.md
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

[Bug #5](bug-release-preparation-rejects-the-parties-module-cli.md) covers BUG-01 through BUG-06. Stage 2 rejects the Parties CLI because its source differs from the accepted Builds delivery. Match the local tool and all three guides to that delivery. Preserve the CiCd perimeter and existing checks. Hosted package integration and deployment approval remain separate.

</frozen-after-approval>

## Implementation Notes

**Current result, 24 December 2026.** [The final candidate](#after-unit-runtime-fix-on-24-december-2026) passed managed Stage 2, after-unit runtime preparation and the shared local checker. HXW013 and the subsequent Tenants and Memories build failures are resolved locally. Hosted package integration and deployment acceptance remain open.

The manifest, README, both setup guide references and the development guide now select 6.23.2. The checksum URL follows the same Builds commit. The Dapr checksums are unchanged. Retained Aspirate 9.1.0, roll-forward settings and file line endings.

The initial 24 December resumption added only the approved Platform pointer and source-selection ledger row to the product patch. The release tag is a descendant of v2.26.0. The published source receipt links the [tuple run](https://github.com/Hexalith/Hexalith.Platform/actions/runs/51592016821) and [catalog run](https://github.com/Hexalith/Hexalith.Platform/actions/runs/51592016729). The archived tuple XML contains 536 passing tests. Its scope excludes Parties native acceptance.

## Plan Change Log

- 20 December 2026. Matched the four files to the then-current 6.22.4 delivery. The identity rejection cleared. Native preparation failed on the committed Platform snapshot.
- 21 December 2026. Rechecked after the Platform release. Parties main advanced to Builds 6.23.0. The [new hosted job](https://github.com/Hexalith/Hexalith.Parties/actions/runs/50679409873/job/156381328978) failed even before preparation because the private Admin UI build rejected the catalog SDK 7.5.0. Reproduced that failure and two transport timeouts. Qualified this exact SDK in Parties build tooling and regression tests following the previous 7.4.0 qualification. Kept all gitlinks and CiCd-owned files unchanged.
- 22 December 2026. Parties main advanced to Builds 6.23.1. Qualified the exact EventStore SDK 7.5.1 alongside the previously tested 7.5.0. [Hosted Stage 2](https://github.com/Hexalith/Hexalith.Parties/actions/runs/50780809298/job/156706443213) rejected 7.5.1 before native preparation. The corrected build reaches the Platform companion. A separate Platform candidate is available for upstream qualification.
- 24 December 2026. Parties main advanced to Builds 6.23.2. Updated the tool and guides again. Reproduced the remaining NU1903 in the Aspire helper and added a private, centrally versioned YamlDotNet reference. Verified the actual package dependency list. Updated the architecture table to 18.1.2 after the documentation test detected its stale value.
- 24 December 2026, resumed. The user approved [Platform v2.29.0](https://github.com/Hexalith/Hexalith.Platform/releases/tag/v2.29.0) at `37be3517a6367c7fa91737a6d1e7edea191af2a4`. Recorded `codex-agent` as validator following the prior Platform entries. [Declaration provenance](https://github.com/Hexalith/Hexalith.Platform/blob/37be3517a6367c7fa91737a6d1e7edea191af2a4/src/Hexalith.Platform.Composition/Declarations/provenance.json) matches the delivered Builds 6.23.2 catalog for EventStore 7.5.1, Tenants 8.2.4 and Folders 2.7.3. Preserved the Parties EventStore and Tenants source pins, which are separate from the SDK versions.
- 24 December 2026, follow-up. Forwarded the default Builds catalog selection for McpCli to Tenants. Removed the obsolete hosted source flag and restored the previously signed Memories host matching its published 4.2.0 libraries. Preserved the managed CLI, compatibility, YamlDotNet and guide changes.

## Review Triage Log

### Runtime follow-up review

- Resolved the high-priority finding below. The package-mode default import supplies McpCli 6.0.2 only when it selects the version. Tests exercise the actual Tenants target, explicit overrides and alternate catalogs. The mismatch control with catalog 6.0.1 still fails at the original guard. Source mode stays off.
- The next failure involved the Memories host at `6ddef1e4`, 96 commits beyond the library source. Its server expects types such as `ProjectionRevision` absent from 4.2.0. The official v4.2.0 tag, four package repository commits and the 17 December ledger entry agree on `0abff155ee1ec24ed24d49afc2cda6866c1be071`. Reused that existing signoff without adding a new one. See `memories.log` and `history/memories-failure.log`.
- Reviewed the runtime command, receipt checks, project references and managed ownership. Neither dependency source nor the hosted checks changed. The only gitlink changes against the shared base are Platform and Memories. The historical push-range check verified both. The shared checkout still has unrelated Builds and EventStore drift. Exclude both from any release candidate.


### Platform v2.29.0 review

All four lenses reviewed the cumulative change from the original baseline. The edge-case and verification reviewers found no gaps. The intent reviewer found that the full ticket reading fits. The following dispositions include the blind review and the limits identified by the intent reviewer.

- Medium, fixed. Git's submodule log format omitted the applicable gitlink hunk. Re-exported a full-index short-format patch and verified both patch and Git bundle reconstruction against the tested tree in `replay.log`.
- Medium, fixed. Bundled the raw receipt, both independent runner exports, before/after logs and replay files for handoff. Session links are local. The digest, commit and tree below identify the evidence outside this session.
- Low, fixed. Marked previous findings and the earlier regression table as historical. The runtime follow-up above resolves the later Tenants failure.
- Low, fixed. The guide check now compares complete tokens. Checked prerelease, metadata and fourth-component mismatches.
- Low, deferred. The pre-existing quick-start fitness test checks a nonempty pin. The independent verification here covers all four sites, including the development guide. Incorporating that into the permanent test is a follow-up.
- Medium, deferred. A future catalog-equal SDK can select broad capability flags while the private Admin UI and callback checks require explicit qualification. This pre-existing split fails closed at the native UI. The negative 7.5.2 cases cover an explicit override, not a future catalog. No general admission policy changed.
- Medium, verified. Ran the transport class separately with EventStore 7.5.0 and 7.5.1. Both restored the requested package and passed all three tests including stalled join and leave. See `transport.log`.
- Low, historical. The architecture paragraph explicitly describes earlier Builds versions. The current managed selection and unmapped fallback are distinguished in this qualification. Retained the historical example.
- False, ownership. The original baseline predates three upstream CiCd deliveries. `ownership.log` compares the actual candidate to its parent and shows identical protected trees, blobs and Builds gitlink.
- High, resolved in the follow-up. Reproduced the after-unit Tenants error with its project and package arguments on unmodified main as well as in the candidate hook. See `runtime-baseline.log`. No check was relaxed.
- Scope confirmed. SDK tests exercise compatibility. Restored provenance, full guide pins, audited Release output and native sealing are verified separately. Local evidence confers no hosted or deployment acceptance.

### Historical review before v2.29.0

Four lenses reviewed the 20 December patch and evidence. Two high, two medium, two low, zero false and zero unverified findings.

- High, deferred (blind review). Stage 2 still exits 2. Keep the ticket blocked pending compatible Platform and Builds releases.
- Medium, addressed (blind review). Added the native replay command and the observed declaration error below.
- Medium, addressed (blind review). Preserved the product patch, tree identity, log and reconstruction steps.
- Low, addressed (blind review). Included an executable four-site guide comparison within the approved scope.
- High, same blocker (intent review). The identity correction passes, but the missing prepared receipt prevents full acceptance.
- Low, addressed (intent review). The focused test checks a nonempty pin and two quick starts. The independent checks below cover actual versions, provenance and managed execution.

The edge-case and verification reviewers returned no findings.

The follow-up review covered the SDK qualification, guide pins and provenance. The native Admin UI still checks package origin and compiles the owner. Its tests qualify 7.5.0 and 7.5.1 and reject 7.5.2, prerelease and foreign metadata variants. The capability tests cover the callback, selector, transport and host flags. The SignalR tests require a replacement connection after cancellation on both SDKs. No warning, audit, test selection or authentication policy changed. The Aspire change retains the existing package boundary and audit settings. At that point BUG-03 remained open. The v2.29.0 qualification supersedes this assessment.

## Verification

- Compare `dotnet tool restore`, `dotnet tool list --local`, the CLI version and NuGet repository commit with the delivered tag and gitlink. Check each guide against the manifest.
- Run the pinned Stage 2 build in a disposable standalone copy using `python3 -I references/Hexalith.Builds/Github/lib/ci_pipeline.py --repository Hexalith/Hexalith.Parties --phase build`. Keep the audited Release build and the native receipt together. Compare with the [failed hosted job](https://github.com/Hexalith/Hexalith.Parties/actions/runs/50644224324/job/156271058573).
- Run the focused local-run documentation test and check the diff for ownership and whitespace.

The separate guide check ran from the module root with `python3 -B`.

```python
import json, re
from pathlib import Path
tool = json.loads(Path(".config/dotnet-tools.json").read_text())["tools"]["hexalith.builds.module.cli"]
for path, count in [("README.md", 1), ("docs/getting-started.md", 2), ("docs/development-guide.md", 1)]:
    versions = re.findall(r"module tool (?:\*\*)?(\d[^\s*]*?)(?:\*\*)?(?=\s|[.,](?:\s|$)|$)", Path(path).read_text())
    assert versions == [tool["version"]] * count, (path, versions)
    print(path, versions)
```

### After-unit runtime fix on 24 December 2026

[Final evidence archive](sandbox:/mnt/data/parties-runtime-final.zip) for local candidate `d87fe38d487cd5776c041b119298e825f7e7152e`, tree `100c530066f184d5c49e784a9dc84539520d6a78`. The 17-path patch and Git bundle independently reconstructed this tree on `4a35fe5b264928b27e9efd5f64ddaaced4559996`. See `ownership.log`, `gate.log` and `replay.log`. The shared checkout remains uncommitted. The planning files and unrelated drift are outside this candidate.

| Criterion | Final candidate |
| --- | --- |
| BUG-01 | Pass. Tool restore, list, CLI and package repository metadata match Builds 6.23.2 at `7077a301e6156e21f0f5fdf74d9cc3c6e8a2ac73`. Platform v2.29.0 pins that delivery. |
| BUG-02 | Pass. All four version references across three guides match the manifest. The checksum URL and Dapr blob checks passed in `audit.log`. |
| BUG-03 | Pass. Managed Stage 2 exited 0. Both exports match the [receipt](sandbox:/mnt/data/parties-runtime-final/receipt.json) SHA-256 `3256d8a5ff0435fc1ea92dab6dbceacf781ec4a6e03833d5763216ab4fa2cb5b`. Checked three profiles, 12 components and 1,804 files before cleanup. |
| BUG-04 | Pass. Standalone Release compiled with SDK 11.0.101, zero warnings and zero errors. All 42 restore records enabled audits for all dependencies at low severity. The four YamlDotNet resolutions remain 18.1.2. |
| BUG-05 | Pass. Compare `history/original-tools.log` and `history/original-hosted.log` (6.22.3, HXW009, exit 2), `history/prior-HXW013.log` (6.23.2, Platform v2.26.0, exit 2) and `tool.log`, `stage2.log`, `stage2.exit` (6.23.2, Platform v2.29.0, exit 0). |
| BUG-06 | Inapplicable. Remote main still resolved to the failing base above. See `base.log`. |

**After-unit runtime.** The same package-mode command recorded below exited 0 on a clean copy of this revision. The [completed Release manifest](sandbox:/mnt/data/parties-runtime-final/prepared.json) has SHA-256 `9543a567a61f8332134142d0baf8ff126c9699152ba7e24ac5090fd9a9c7902e`. The hook verified restored bytes against official packages. Independently checked all 11 project receipts and their references to 25 official archives. The manifest selects EventStore 7.5.1, Tenants 8.2.4, Memories 4.2.0, FrontComposer 6.6.0 and McpCli 6.0.2.

**Regression checks.** Module validation, declaration rendering, warning policy, 66 contract tests, 33 browser configuration tests, type checking, restored assets and 86 Chromium scenarios without retries passed. A single-project pack failed the 11-package count check. Packing the standalone solution under the managed mapping passed validation for all 11 packages. The Aspire package lists only Aspire.Hosting 17.0.1 and Hexalith.EventStore.Aspire 7.5.1.

**Shared checker.** `DOTNET_PROCESSOR_COUNT=6 python3 references/Hexalith.Builds/check.py` exited 0 in a fresh private Linux mount namespace. All 16 unit projects ran. Of 6,762 tests, 6,761 passed, zero failed and one retained its existing conditional skip for the staged SDK API. All 514 CI tests passed. The existing README length finding remains advisory. See `check-excerpt.log` and `unit-summary.log`.

Two verifier cases timed out on the WSL host. One child took 9.4 seconds to start before its deliberate 11-second delay under a 20-second deadline. PowerShell 7.6.2 started in under one second in the isolated filesystem. The six focused cases and the complete unfiltered checker passed there with the same deadlines. See `history/host-timeouts.log`, `timing.log`, `isolated-timing.log` and `focused.log`.

**Acceptance boundary.** Receipt files document the disposable builds. Hosted CI must prepare its own outputs and verify create, query, persisted events and cleanup. Deployment requires separate acceptance. No push or publication occurred.

### Platform v2.29.0 qualification on 24 December 2026

**Managed Stage 2 passed.** The [evidence archive](sandbox:/mnt/data/parties-229-qualification.zip) contains the [Stage 2 log](sandbox:/mnt/data/parties-229-qualification/stage2.log), exit status, runner exports, [native receipt](sandbox:/mnt/data/parties-229-qualification/receipt.json), [independent inventory check](sandbox:/mnt/data/parties-229-qualification/receipt-check.log), authorities and regression logs. These are local results. The receipt is evidence of preparation and cannot run tests after the disposable binaries are removed.

| Criterion | Current evidence |
| --- | --- |
| BUG-01 | Pass. Restore, local list, CLI and package repository metadata match Builds `6.23.2+7077a301e6156e21f0f5fdf74d9cc3c6e8a2ac73`. Both repositories pin that same tagged Builds commit. See `tool.log`, `refs.log`, `authority.json`. |
| BUG-02 | Pass. `check-inputs.py` checked all four mentions against the manifest and verified the checksum link and unchanged Dapr checksum blob. See `audit.log` and the 24 passing tests in `focused.log`. |
| BUG-03 | Pass. The official build command above returned 0. Builds requires a zero exit and prepared status from the native command before exporting the receipt. Both exports and the file agree on SHA-256 `ad678b4af73ccd91716e1c11a188b28345e4bb738451723024f761f70d037376`. Verified all 1,804 files in 12 components across `platform-package`, `lifecycle-package` and `attached-lifecycle-package` before cleanup. |
| BUG-04 | Pass. The same managed run compiled the standalone Release solution before native sealing with SDK 11.0.101, zero warnings and zero errors. All 42 restore records showed audits enabled, mode all, level low. All four YamlDotNet resolutions were 18.1.2. |
| BUG-05 | Pass. [Original failure](#original-failure) restored `6.22.3+651ce6b45ea853d3d03bb09c785396b861e60b2d` and exited 2 with HXW009. The preceding 6.23.2 run on v2.26.0 exited 2 with HXW013. The same CLI on v2.29.0 exited 0 with the receipt above. Compare `original-hosted.log`, `original-tools.log`, `prior-HXW013.log`, `stage2.log` and `stage2.exit`. |
| BUG-06 | Inapplicable. Remote main `4a35fe5b264928b27e9efd5f64ddaaced4559996` still pairs CLI 6.22.3 with Builds 6.23.2 and Platform 2.26.0. |

**Reproduction.** The clean detached candidate was `2a044370cbebd8bc4b6ad7566b57e6c6789b86c7`, tree `f74adf232be1a6c94f4c6e5b2d695ad853c8be61`, on that remote main. The archive's `candidate.patch` (SHA-256 `3bd818916ef2ba3b015edb02d033dfa08baa23f15ec8643aaa41e1c95acc0ce4`) matches all 13 product and ledger changes. Use a disposable standalone clone with the original GitHub origins and direct pins in `submodules.log`. For exact replay, fetch `candidate.bundle` into that disposable clone with `git fetch --no-recurse-submodules /path/to/candidate.bundle HEAD` and check out the verified candidate detached. The independent patch replay used `git apply --cached` on the base index and `git write-tree`. Run with private CLI home, NuGet caches, runner temp and fresh GitHub output and environment files. The digest identifies this run only. The shared checkout was left uncommitted. Its local Builds and EventStore drift and the planning files are excluded.

**Gitlink checks.** `bash scripts/gitlink-rc-gate.sh` returned 127 because the script was retired in `1fd20afc724b7a47d36d34f6824ec7da8d6db191`. Ran the unchanged script from parent `a1734f6723127452a883d6ae7149cffc50a37a41` in scratch. Worktree, diff and full SHA push-range modes passed for the isolated candidate. Only Platform advanced. In the shared checkout the historical check accepts Platform but reports the pre-existing unsigned Builds and EventStore drift. No CiCd files or Builds pointer changed relative to the delivery.

**Further checks.** Declaration validation, rendering, 66 observation and declaration tests, restored UI assets, 33 browser configuration tests, type checking, all 86 Chromium scenarios without retries, warning policy, commitlint and whitespace passed. An initial standalone pack invocation selected fallback EventStore 7.0.1 and failed. With the managed mapping, all 11 local packages passed `python3 -B scripts/validate-nuget-packages.py`. The Aspire nuspec exposes only Aspire.Hosting 17.0.1 and Hexalith.EventStore.Aspire 7.5.1.

**Shared check.** `DOTNET_PROCESSOR_COUNT=6 python3 references/Hexalith.Builds/check.py` exited 0 on the candidate. All 16 unit projects ran with 6,760 passes, zero failures and one existing conditional skip, `PublishedSdkPreservesLargeLegacyLiveAndRebuildCompatibilityAsync`, because the selected SDK exposes staged operations. The 513 CI tests passed. The existing README length finding remains advisory under the delivered documentation policy. See `guard-excerpt.log` and `unit-summary.log`.

**Historical after-unit failure, resolved above.** The after-unit runtime step `HexalithSourceMappingMode=package bash scripts/prepare-aspire-runtime-hosts.sh --configuration Release --artifacts-path "$RUNNER_TEMP/parties-runtime-artifacts"` exited 1 in a second isolated copy of the same candidate. The same Tenants project failed on unchanged main with the hook’s evaluated properties. The Tenants source guard at `references/Hexalith.Tenants/Directory.Build.targets:55` rejects McpCli 6.0.2 with an empty `HexalithCatalogMcpCliVersion`. See `runtime.log` and `runtime-properties.log`. This gate remains intact. Hosted package create, query, persisted-event and cleanup acceptance and deployment approval remain open.

### Prior regression comparison (before v2.29.0)

| Criterion | Result on 24 December 2026 |
| --- | --- |
| BUG-01 | Passed. Restore, local tool list, CLI version and [NuGet metadata](https://api.nuget.org/v3-flatcontainer/hexalith.builds.module.cli/6.23.2/hexalith.builds.module.cli.nuspec) agree on 6.23.2 from `7077a301e6156e21f0f5fdf74d9cc3c6e8a2ac73`. This is the committed Builds gitlink and v6.23.2 tag. |
| BUG-02 | Passed. The four references in three guides match the tool manifest. |
| BUG-03 | Blocked. [Native preparation](#platform-snapshot-validation) exits 2 with HXW013. No prepared receipt exists. |
| BUG-04 | [Standalone Release compilation](#corrected-run) passed with audits enabled on the same revision. The runner compiles before preparing the native build. The full stage remains blocked. |
| BUG-05 | Recorded the [original failure](#original-failure) and [corrected run](#corrected-run) with both tool identities and outcomes. An exit-zero receipt is still outstanding. |
| BUG-06 | Inapplicable. `git ls-remote origin refs/heads/main` returned `4a35fe5b264928b27e9efd5f64ddaaced4559996`. It pins 6.22.3 against Builds v6.23.2 and fails audited restore. |

### Original failure

[Hosted Stage 2](https://github.com/Hexalith/Hexalith.Parties/actions/runs/50644224324/job/156271058573) at `d0d80b87bafb654d7bed91d93ceef2cfbbf212a8` selected 6.22.3. Restoring that manifest locally reported `6.22.3+651ce6b45ea853d3d03bb09c785396b861e60b2d`. Hosted compilation passed, then native preparation exited 2 with HXW009. The 20, 21 and 22 December corrections cleared HXW009 and reached HXW013 on Builds 6.22.4, 6.23.0 and 6.23.1 respectively.

### Corrected run

On 24 December, the 6.23.1 candidate failed audited restore with NU1903 in Aspire, Aspire.Tests, AppHost and IntegrationTests. [Hosted Stage 2 on 6.23.2](https://github.com/Hexalith/Hexalith.Parties/actions/runs/51559255721/job/159350123846) still rejected [YamlDotNet 18.1.1](https://github.com/advisories/GHSA-r5w3-c3gf-w53h) in Aspire alone. The helper disables central transitive pinning to keep implementation packages out of the public package contract. Its new private reference selects the central version.

Before the Platform advance, all three disposable candidates used the official delivery on `4a35fe5b`, SDK 11.0.101 under latestPatch, all committed gitlinks and the managed Stage 2 command above. The archive `parties-6232-evidence.zip` contains all three runs.

| Candidate | Commit and tree | Evidence |
| --- | --- | --- |
| Tool, guides and SDK qualification | `36ed7ffb60120e94ba445690a94da57fb45eadb5` / `02a14e64f59ec8bbde936c51a261d08bfb0f636e` | `pinned/stage2.log` reproduces NU1903 and exit 1. |
| Same changes with private Aspire reference | `07f59b314f0901874e45b58e3b264e50ba4baf92` / `2e976f4ee1bd7defbc65329f31f7c2d63304c18a` | `corrected/stage2.log` shows 0 warnings, 0 errors and the subsequent HXW013. |
| Final candidate including architecture table | `ad932af04748ff7366bf22fc1d081b141d762f0c` / `df673dd5bfd5a55e7c93da2b05c3e796fd323f12` | `final/stage2.log` and `final/audit.log` |

To reproduce, use a clean disposable checkout at `4a35fe5b` with the original GitHub origins and seven direct Stage 2 dependencies at their committed revisions. Apply the archive's `final.patch` (SHA-256 `85f67aa3fec83c0f55ad59df2faff8dcbdd6b4081a0d06628223278c3ce44fc3`). Verify the clean candidate with `git rev-parse HEAD^{tree}` against the final tree above. Set `RUNNER_TEMP` to the private `TMPDIR` and provide fresh `GITHUB_ENV` and `GITHUB_OUTPUT` files there. Run the managed command above with private NuGet package and HTTP caches. The working checkout's existing Builds, EventStore and Platform differences were excluded.

All 42 restored projects had NuGetAudit enabled, mode all and level low. All four affected projects resolved YamlDotNet 18.1.2. Packing the Release helper and validating its nuspec with `scripts/validate-nuget-packages.py` confirmed only Aspire.Hosting 17.0.1 and Hexalith.EventStore.Aspire 7.5.1 as public dependencies. The private pin applies to the helper's own restore. Consumers resolve their own transitive versions.

The initial `python3 references/Hexalith.Builds/check.py` run timed out in two verifier cases. The full retry passed all 513 CI tests and detected the stale YamlDotNet entry in `docs/architecture.md`. After correcting the table, `DOTNET_PROCESSOR_COUNT=6 python3 references/Hexalith.Builds/check.py` exited 0 on the final candidate. All 16 unit projects ran with 6,760 passes, 0 failures and 1 existing SDK compatibility skip. No timeout or selection changed. The advisory README length finding also appeared on the hosted baseline. The guard does not request the Stage 2 native receipt.

After scratch cleanup, the SDK resolver still pointed to the disposable CLI. Removed only that stale 6.23.2 entry and restored again. The local manifest, executable and package provenance agree in the normal user cache.

`git diff --check` and `bash scripts/check-no-warning-override.sh` passed. That trial excluded gitlink changes.

### Platform snapshot validation

The failed command was `dotnet tool run hexalith-module -- prepare-native-build --manifest module/hexalith.module-manifest.v2.json --build-inputs "$inputs" --workspace "$prepared" --output json`. Use the managed runner's evaluated inputs and fresh preparation directory. A .NET exception trace on `--prepare-native-companion` identified the rejected EventStore snapshot in `companion.log`.

- [Committed Platform v2.26.0](https://github.com/Hexalith/Hexalith.Platform/blob/fa4daf9260dec90721a64889d56fa4e27bee9a60/src/Hexalith.Platform.Composition/Declarations/provenance.json) declares EventStore 7.2.0 from `946688d8e2aa177e9117d54c9eef52fb5dbe836a`.
- [Released Platform v2.28.0](https://github.com/Hexalith/Hexalith.Platform/blob/7b00a38119076c1c9fc40454dbebe56c726816d9/src/Hexalith.Platform.Composition/Declarations/provenance.json) declares EventStore 7.4.0 from `713f7c77071133f39b4246d3fc15b7ec63d9880f`. The 22 December trial with Builds 6.23.1 failed the same check.
- [Builds v6.23.2](https://github.com/Hexalith/Hexalith.Builds/blob/7077a301e6156e21f0f5fdf74d9cc3c6e8a2ac73/Props/Directory.Packages.props) requires EventStore 7.5.1 from `964bf9c0576b0918533f045e5fd0177106a284df`, Tenants 8.2.4 and Folders 2.7.3.

[Platform main](https://github.com/Hexalith/Hexalith.Platform/blob/9e2eb47d543c5e470b6243d2cfa955b8c51aa4d9/src/Hexalith.Platform.Composition/Declarations/provenance.json) now records EventStore 7.5.1 and Tenants 8.2.4. [Managed preparation](https://github.com/Hexalith/Hexalith.Builds/blob/7077a301e6156e21f0f5fdf74d9cc3c6e8a2ac73/Github/lib/module_preparation.py#L142-L153) requires a release tag on the Platform gitlink.

In an isolated checkout of Platform `9e2eb47d543c5e470b6243d2cfa955b8c51aa4d9`, a diagnostic called the published 6.23.2 CLI assembly's companion preparation method with the recorded Parties owner `d718bf08`. It returned eight output entries across `platform-package`, `lifecycle-package` and `attached-lifecycle-package` and exited 0. See `platform/probe.log` and the probe source in the archive. This proves the companion can build at that commit. BUG-03 still requires the managed consumer receipt on a released Platform revision.

The v2.29.0 qualification above supersedes this blocker assessment. Keep package integration open until hosted create, query, persisted-event and cleanup checks pass. No deployment approval follows from this work.
