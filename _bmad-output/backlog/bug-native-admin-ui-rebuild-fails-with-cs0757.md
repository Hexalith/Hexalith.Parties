---
id: 18
type: bug
title: "Native Admin UI rebuild fails with CS0757"
covers: []
invariants: []
context:
  - "_bmad-output/backlog/bug-package-build-fails-with-eventstore-8-2-0-result.md"
  - "_bmad-output/initiative-parties/initiative-parties.md"
  - "docs/ci.md"
  - "docs/development-guide.md"
after: []
refined: true
hitl: false
risk: medium
severity: P1
---

# Native Admin UI rebuild fails with CS0757

## Description

The separate package runtime rebuild stops in the native EventStore Admin UI logging generator. Restore reproducible preparation with a verified runtime manifest. The ordinary standalone solution and private native artifact already built successfully.

## Reproduction

Use the [package candidate and direct owners](../initiative-parties/initiative-parties.md#compatibility-verification). In the disposable repository, use an empty absolute artifacts path under the job workspace.

```bash
export RUNNER_TEMP="$TMPDIR"
HexalithSourceMappingMode=package bash scripts/prepare-aspire-runtime-hosts.sh \
  --configuration Release --artifacts-path "$RUNNER_TEMP/parties-runtime-artifacts"
```

With reuse off by default, the private Admin UI test host rebuilds `Hexalith.EventStore.Admin.UI`. Exit 1, `LoggerMessage.g.cs(17,37): error CS0757: A partial method may not have multiple implementing declarations`. Expect exit 0 with verified final outputs.

## Cause hypothesis

The rebuild may receive overlapping logging generators or duplicate generated inputs. Compare compiler inputs and effective Builds imports with the passing standalone path. Identify both declarations and their owners before attributing the defect.

## Acceptance criteria

- **BUG-01** WHEN package preparation rebuilds the native UI, the compiler shall receive exactly one implementation per logging partial method.
- **BUG-02** WHEN the original command runs with clean artifacts, preparation shall finish with exit 0 under warnings as errors.
- **BUG-03** WHEN preparation repeats against that output directory, it shall finish without duplicate implementations or stale inputs.
- **BUG-04** WHEN preparation succeeds, the runtime verifier shall validate the final `runtime-profile/Release/prepared.json` against the selected owners, package identities and output bytes.
- **BUG-05** IF compilation or verification fails, THEN preparation shall leave no usable completed manifest for the failed run.
- **BUG-06** IF a reuse input or bound output changes, THEN preparation shall reject stale reuse.
- **BUG-07** WHEN the unchanged audited standalone build is reused, the verifier shall accept its receipts without recompiling entry binaries.
- **BUG-08** IF both paths already satisfy these checks, THEN the developer shall record no-change proof in the result.

## Verification

1. Capture the effective SDK, logging analyzer paths and versions, generated method identity, compile items and owner imports on both paths. Preserve logging generation and unrelated analyzers. Test the identified conflict before and after correction.
2. Run the exact rebuild twice, then exercise failed preparation with an earlier success marker. Check the owner receipt, five SDK archives and deployed DLLs. Rerun `Hexalith.Parties.Ci.Tests` classes `AspireRuntimePreparationTests` and `NativeAdminUiBuildProfileTests`, including drift and pre-compiler refusal cases.
3. In a separate output tree run the [documented incremental reuse check](../../docs/ci.md#local-verification) with both standalone builds and all 13 receipt checks. Preserve the [JWT composition tests](bug-native-admin-ui-composition-fails-jwt-validation.md) as a separate regression on the combined candidate.

## References

- Evidence — [Bug #14, later failures](bug-package-build-fails-with-eventstore-8-2-0-result.md#later-failures-and-holds)
- Scope and dependencies — [Parties compatibility order](../initiative-parties/initiative-parties.md#package-compatibility-order)
- Verification — [candidate and controls](../initiative-parties/initiative-parties.md#compatibility-verification) · [CI product boundary](../../docs/ci.md#product-boundary)

## Notes

- Medium risk because the failure prevents fresh runtime preparation while standalone compilation still works. Reuse alone cannot prove this repair.
- Scope is Parties-owned preparation. If the defect belongs to EventStore or Builds, record the minimal reproduction and responsible owner, then keep the ticket blocked pending an authorized delivery. No generated-file edits, generator suppression, dependency changes or managed build bypass.
