# Hexalith.Parties

Hexalith.Parties is a ready-to-deploy party management business module for people and organizations. Public command and query traffic enters through Hexalith.EventStore; the `parties` service runs an EventStore SDK domain-service host behind that gateway, consumers use the typed .NET client package, and `parties-ui` provides a Blazor Server BFF for Admin and Consumer portals.

> **GDPR Notice:** Crypto-shredding is enabled by default, but the bundled `LocalDevKeyStorageBackend` is in-memory and dev-only. **Do not store regulated EU personal data** until a production KMS or secret-store-backed key provider is provisioned. See [deployment-guide.md](docs/deployment-guide.md) for the runtime ownership boundary.

## Key Features

- **EventStore gateway & SDK domain host** -- Public ingress uses `POST /api/v1/commands` and `POST /api/v1/queries` (`Domain="party"`); `parties` owns `PartyAggregate` and SDK projection/query handlers.
- **Typed client & contracts** -- `Hexalith.Parties.Client` (`IPartiesCommandClient`, `IPartiesQueryClient`) and `Hexalith.Parties.Contracts` hide EventStore envelope plumbing.
- **Parties UI & RCLs** -- `parties-ui` hosts `Hexalith.Parties.AdminPortal` (`/admin/parties*`), `Hexalith.Parties.ConsumerPortal` (`/me*`), and `<hexalith-party-picker>` (`Hexalith.Parties.Picker`) with FrontComposer, FluentUI V5, host-owned OIDC, and WCAG 2.2 AA gates.
- **Aspire helper & event subscription** -- `Hexalith.Parties.Aspire` wires the separately built Parties server via `AddHexalithPartiesServer(eventStore, daprConfigPath)` without depending on the server package; DAPR pub/sub emits party events for downstream subscribers.

## Quick Start

Set `HEXALITH_DAPR_HOME` to a prepared isolated Dapr home ([prerequisites](docs/getting-started.md#prerequisites)), initialize only this checkout's direct references, and start the Platform-managed local topology:

```bash
git clone https://github.com/Hexalith/Hexalith.Parties.git
cd Hexalith.Parties
git submodule update --init references/Hexalith.Platform references/Hexalith.Builds references/Hexalith.Commons references/Hexalith.EventStore references/Hexalith.FrontComposer references/Hexalith.PolymorphicSerializations references/Hexalith.Tenants references/Hexalith.Memories references/Hexalith.McpCli
dotnet tool restore
dotnet tool run hexalith-module -- debug --manifest module/hexalith.module-manifest.v2.json
```

The local tool manifest pins module tool **6.28.0** and requires Aspire CLI **17.0.2** (on shared Linux hosts, see [HXR025 during parallel builds](docs/getting-started.md#hxr025-during-parallel-builds-on-linux)). Stop the run with `dotnet tool run hexalith-module -- down --manifest module/hexalith.module-manifest.v2.json --run-id <run-id>`.

**Legacy hosting scope:** `Hexalith.Parties.AppHost`, Aspire helpers, UI, the [retained `parties-mcp` host](#legacy-compatibility-surfaces), and sample hosts remain frozen for continuity (`aspire run --apphost src/Hexalith.Parties.AppHost`). Provision an active Hexalith.Tenants membership before sending Parties commands.

## Security & Deployment Boundary

The internal DAPR access-control policy (`src/Hexalith.Parties.AppHost/DaprComponents/accesscontrol.parties.yaml`) is deny-by-default and permits only the `eventstore` app ID to invoke the 13 SDK domain routes: `/process`, `/query`, `/admin/operational-index-metadata`, `/project`, `/project/v2`, `/project/v2/reconcile`, `/replay-state`, `/project/rebuild/v1`, `/project/rebuild/shared/v1`, `/project/rebuild/stage/v1`, `/project/rebuild/commit/v1`, `/project/rebuild/abort/v1`, and `/project/rebuild/verify/v1` (with the documented local `accesscontrol.eventstore-admin.yaml` exception in [event-publishing.md](docs/event-publishing.md)). Runtime deployment orchestration is externally owned; this repository publishes immutable workload images and retains only local AppHost wiring.

## Project Structure & Inventory

The repository contains **15 projects under `src` plus one sample project**, **18 runnable .NET test projects plus three support hosts, one contracts artifact, and one runtime-artifact graph** (`Hexalith.Parties.EventStoreGateway.TestHost`, `Hexalith.Parties.EventStoreAdminUI.TestHost`, `Hexalith.Parties.EventStoreSample.TestHost`, `Hexalith.Parties.EventStoreSample.Contracts.TestArtifact`, and `Hexalith.Parties.RuntimeArtifacts`), alongside Platform qualification suites and Playwright E2E coverage. See [McpCli, Platform, and Project Structure Reference](docs/mcpcli-and-platform-reference.md) for the full source tree, enrolled McpCli command/read declarations, and Platform-owned test profiles.

## Legacy Compatibility Surfaces

These versioned compatibility binaries are not retired and stay outside every Hexalith.Platform composition:

- `Hexalith.Parties.Mcp` (`parties-mcp`): exposes `create_party`, `get_party`, `find_parties`, `update_party`, and `delete_party` over the typed client. Retirement remains blocked pending the [Parties migration inventory](https://github.com/Hexalith/Hexalith.McpCli/blob/c70ca9784da393cb1929741c6a6c9564717eace5/_bmad-output/implementation-artifacts/parties-migration-inventory-v1.md) and [owner approval](https://github.com/Hexalith/Hexalith.McpCli/blob/c70ca9784da393cb1929741c6a6c9564717eace5/_bmad-output/implementation-artifacts/evidence/story-5-4-owner-approval/owner-approval.json) gates.

## Documentation

- [Getting Started Guide](docs/getting-started.md) -- Local deployment and EventStore-fronted walkthrough
- [McpCli, Platform & Project Structure Reference](docs/mcpcli-and-platform-reference.md) -- Full tree, McpCli declarations, and Platform suites
- [Architecture Overview](docs/architecture.md) -- System topology, test lanes, and design decisions
- [CI & Build Gate](docs/ci.md) -- Package mode, ACL rendering, and verification pipelines
- [Accessibility Contract](docs/accessibility.md) -- Parties UI WCAG 2.2 AA guardrails
- [Tenants Access Projection](docs/tenant-access-projection.md) -- Event-driven tenant access state and fail-closed rules
- [Embeddable Party Picker](docs/frontend/party-picker.md) -- Blazor/custom-element picker integration

## Prerequisites & License

- [.NET 11 SDK](https://dot.net) (`11.0.101`; packages and hosts target `net11.0` / ASP.NET Core `11.0.0`)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) and Git
- Licensed under the [MIT License](LICENSE).
