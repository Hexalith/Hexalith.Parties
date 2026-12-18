# Deployment Boundary

Hexalith.Parties no longer keeps runtime deployment manifests or cluster apply scripts in this repository.

This repository owns:

- Source code for the `parties`, `parties-mcp`, and `parties-ui` workloads.
- Current local Aspire/Dapr topology and G8 rollback entry point in
  `src/Hexalith.Parties.AppHost/`.
- GitHub Actions publication of Parties-owned container images to Zot.

The approved target ownership after G8 parity is:

- `Hexalith.EventStore.Aspire` owns reusable security and domain-module helpers.
- `Hexalith.FrontComposer.AppHost` or an explicitly approved platform AppHost
  owns the canonical integrated EventStore/Tenants/Parties local topology.
- The Parties AppHost is retired only after topology, security, publish, and
  typed-client parity are accepted; until then it remains the rollback surface.

FrontComposer ownership is the approved target rather than proof that migration
is already complete. Its owner must explicitly preserve or replace
`parties-mcp`, standalone `parties-ui`, and the Parties Docker/Kubernetes/ACA
publish-target behavior before the current AppHost can be retired.

The retained AppHost sets both `ASPNETCORE_ENVIRONMENT` and `DOTNET_ENVIRONMENT`
to `Production` on every project resource in publish mode, including the optional
Memories and sample services. Local runs retain their launch-profile settings
and environment overrides.

Publishing with the retained AppHost also requires `PartiesUi:OidcClientSecret`
through AppHost configuration, for example the `PartiesUi__OidcClientSecret`
environment variable supplied by your secret store. A missing, empty, or whitespace-only value stops AppHost model
construction before publishing artifacts. The AppHost maps this value to the UI
container's `Authentication__OpenIdConnect__ClientSecret`; an external orchestrator
deploying images directly supplies that runtime variable. Local runs continue to
use the local Keycloak client secret.

Runtime deployment orchestration is externally owned. The orchestrator must consume immutable image tags from:

- `registry.hexalith.com/parties`
- `registry.hexalith.com/parties-mcp`
- `registry.hexalith.com/parties-ui`

See [ci.md](ci.md) for the GitHub Actions publish contract, required secrets, and image tag policy.

## Consumer privacy contact

Before enabling `/me/consent` for consumers, set `Parties:ConsumerPortal:PrivacyContactUrl`
on the `parties-ui` host. For environment-based deployment, use
`Parties__ConsumerPortal__PrivacyContactUrl`. Point it to the team's monitored
HTTPS contact page (for example, `https://privacy.example.org/objections`) or
a `mailto:` URI for its monitored inbox. The team must be able to review
objections and reply within a month.

An empty or invalid setting leaves the right-to-object notice visible and
reports that the privacy contact is unavailable.

## Local Development

Use Aspire for local development:

```bash
dotnet aspire run --project src/Hexalith.Parties.AppHost
```

Local Dapr component YAML remains under `src/Hexalith.Parties.AppHost/DaprComponents/` and is scoped to local development only. Do not treat those files as production deployment manifests.

This command and path describe the current compatibility topology. After the G8
owner proof and consumer parity gate complete, use the approved platform AppHost
entry point documented by its owner instead.

Actor-to-SDK read-model cutovers require the [migration rehearsal and handoff](read-model-migration.md). DW-58 remains open until the deployment owner records deployed cutover and rollback proof.

## Runtime Requirements

The external deployment orchestrator is responsible for:

- Selecting an immutable image tag published by GitHub Actions.
- Providing registry pull credentials for Zot.
- Supplying environment-specific Dapr components, subscriptions, resiliency policy, access control, ingress, secrets, and platform dependencies.
- Validating image signatures, vulnerability scan policy, and promotion gates.

The historical in-repo `deploy/` Kubernetes, Dapr, and Zot manifests were retired after container publication moved to GitHub Actions.
