---
ticket: 12
type: "chore"
title: "Parties-only Zot container publish CI"
status: "done"
---

# Spec 8.12: Parties-only Zot Container Publish CI

Status: done
Owner: Amelia (Developer)
Created: 2026-07-08
Source change proposal: `_bmad-output/initiative-parties/sprint-change-proposal-2026-07-08-parties-only-zot-ci-container-publish/sprint-change-proposal-2026-07-08-parties-only-zot-ci-container-publish.md`

## Intent

Publish only the Parties-owned container images to `registry.hexalith.com` from GitHub Actions using the current Zot Keycloak/OIDC + API-key authentication model.

## Scope

- Add a GitHub Actions workflow for `parties`, `parties-mcp`, and `parties-ui`.
- Add a reusable script that publishes those three projects through the .NET SDK container target.
- Use `ZOT_REGISTRY_USERNAME` and `ZOT_REGISTRY_API_KEY` GitHub secrets.
- Preserve immutable SemVer/MinVer tag policy and reject dirty/build-metadata tags.
- Verify pushed Zot manifests after publish.
- Document the CI secret contract and distinguish this Parties-only publish from external runtime deployment orchestration.

## Non-goals

- No Kubernetes deployment or manifest apply.
- No publication of EventStore, Tenants, Memories, Sample, Redis, or FalkorDB images.
- No `latest` or mutable tag policy.
- No committed API key or operator credential.

## Validation

- Focused CI tests cover workflow, script, and documentation contracts.
- Script dry-run validates repository selection and tag validation without pushing.
- Direct CI test project run passes locally.
- Live registry read checks for existing `0.0.0-preview.0.506` manifests return `200` for `parties`, `parties-mcp`, and `parties-ui`.
- GitHub Actions run `28943231201` published tag `0.0.0-preview.0.662` to Zot on 2026-07-08.
- Live registry manifest checks for `0.0.0-preview.0.662` return `200` for `parties`, `parties-mcp`, and `parties-ui`.

## Acceptance criteria from the v6 epic breakdown

As a release operator,
I want GitHub Actions to publish the `parties`, `parties-mcp`, and `parties-ui`
container images to Zot at `registry.hexalith.com`,
so that Parties images are available in the registry without running the full
Kubernetes publish/apply flow.

**Given** the workflow runs on a push to `main`, a `v*` tag, or manual dispatch
**When** it publishes containers
**Then** it publishes exactly `parties`, `parties-mcp`, and `parties-ui` to Zot
using immutable SemVer/MinVer image tags and no `latest` tag.

**And** it authenticates with `ZOT_REGISTRY_USERNAME` and
`ZOT_REGISTRY_API_KEY`, where the API key is generated after Keycloak/OIDC login
and replaces the password for Docker-compatible clients.

**And** it does not apply runtime deployment manifests and does not require
non-Parties images to exist at the same tag.

**And** CI tests pin the workflow/script repository list, tag policy, manifest
verification, secret hygiene, and runtime-deployment boundary.

## v7 requirement trace

- [R12](../epic-domain-focus-refactoring-and-platform-extraction-class-c.md#requirements) — migrated coverage; the preceding acceptance and evidence records retain their original scope.
