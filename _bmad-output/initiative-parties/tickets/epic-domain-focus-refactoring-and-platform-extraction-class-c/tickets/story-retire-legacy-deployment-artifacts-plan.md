---
ticket: 13
type: "refactor"
title: "Retire legacy in-repo deployment artifacts"
status: "done"
---

# Spec 8.13: Retire Legacy In-Repo Deployment Artifacts

Status: done
Owner: Amelia (Developer)
Created: 2026-07-08
Source change proposal: `_bmad-output/initiative-parties/sprint-change-proposal-2026-07-08-retire-legacy-deployment-artifacts/sprint-change-proposal-2026-07-08-retire-legacy-deployment-artifacts.md`

## Intent

Remove retired deployment artifacts that no longer match the current operating model.

## Scope

- Delete the historical `deploy/` tree.
- Delete the retired static deployment-validation test project and fixtures.
- Add `Hexalith.Parties.Ci.Tests` for GitHub Actions/Zot publication contract checks.
- Replace deployment-validation test lane references with a `ci` lane.
- Update active docs to state that runtime deployment orchestration is external.
- Keep local Aspire/Dapr development components under `src/Hexalith.Parties.AppHost/DaprComponents/`.

## Non-Goals

- No runtime deployment orchestrator in this repository.
- No replacement Kubernetes, Dapr, or Zot manifests in this repository.
- No deletion or rewrite of historical BMAD story evidence.

## Validation

- `rg` active-file sweep for retired deployment paths returns no matches.
- `dotnet test tests/Hexalith.Parties.Ci.Tests/Hexalith.Parties.Ci.Tests.csproj --configuration Release`.
- `pwsh -NoProfile -File scripts/test.ps1 -Lane ci -Configuration Release`.
- `pwsh -NoProfile -File scripts/publish-parties-containers.ps1 -DryRun`.
- Registry API-key prefix scan returns no matches.
- GitHub Actions `Publish Parties Containers` run `28947711733` publishes tag `0.0.0-preview.0.667`.
- Zot manifest HEAD checks for `parties`, `parties-mcp`, and `parties-ui` at `0.0.0-preview.0.667` return `HTTP 200`.

## Acceptance criteria from the v6 epic breakdown

As a release maintainer,
I want obsolete in-repo deployment manifests and validators removed,
so that operators cannot accidentally follow a retired Kubernetes/Dapr/Zot path.

**Given** Parties-owned containers are now published to Zot by GitHub Actions
**When** the repository is updated
**Then** the retired in-repo Kubernetes, Dapr, Zot, and static deployment-validation
artifacts are deleted.

**And** the remaining active docs state that this repository owns source, local
development topology, CI, and Parties-owned container publication only.

**And** runtime deployment manifests, platform dependencies, Dapr production
components, ingress, pull secrets, scans, signatures, and promotion gates are
owned by the external deployment orchestrator.

## v7 requirement trace

- [R13](../epic-domain-focus-refactoring-and-platform-extraction-class-c.md#requirements) — migrated coverage; the preceding acceptance and evidence records retain their original scope.
