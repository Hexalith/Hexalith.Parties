---
title: "Adopt Hexalith.Platform v2.32.0 to clear prepare-native-build HXW013"
ticket: ""
source: "_bmad-output/initiative-parties/spec-adopt-platform-v2-32-0.md"
status: built
interactive: true
review: "medium"
baseline_revision: "0efe5956921f96cd0249be0825c356949cad1852"
---

## Summary

Adopted the newly published `Hexalith.Platform` `v2.32.0` source release tag (`239c87adf2efd852dc8b7b35398b17df93fdb59a`, carrying Builds `v6.24.3` and Parties `4.1.0`) without changing C# product code, tests, module manifests, or `Hexalith.CiCd`-owned files:

- Detached [references/Hexalith.Platform](file:///home/administrator/projects/hexalith/parties/references/Hexalith.Platform) from `v2.31.0` (`e942adf4814da7413e7f3168e1dd30b7247d5f66`) to `v2.32.0` (`239c87adf2efd852dc8b7b35398b17df93fdb59a`) with `submodule.recurse=false`.
- Appended the matching `validated-advance` ledger row to [.gitlink-signoff.tsv](file:///home/administrator/projects/hexalith/parties/.gitlink-signoff.tsv).
- Committed [spec-adopt-platform-v2-32-0.md](file:///home/administrator/projects/hexalith/parties/_bmad-output/initiative-parties/spec-adopt-platform-v2-32-0.md), `.gitlink-signoff.tsv`, and `references/Hexalith.Platform` as `4a0a52fdec251d959d9f06f1bb75c1f6776eece7` on `main`, verified `prepare-native-build` and `references/Hexalith.Builds/check.py` locally, pushed `af5ab8fc..4a0a52fd` to `origin/main`, and confirmed hosted `CI` passed.

## Baseline Reproduction

Before modifying any file, reproduced `HXW013` on `HEAD` `0efe5956921f96cd0249be0825c356949cad1852` (`references/Hexalith.Platform` at `v2.31.0` `e942adf4`) via CI Stage 2 (`ci_pipeline.restore_and_build(prepared, publish_native_build=True)` in an isolated temp directory):

- `Hexalith.Parties.Standalone.slnx` restored and built in Release with `0 Warning(s)` and `0 Error(s)`.
- `dotnet tool run hexalith-module -- prepare-native-build ...` exited `2` with `HXW013`: `Prepared native build Platform companion could not produce the audited reader and owner closure.`

## Verification & AC Proof

| ID | Implementation (file:line) | Executed Test / Command | Observed Result |
| --- | --- | --- | --- |
| `REQ-01` | [references/Hexalith.Platform](file:///home/administrator/projects/hexalith/parties/references/Hexalith.Platform) (`239c87adf2efd852dc8b7b35398b17df93fdb59a`) | `git -C references/Hexalith.Platform rev-parse HEAD`, `git -C references/Hexalith.Platform ls-remote origin refs/tags/v2.32.0`, `git -C references/Hexalith.Platform ls-tree v2.32.0 -- references/Hexalith.Builds references/Hexalith.Parties` | Local `HEAD`, committed gitlink, and remote `refs/tags/v2.32.0` all equal `239c87adf2efd852dc8b7b35398b17df93fdb59a`, pinning `Hexalith.Builds` at `f2b7186a7c9e95a74236320d12aa7ef2db4b38e5` (`v6.24.3`) and `Hexalith.Parties` at `205316559c1527b1e679c745b4379cdee0a0856a` (`v4.1.0`). |
| `REQ-02` | [.gitlink-signoff.tsv:1110-1113](file:///home/administrator/projects/hexalith/parties/.gitlink-signoff.tsv#L1110-L1113) | `git diff 0efe5956..4a0a52fd -- .gitlink-signoff.tsv` | Strictly append-only (+5 / -0 lines); line 1113 records `references/Hexalith.Platform\|239c87adf2efd852dc8b7b35398b17df93fdb59a\|validated-advance\|v2.32.0@239c87adf2efd852dc8b7b35398b17df93fdb59a\|antigravity\|2026-12-26`. |
| `REQ-03` | [references/Hexalith.Platform](file:///home/administrator/projects/hexalith/parties/references/Hexalith.Platform) (`239c87ad`) | CI Stage 2 `module_preparation` + `ci_pipeline.restore_and_build(prepared, publish_native_build=True)` on clean committed `4a0a52fd` | Exit `0` with `0 Warning(s)`, `0 Error(s)`, no `HXW013`; produced regular `receipt.json` (`schema: hexalith.native-build.v1`, `Release`, `prepared-native-build-sha256=ddd14ca9b5ebad97c17dbb7afbdce6e1d607237c38725d32fc5c14a2af464b44`) across all 3 native package profiles (`attached-lifecycle-package`, `lifecycle-package`, `platform-package`) and 12 components. |
| `REQ-04` | Clean committed tree `4a0a52fd` | `python3 references/Hexalith.Builds/check.py` from module root on `4a0a52fd` | Exit `0` (`SHARED_CHECK_PY: PASS`): Stage 1 perimeter & commitlint guard passed on `origin/main..HEAD`, docs check passed, Release build succeeded (`0 Warning(s)`, `0 Error(s)`), and 16/16 unit test projects passed (`6,843` passed, `0` failed, `1` pre-existing skip in `Hexalith.Parties.Projections.Tests`). |
| `REQ-05` | Pushed `origin/main` `4a0a52fdec251d959d9f06f1bb75c1f6776eece7` | `gh run watch 51993378473 --repo Hexalith/Hexalith.Parties` ([51993378473](https://github.com/Hexalith/Hexalith.Parties/actions/runs/51993378473)) | Hosted `CI` completed with `success` (`ci / Build and tests` in `33m45s`, ID `160756578652`): Stage 1 guard, Stage 2 restore/Release build (`prepare-native-build`), Stage 3 unit tests, Stage 4 environment setup, `After unit tests hook`, Stage 4 integration tests, and runner-owned finalizer all succeeded. |
| `INV-1` | [references/Hexalith.Platform](file:///home/administrator/projects/hexalith/parties/references/Hexalith.Platform) | `git -C references/Hexalith.Platform -c submodule.recurse=false checkout --detach v2.32.0` & `find references -mindepth 3 -maxdepth 4 -name .git` & `bash scripts/check-no-warning-override.sh` | Zero nested submodules initialized beneath `references/*`; `check-no-warning-override.sh` exited `0`. |
| `INV-2` | Untouched `Hexalith.CiCd` perimeter | `python3 references/Hexalith.Builds/check.py` Stage 1 guard & hosted CI `Stage 1 guard owned CI/CD content` ([51993378473](https://github.com/Hexalith/Hexalith.Parties/actions/runs/51993378473)) | Both local and hosted perimeter guards passed with zero owned-file drift. |
| `INV-3` | [.gitlink-signoff.tsv:1113](file:///home/administrator/projects/hexalith/parties/.gitlink-signoff.tsv#L1113) | `git diff 0efe5956..4a0a52fd --stat` | Only `references/Hexalith.Platform` advanced; matching `validated-advance` row appended with zero edits to prior rows. |
| `INV-4` | Untouched `src/**`, `tests/**`, manifest, tools, other submodules | `git diff --name-only 0efe5956..4a0a52fd` | Changed paths limited strictly to `.gitlink-signoff.tsv`, `references/Hexalith.Platform`, and `_bmad-output/initiative-parties/spec-adopt-platform-v2-32-0.md`. |
| `INV-5` | Hosted `Hexalith/Hexalith.Parties` `CI` | Hosted run [`51993378473`](https://github.com/Hexalith/Hexalith.Parties/actions/runs/51993378473) on pushed `origin/main` `4a0a52fd` | Verified green on hosted GitHub Actions (`33m45s`, all active steps passed, `hexalith-ci-results` and `ui-a11y-results` artifacts uploaded). |

## Review

- **Level:** `medium` (independent two-pass review: spec-blind Pass 1 + contract/standards Pass 2 on `0efe5956..4a0a52fd`).
- **Reviewer target:** Default host `self` subagent on the session model (fallback; no explicit `review_model` pinned).
- **Verdict:** `PASS` — 0 findings across Pass 1 and Pass 2.
- **Coverage gaps:** All three pre-push items noted during review were closed: (1) hosted `CI` run [`51993378473`](https://github.com/Hexalith/Hexalith.Parties/actions/runs/51993378473) passed on `4a0a52fd`, (2) `git ls-remote origin refs/tags/v2.32.0` confirmed remote tag resolution to `239c87adf2efd852dc8b7b35398b17df93fdb59a`, and (3) `guard_tools.Tools.lint_message` and `scripts/check-no-warning-override.sh` passed prior to commit (with commitlint also re-verified by `check.py` Stage 1 guard).
- **Rejected findings:** None.
