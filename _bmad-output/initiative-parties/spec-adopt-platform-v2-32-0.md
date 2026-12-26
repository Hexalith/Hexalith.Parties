---
title: Adopt Hexalith.Platform v2.32.0 to clear prepare-native-build HXW013
source: https://github.com/Hexalith/Hexalith.Parties/actions/runs/51962204148
references:
  - docs/ci.md
  - .github/hexalith-ci.json
  - .gitlink-signoff.tsv
  - _bmad-output/initiative-parties/initiative-parties.md
---

## Intent & Invariants

Advance the direct `references/Hexalith.Platform` submodule gitlink from `v2.31.0` (`e942adf4814da7413e7f3168e1dd30b7247d5f66`) to the published `v2.32.0` release tag (`239c87adf2efd852dc8b7b35398b17df93fdb59a`, carrying Builds `v6.24.3` and Parties `4.1.0`) and append its `validated-advance` record to `.gitlink-signoff.tsv` so `hexalith-module prepare-native-build` clears `HXW013` and `Hexalith.Parties` CI passes.

- **INV-1:** The module shall never initialize nested submodules inside `references/*` (`HXW003`).
- **INV-2:** The module shall never modify Hexalith.CiCd-owned files (`.github/workflows/**`, `.github/hexalith-ci.json`, `.github/dependabot.yml`, `references/Hexalith.Builds`, delivered instruction blocks, or `.claude/settings.json` denies).
- **INV-3:** Every bumped root submodule pointer under `references/*` shall have a matching `validated-advance` row in `.gitlink-signoff.tsv` without altering prior rows.
- **INV-4:** The module shall preserve all existing C# product code, test code, `module/hexalith.module-manifest.v2.json`, `.config/dotnet-tools.json` (`6.24.3`), and all other `references/*` submodule pins.
- **INV-5:** Local checks shall never substitute for hosted GitHub Actions CI acceptance; hosted `CI` on `origin/main` must pass on the exact pushed commit.

**Out of scope:**
- Changing C# product code, tests, module manifest declarations, or other `references/*` submodules.
- Rewriting or reverting pre-existing local commit `0efe5956` on `main`.
- Triggering or modifying package/container release workflows.

**Must not change:**
- `src/**`, `tests/**`, `module/hexalith.module-manifest.v2.json`, `.config/dotnet-tools.json`, `.github/**`, and every `references/*` gitlink other than `references/Hexalith.Platform`.

## Requirements

- **REQ-01:** WHEN `Hexalith.Parties` resolves `references/Hexalith.Platform`, the committed gitlink and checked-out submodule `HEAD` shall equal `239c87adf2efd852dc8b7b35398b17df93fdb59a` (`v2.32.0`, pinning `references/Hexalith.Builds` at `f2b7186a7c9e95a74236320d12aa7ef2db4b38e5` and `references/Hexalith.Parties` at `205316559c1527b1e679c745b4379cdee0a0856a`).
- **REQ-02:** WHEN `.gitlink-signoff.tsv` is inspected for root submodule advances, `.gitlink-signoff.tsv` shall contain an appended `validated-advance` row for `references/Hexalith.Platform` at `239c87adf2efd852dc8b7b35398b17df93fdb59a` (`v2.32.0@239c87adf2efd852dc8b7b35398b17df93fdb59a`) with all prior rows intact.
- **REQ-03:** WHEN CI Stage 2 executes `dotnet tool run hexalith-module -- prepare-native-build` against the audited Release build of `Hexalith.Parties.Standalone.slnx` and `module/hexalith.module-manifest.v2.json`, `prepare-native-build` shall exit `0` without `HXW013` and emit `status: "prepared"` with a 64-hex SHA-256 `nativeBuildReceiptSha256` and regular `receipt.json`.
- **REQ-04:** WHEN `python3 references/Hexalith.Builds/check.py` executes from the clean committed module root, Stages 1–3 (CiCd perimeter guard, commitlint on `origin/main..HEAD`, documentation checks, managed build preparation, Release restore/build, unit tests, and README samples) shall pass with exit code `0`.
- **REQ-05:** WHEN the verified commit is pushed to `origin/main`, hosted GitHub Actions `CI` (`Hexalith/Hexalith.Parties`) shall succeed across all jobs including Stage 2 `prepare-native-build` and Stage 4 integration tests.

## Verification

1. **Baseline reproduction (pre-edit on `0efe5956`):** Confirmed CI Stage 2 `ci_pipeline.restore_and_build(prepared, publish_native_build=True)` compiled `Hexalith.Parties.Standalone.slnx` cleanly (`0 Warning(s)`, `0 Error(s)`) and failed `prepare-native-build` with exit code `2` and `HXW013` (`Prepared native build Platform companion could not produce the audited reader and owner closure.`).
2. **Gitlink, signoff, nested-submodule, and policy checks (`REQ-01`, `REQ-02`, `INV-1..INV-4`):**
   - Verify `git ls-tree HEAD -- references/Hexalith.Platform` and `git -C references/Hexalith.Platform rev-parse HEAD` equal `239c87adf2efd852dc8b7b35398b17df93fdb59a` and tag `v2.32.0` points to it.
   - Verify `.gitlink-signoff.tsv` diff is strictly append-only with the matching `validated-advance` line.
   - Verify zero nested submodules are initialized beneath `references/*` and run `bash scripts/check-no-warning-override.sh`.
3. **Native build preparation seam (`REQ-03`):**
   - Run CI Stage 2 (`module_preparation` + `ci_pipeline.restore_and_build(prepared, publish_native_build=True)`) in an isolated temp directory on the clean committed `HEAD` and verify exit `0`, zero `HXW013`, and a valid 64-hex `nativeBuildReceiptSha256`.
4. **Shared module local check (`REQ-04`, `INV-2`):**
   - Run `python3 references/Hexalith.Builds/check.py` from the clean committed module root and verify exit `0`.
5. **Hosted CI (`REQ-05`, `INV-5`):**
   - Push to `origin/main` after local verification and independent medium review, watch the hosted `CI` workflow on `Hexalith/Hexalith.Parties`, and verify conclusion `success`.
