---
id: 19
type: bug
title: "Memories source and package mismatch blocks native runtime qualification"
covers: []
invariants: []
context:
  - "_bmad-output/initiative-parties/initiative-parties.md"
  - "_bmad-output/backlog/bug-native-admin-ui-rebuild-fails-with-cs0757.md"
  - "_bmad-output/backlog/bug-native-admin-ui-rebuild-fails-with-cs0757-result.md"
  - "_bmad-output/backlog/bug-memories-4-6-0-refresh-is-disabled-result.md"
  - "_bmad-output/backlog/bug-native-admin-ui-composition-fails-jwt-validation-result.md"
  - "docs/ci.md"
  - "docs/development-guide.md"
  - ".gitlink-signoff.tsv"
after: []
refined: true
hitl: true
risk: high
severity: P1
---

# Memories source and package mismatch blocks native runtime qualification

## Description

The pinned Memories server cannot compile against the published libraries selected by Parties. Both fresh preparation and standalone reuse stop before completion. Parties release must approve the exact source and package selection. Qualify that selection with the existing Bug #18 repair in place.

## Reproduction

1. Use Linux, SDK 11.0.101, net11.0, Builds 6.27.1, EventStore 8.2.0 and Commons 3.0.10. Use [the combined candidate](../initiative-parties/initiative-parties.md#compatibility-verification) in a disposable copy under `run-with-temp` and `$TMPDIR`.
2. Run the [isolated package-mode server rebuild](bug-native-admin-ui-rebuild-fails-with-cs0757-result.md#remaining-owner-dependency) with Memories 4.6.0. Reproduced on Parties `2b28004a` on 1 January 2027. Exit 1, eight CS0246 errors for missing types and one SYSLIB1030 for `TenantDeletionEvidence`. Expect exit 0 with no warnings.
3. [Bug #18’s clean and repeated command](bug-native-admin-ui-rebuild-fails-with-cs0757.md#reproduction) verifies four projects before failing at Memories. No completed `runtime-profile/Release/prepared.json` remains. The [two standalone builds](bug-native-admin-ui-rebuild-fails-with-cs0757-result.md#verification-scope) fail to produce `solution-build-completed.json`, so reuse exits 1.

## Cause hypothesis

The direct server `29f3715e0b50226860aee9042cc6d94f31338575` requires `TenantDeletionEvidence` from Memories.Contracts and `IPubSubAdmissionFreshness` from Memories.EventStore. Both APIs arrived after the 4.6.0 package source. The UI logging conflict was already corrected. Changing only the Memories source in the [4.6.0 control](bug-native-admin-ui-rebuild-fails-with-cs0757-result.md#verification--ac-proof) cleared the build failure.

## Resolution and ownership

**Prefer the published [Memories 4.7.0 release](https://github.com/Hexalith/Hexalith.Memories/releases/tag/v4.7.0).** On 1 January the tag and all seven catalog family archives identified `f816920c839893ced2eefa924e9ab67d160dd6f1`. The two assemblies contain the required types. With only the Memories version changed to `-p:HexalithMemoriesVersion=4.7.0`, the isolated server rebuild exited 0 with zero warnings and zero errors. This keeps the later deletion and admission code in place without moving the gitlink. Behavioral qualification remains open.

- **Memories maintainers** own the executable and package compatibility. Confirm support for the pinned server with this release. The release is [four commits ahead](https://github.com/Hexalith/Hexalith.Memories/compare/29f3715e0b50226860aee9042cc6d94f31338575...f816920c839893ced2eefa924e9ab67d160dd6f1), including a tenant metrics fix. If matching release source is required, submit that exact forward pin for approval.
- **Hexalith.Builds** owns the family version. **Hexalith.CiCd** owns delivery of the Builds pin and managed configuration. Both the delivered 6.27.1 catalog and [6.27.2](https://github.com/Hexalith/Hexalith.Builds/blob/v6.27.2/Props/Directory.Packages.props) still select 4.6.0. Require central delivery for adoption. An explicit version override is diagnostic only.
- **Parties runtime, search and release** own consumer qualification and approval of the exact pair. Package-mode `ConfigureMemoriesSourceCompilation` currently reports `MemoriesSourceRefreshSupported=true` for 4.6.0 and `false` for 4.7.0. Require [Bug #16’s behavior](bug-memories-4-6-0-refresh-is-disabled.md#acceptance-criteria) on the new pair before adoption. Keep unqualified pairs disabled.

**Fallback only by explicit decision.** If the forward path cannot qualify, retain published 4.6.0 and consider only the direct Memories gitlink at `a276183a4dcd3d92202ba6265d991620ff904448`. The control passed both rebuilds and reuse. Moving back ten commits removes later tenant deletion, admission freshness and operator authority changes. Require Memories and Parties release/security review of the lost protections, explicit maintainer acceptance of the rollback risk and a return plan. Otherwise remain blocked.

For any direct Memories pointer change require exact revision approval, a matching `validated-advance` row with real owner and date, and gitlink validation. The instructed `bash scripts/gitlink-rc-gate.sh` exits 127 (removed in `1fd20afc`). Resolve the applicable check with release governance before changing a pin. Never invent signoff or reinstate retired CI. One maintainer may cover several roles.

## Acceptance criteria

- **BUG-01** WHEN Parties selects a candidate, the implementer shall record the approving owners, dates, source revisions, catalog, package versions, archive digests and rollback plan in the result.
- **BUG-02** IF approval, delivery or compatibility evidence is missing, THEN the implementer shall keep Bug #19 blocked with the responsible owner and exact unmet condition recorded.
- **BUG-03** WHEN the adopted package graph rebuilds the isolated server, the compiler shall exit 0 with warnings as errors.
- **BUG-04** WHEN preparation starts with empty artifacts and reuse off, the original command shall exit 0.
- **BUG-05** WHEN preparation repeats on the same path without cleanup, the original command shall exit 0.
- **BUG-06** WHEN either run succeeds, the verifier shall validate its completed manifest against every expected project, owner, published archive and deployed byte.
- **BUG-07** IF compilation or verification fails, THEN preparation shall leave no usable completed manifest.
- **BUG-08** IF a bound input, receipt, archive or output changes, THEN the verifier shall reject that stale evidence.
- **BUG-09** WHEN the audited standalone Release build runs twice unchanged in a separate tree, each build shall exit 0 with a valid solution completion marker.
- **BUG-10** WHEN the incremental verifier runs after the second build, it shall accept all 13 completed receipts with the expected identities, roles and hashes.
- **BUG-11** WHEN reuse runs, preparation shall preserve the SHA-256 and modification time of each of the 13 entry DLLs.
- **BUG-12** IF reuse invokes an SDK operation other than a property query, THEN the incremental verifier shall fail.
- **BUG-13** WHEN the selected Client.Rest and Contracts pair runs, Parties shall pass the explicit refresh, recovery and cleanup checks for that exact pair.
- **BUG-14** IF the package pair is unqualified or split, THEN Parties shall refuse explicit refresh.
- **BUG-15** WHEN the automated hosted server rebuild runs against both selections, it shall reproduce exit 1 on the original pair versus exit 0 on the approved pair.
- **BUG-16** WHEN the combined candidate runs the regression matrix below, every existing case shall pass without skips or weaker assertions.
- **BUG-17** IF the current pins already pass every check, THEN the implementer shall record reproducible no-change evidence instead of editing the selection.

## Verification

1. Repeat the linked commands on one approved candidate with actual direct owners. Compare catalog selection, restore assets, deployed DLLs and package metadata. Use [audited Release](../../docs/development-guide.md#2-build) and [incremental reuse](../../docs/ci.md#local-verification) separately. Carry the selected family versions through both builds and `python3 scripts/verify-incremental-runtime-reuse.py`. Require verifier exit 0 for 12 runtime receipts and one catalog receipt. Compare all 13 DLL fingerprints before and after the second build and again after reuse. Confirm all 13 predate the incremental build.
2. Reopen each manifest independently and record SHA-256. The control covered 11 projects and 25 official archives per rebuild. Check the native owner receipt, all 392 bound files, five EventStore SDK archives, UI copies, host and integration outputs. Reconcile any inventory change to the approved graph. Repeat [the six tamper cases](bug-native-admin-ui-rebuild-fails-with-cs0757-result.md#integrity-and-regressions), compile failure, deployed DLL corruption and stale input/output trials independently. Expect rejection for each mutation. Test failed preparation both from empty output and after prior success. Require exit 1 with no usable manifest in either case.
3. Run [Bug #17’s regression matrix](bug-native-admin-ui-composition-fails-jwt-validation-result.md#artifact-and-regressions) with [Bug #18’s expanded coverage](bug-native-admin-ui-rebuild-fails-with-cs0757-result.md#integrity-and-regressions). Baselines include NativeAdminUiBuildProfileTests 35, AspireRuntimePreparationTests 234, NativeAdminUiAssetStagingTests 3, MemoriesRefreshCompilationTests 56, private composition/authentication 10, full Parties.Tests 3,132, Python runtime 33 and catalog 9. Preserve historical SDK, drift, refusal, startup and all [refresh controls](bug-memories-4-6-0-refresh-is-disabled-result.md#verification--ac-proof), including 4.6.0. Cover the approved pair and negative selections in the automated refresh matrix. Compare discovered cases so conditional omissions cannot pass.
4. Record commands, exit codes, before/after counts, independent review and outstanding gates in `bug-memories-source-and-package-mismatch-blocks-native-runtime-qualification-result.md`. Map evidence to Bug #18 BUG-02–04 and BUG-07. Keep #18 blocked for separate reassessment. Preserve [Bug #14’s Platform HXW011 hold](../initiative-parties/initiative-parties.md#platform-release-identity).

## References

- Scope — [Parties compatibility order](../initiative-parties/initiative-parties.md#package-compatibility-order)
- Ownership — [One maintainer](../../docs/development-guide.md#working-with-one-maintainer) · [Product boundary](../../docs/ci.md#product-boundary) · [Gitlink signoff](../../.gitlink-signoff.tsv)

## Notes

- High risk because a passing compiler can hide loss of tenant protections or cleanup behavior. Independently review the selected source delta for tenant isolation before acceptance.
- No local shims, source-library substitutions, generated-file edits, nested submodules, suppression, managed-file changes or weakened checks. Control receipts, hosted CI, live topology and production authorization remain separate.
