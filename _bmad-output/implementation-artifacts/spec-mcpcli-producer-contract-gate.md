---
title: 'Run the shared McpCli producer Contracts gate'
type: 'bugfix'
created: '2026-12-04'
status: 'done'
route: 'oneshot'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Parties CI checks decorated examples using deserialization, which accepts enum casing that the McpCli Catalog rejects. It does not check the owner vectors with the shared validator or exercise the replacement Catalog against the producer's freshly packed Contracts.

**Approach:** Run the pinned McpCli verifier from the existing Contracts package suite. Validate the historical owner vectors without changing their bytes, and replay the separately approved current vectors through both heads against the exact newly packed candidate. Preserve the production dependency graph and the independent live and retirement gates.

</frozen-after-approval>

## Implementation Notes

- The existing package fixture supplies its exact candidate archive. The producer uses the shared validator for historical vector format and the shared artifact verifier for strict current Catalog, lint, inventory, and both-head replay. The current inventory and vectors are hash-bound to their existing approval.
- The verifier uses the producer's root Builds checkout and the root-declared McpCli gitlink. The transient adapter carries the producer's actual Abstractions dependency version because routing export reflects over the candidate before registering the Catalog resolver. The candidate itself, pinned verifier, and both vector sets stay unchanged.
- The ordinary Linux Contracts CI lane runs the check without a workflow change. Locally, the pinned replay requires POSIX process pipes and Python with `venv`. The package fixture owns and removes its environment and outputs.
- Only the verifier's non-failing `reported:` notices are forwarded to xUnit on success. A nonzero verifier exit retains the captured failure diagnostic and fails the package test.
- Private negative controls rejected a newly packed example with a lower-case enum at `/Type` (`invalid_example`, no success seal) and a historical vector with an invalid HTTP method before replay. The actual existing package fixture passed the full seven-vector suite with both heads. Both relevant xUnit classes passed 11 tests in Release.
- The producer requires approved receipt metadata before sharing inputs with the pinned verifier. Private controls reject missing or malformed metadata, forbidden artifact hashes, and a pending owner approval. Approval and vector version drift is report-only. The Python child cannot inherit import paths into the pinned verifier, and the replay child writes no bytecode into the reference.
- Final Release verification passed both Contracts test classes (11 tests) and both Python approval controls. The xUnit report retained all eight non-failing approval and vector version notices.
