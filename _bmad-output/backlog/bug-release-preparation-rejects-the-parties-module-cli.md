---
id: 5
type: bug
title: "Release preparation rejects the Parties module CLI"
covers: []
invariants: []
context:
  - "_bmad-output/initiative-parties/sprint-change-proposal-2026-11-20/sprint-change-proposal-2026-11-20.md"
  - "docs/ci.md"
  - "docs/development-guide.md"
  - "docs/getting-started.md"
  - "README.md"
after: []
refined: true
hitl: false
risk: medium
severity: P1
---

# Release preparation rejects the Parties module CLI

## Description

The hosted Parties build stops before package tests because release preparation rejects the restored module CLI. The quick starts and development guide must describe that same tool.

## Reproduction

1. Inspect the 20 December 2026 [failed Stage 2 job](https://github.com/Hexalith/Hexalith.Parties/actions/runs/50644224324/job/156271058573) at Parties revision `d0d80b87`.
2. From the module root, run `dotnet tool restore` and `dotnet tool list --local`. Compare the restored module CLI with the committed Builds tag and gitlink.
3. In Stage 2, inspect `dotnet tool run hexalith-module -- prepare-native-build --manifest module/hexalith.module-manifest.v2.json --build-inputs "$inputs" --workspace "$prepared" --output json`. Use the runner’s input file and preparation directory.

**Observed** — The manifest pins 6.22.3. The delivered producer is v6.22.4 at `27a6f6b1123fdc961388b149a0145ffa406a9f97`. Preparation exits 2 with `HXW009` and “The executing Builds Tooling version/source differs from the owned producer.”

**Expected** — The restored tool passes the producer identity check and the standalone Release build completes.

## Cause Hypothesis

The Parties tool pin still identifies the previous Builds release. The published 6.22.4 CLI package names the same source revision as the delivered producer. Check the current delivery again before taking the ticket.

## Acceptance Criteria

- **BUG-01 — Tool identity:** WHEN a maintainer restores the Parties tools, the module CLI shall match the delivered Builds version and source revision.
- **BUG-02 — Guides:** WHEN a maintainer follows either quick start or the development guide, each guide shall identify the manifest's module CLI version.
- **BUG-03 — Preparation:** WHEN the managed build prepares the Parties module, the CLI shall complete native build preparation with exit code zero.
- **BUG-04 — Release:** WHEN preparation succeeds, the managed build shall compile the standalone Release solution with dependency audits enabled.
- **BUG-05 — Regression evidence:** WHEN comparing the failing and corrected revisions, the maintainer shall record the restored tool identity and preparation outcome for each.
- **BUG-06 — No-change proof:** IF current main already satisfies BUG-01 through BUG-04, THEN the maintainer shall record the passing revision and supporting evidence instead of changing files.

## Verification

| Check | Evidence to record |
| --- | --- |
| BUG-01, BUG-02 | Compare local tool output and package provenance with the committed delivery. Check all three guides against the manifest. |
| BUG-03, BUG-04 | Record the managed preparation result and Release build result on the same revision. A plain solution build bypasses the failing step. |
| BUG-05, BUG-06 | Compare the linked failure with the corrected Stage 2 log or equivalent managed receipt. Link evidence of exit 0 and successful Release compilation in the plan. Report later failures separately. |

## References

- priority — _bmad-output/initiative-parties/sprint-change-proposal-2026-11-20/sprint-change-proposal-2026-11-20.md, Implementation handoff, package integration
- build contract — docs/ci.md, Product boundary and Local verification
- setup — README.md, Quick Start
- setup — docs/getting-started.md, Prerequisites and Deploy Locally
- setup — docs/development-guide.md, Platform reference qualification
- failure — https://github.com/Hexalith/Hexalith.Parties/actions/runs/50644224324/job/156271058573, Stage 2 restore and Release build
- package — https://api.nuget.org/v3-flatcontainer/hexalith.builds.module.cli/6.22.4/hexalith.builds.module.cli.nuspec, repository revision

## Notes

- Decision: 2026-12-20 — Approved as the next ticket. P1 because the required Release build stops before product qualification. Medium risk because the tool governs build inputs for the whole module.
- Limit changes to Parties-owned tooling and guides. Preserve CiCd-owned configuration, workflows, the Builds gitlink and all existing checks. Escalate a producer defect to Hexalith.CiCd with the run link.
- Keep package integration open until hosted create, query, persisted-event and cleanup checks pass. This ticket confers no deployment approval.
