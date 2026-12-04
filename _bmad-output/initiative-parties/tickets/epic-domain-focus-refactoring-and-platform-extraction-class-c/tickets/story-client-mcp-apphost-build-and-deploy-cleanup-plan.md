---
title: '8.8 Platform topology prerequisite reconciliation'
type: 'refactor'
created: '2026-12-01'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
baseline_commit: '52e10cd07a437923103a9a7bf931d92645809132'
story_key: '8-8-client-mcp-apphost-build-and-deploy-cleanup'
context:
  - '{project-root}/_bmad-output/implementation-artifacts/8-8-client-mcp-apphost-build-and-deploy-cleanup.md'
  - '{project-root}/_bmad-output/implementation-artifacts/story-8-3-platform-api-prerequisite-matrix.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem.** Story 8.8 asks for `parties-mcp` startup in a canonical integrated host. Platform AD-11 excludes legacy proprietary MCP hosts from Platform compositions. The Parties owner has approved the McpCli verdict that blocks retirement of the legacy surface.

**Approach.** Record the conflict and the approvals still needed in the Story 8.8 intake and Story 8.3 matrix. Keep the existing acceptance criteria, deployment boundaries, and rollback paths while Story 8.7 and the independent Story 8.8 gates remain open.

</frozen-after-approval>

## Implementation Notes

- Added a G8-C decision note to the story and prerequisite matrix. Checked Platform AD-11 and McpCli's PS05 verdict at their exact committed gitlinks. Verified the decision references and Markdown anchors.
- The Parties AppHost evaluated to `net11.0`, EventStore 5.8.0 with no EventStore
  source override, Commons 3.0.5, Tenants 8.1.2, FrontComposer 6.4.0, Memories 4.1.5,
  and McpCli 5.0.1 in Release package mode. Runtime parity remains pending.

  ```bash
  dotnet msbuild src/Hexalith.Parties.AppHost/Hexalith.Parties.AppHost.csproj -nologo \
    -p:Configuration=Release -p:UseHexalithProjectReferences=false -p:UseNuGetDeps=true \
    -p:HexalithSourceMappingMode=package \
    -getProperty:TargetFramework,HexalithEventStoreVersion,HexalithEventStoreFromSource,HexalithCommonsVersion,HexalithTenantsVersion,HexalithFrontComposerVersion,HexalithMemoriesVersion,HexalithMcpCliVersion
  ```

- This is a prerequisite record. The production implementation stays gated, and the sprint ledger continues to show Stories 8.7 and 8.8 blocked and DW-98 open. Verified the documentation changes with `git diff --check`.

## Review Triage Log

- Medium, patched. The story now records the scope of the owner verdict and cites the separate AD-11 compatibility conditions through PS05.
- Medium, patched. The matrix records the separate classification and exposure gate and the required evidence on both heads from PS05.
- Medium, patched. The matrix identifies the Platform-owned composition and FrontComposer.AppHost's sample status, and links the old routing proposal to the current decision.
- Low, patched. The receipt includes the exact package-mode MSBuild invocation and the resolved values.
