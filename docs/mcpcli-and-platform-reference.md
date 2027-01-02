# McpCli, Platform Suite, and Project Structure Reference

This reference retains detailed operational notes linked from [README.md](../README.md).

## Project Structure

The repository contains **15 projects under `src` plus one sample project**, **18 runnable .NET test projects plus three support hosts, one contracts artifact and one runtime-artifact graph** (`Hexalith.Parties.EventStoreGateway.TestHost`, `Hexalith.Parties.EventStoreAdminUI.TestHost`, `Hexalith.Parties.EventStoreSample.TestHost`, and `Hexalith.Parties.EventStoreSample.Contracts.TestArtifact`), with Playwright E2E coverage alongside them. Adopter-facing packages are the only modules consumers normally reference directly; internal projects are private to the domain-service host.

```text
Hexalith.Parties/
  src/
    Hexalith.Parties.AppHost/        # Aspire orchestration (entry point, dev-only)
    Hexalith.Parties.Aspire/         # Platform composition helper; no server package dependency
    # Adopter-facing
    Hexalith.Parties.Client/         # Typed EventStore gateway client (IPartiesCommandClient / IPartiesQueryClient)
    Hexalith.Parties.Contracts/      # Shared DTOs, commands, events, value objects
    Hexalith.Parties.AdminPortal/    # Protected Admin party records and GDPR RCL
    Hexalith.Parties.ConsumerPortal/ # Protected Consumer /me self-service RCL
    Hexalith.Parties.Picker/         # Embeddable Blazor/custom-element party picker
    Hexalith.Parties.UI/             # Blazor Server browser UI/BFF for Admin and Consumer experiences
    # Retained compatibility
    Hexalith.Parties.Mcp/            # parties-mcp host over the typed client
    # Internal (domain-service-host private — not adopter-facing dependencies)
    Hexalith.Parties.Authentication/ # Internal claims-transformation library (rollback surface)
    Hexalith.Parties/                # SDK domain-service host and PartyAggregate behind EventStore
    Hexalith.Parties.Projections/    # SDK projection/query handlers and read models (internal)
    Hexalith.Parties.Security/       # GDPR payload protection and erasure infrastructure
    Hexalith.Parties.Testing/        # Test utilities
  tests/                             # Unit, integration, and architectural tests
  samples/
    Hexalith.Parties.Sample/         # Sample integration project
  docs/                              # Architecture, onboarding, and operational guides
  references/                        # Direct Hexalith reference submodules
```

## Generic McpCli Command Declarations

The Contracts assembly declares `parties.create-party`, `parties.update-party`, `parties.reactivate-party`, and `parties.deactivate-party` using string identifiers, domain `party`, full CLR command wire names, and root `PartyId` for aggregate routing. Tenant authority remains in the gateway envelope.

Payloads use exact CLR property casing and typed nested values. For example, `parties.create-party` accepts:

```json
{"PartyId":"party-49","Type":"Person","PersonDetails":{"FirstName":"Ada","LastName":"Lovelace"},"ContactChannels":[{"PartyId":"party-49","ContactChannelId":"email-49","Type":"Email","Value":"ada@example.test","IsPreferred":true}]}
```

- Supply IDs explicitly; every child `PartyId` must equal the root. No alias mapping, ID generation, person/organization inference, or read/merge patch is performed.
- McpCli `PartyId` values use ASCII letters or digits plus `.`, `_`, or `-`, start and end with an ASCII letter or digit, and contain at most 128 characters. Legacy braced, parenthesized, and X-format GUID `PartyId` values are rejected by McpCli before Gateway submission.
- Both shared composite validators enforce a maximum **raw UTF-16 length of 512 per string and 4096 combined**, without trimming or rewriting values. The 128-character limit applies to `PartyId`, `ContactChannelId`, `IdentifierId`, and removal ID entries; business identifier `Value` strings retain the 512 UTF-16-unit limit. Explicit null lists and null list items reject; omitted lists retain empty defaults. All checks run before protected aggregate state is accessed.
- Updates supply complete `PersonDetails` or `OrganizationDetails` replacements and/or typed add, update, or removal lists matching the existing party type. A `PartyId`-only update rejects; each `UpdateContactChannels` item must supply at least one of `Type`, `Value`, or `IsPreferred`. Preference is scoped to channel type; moving a preferred channel clears any other preference in the destination type unless `IsPreferred: false` is set.
- `OrganizationDetails.IsNaturalPerson` defaults to `false` on create and is not changed by update detail replacement. Lifecycle operations require an existing unrestricted party with current erasure status `Active`. Repeated soft deactivation is a safe no-op and never performs GDPR erasure.

## Generic McpCli Read Declarations

The enrolled declaration set contains seven operations: `parties.get-party`, `parties.list-parties`, `parties.search-parties`, `parties.create-party`, `parties.update-party`, `parties.reactivate-party`, and `parties.deactivate-party`. Published `Hexalith.McpCli` discovers all seven operations while the five-tool `parties-mcp` host remains a retained compatibility surface.

- Queries use domain `party` and envelope tenant authority. Detail uses wire type `PartyDetail`, projection `party-detail`, compatibility name `PartyDetailProjectionQueryActor`, and root `PartyId`. List and search use wire `PartyIndex` / `PartySearch`, projection `party-index`, compatibility name `PartyIndexProjectionQueryActor`, and aggregate `parties`. Current SDK handlers (`PartyDetailQueryHandler`, `PartyIndexQueryHandler`, `PartySearchQueryHandler`) dispatch directly to canonical read models.
- Erased detail has the same safe not-found outcome as missing detail; inactive detail stays visible. List accepts optional `Type`, `Active`, and inclusive `CreatedAfter`/`CreatedBefore`/`ModifiedAfter`/`ModifiedBefore` instants with explicit offsets. Search accepts `Query`, `Type`, and `Active` with case-insensitive, diacritic-normalized matching; empty/whitespace queries return no matches.
- When envelope `Paging` is present, size defaults to 20 (max 100), position defaults to offset 0, aligned offsets and nonblank cursors are mutually exclusive, and cursors bind query type, tenant, user, filters, and size. When envelope `Paging` is absent, legacy payload `Page`/`PageSize` behavior remains.

## Shared McpCli Access

For offline discovery of enrolled operations, install `dotnet tool install --global Hexalith.McpCli --version 2.0.1` and run `hexalith modules`, `hexalith operations parties`, or `hexalith describe tenants.list-tenants`. Start the MCP server with `hexalith mcp --transport stdio` (five generic tools) and configure a profile via `hexalith config --help` before authorized `query` or `send` submission. Confidential human actions hand off to the owning UI rather than an alternative module endpoint.

## Platform-Owned Integration Suite and Runtime Composition

`tests/Hexalith.Parties.Platform.IntegrationTests` consumes `HEXALITH_TEST_ENVIRONMENT_PATH` through the EventStore shared descriptor fixtures without provisioning services or credentials. From a Platform checkout, run:

```bash
dotnet hexalith-module test --manifest references/Hexalith.Parties/module/hexalith.module-manifest.v2.json --profile platform-source --mode source
dotnet hexalith-module test --manifest references/Hexalith.Parties/module/hexalith.module-manifest.v2.json --profile platform-package --mode package
```

- The platform declaration renderer (`scripts/render-platform-declaration.py`) derives `callers` and `invocationRules` from `src/Hexalith.Parties.AppHost/DaprComponents/accesscontrol.parties.yaml`; `TEMPLATE` in `scripts/platform_declaration.py` owns all other fields. CI validates `python3 scripts/render-platform-declaration.py --check`.
- `Hexalith.Parties.EventStoreExtensions` carries owner-declared canonical intent adapters for catalog composition (packable, non-publishable). Catalog-enabled cohorts require trusted catalog enrollment before readiness or dispatch; packaged tests prepare selected public packages via `scripts/prepare-aspire-runtime-hosts.sh`.
- Isolated package probes use their test build configuration (`Debug` locally, `Release` in CI) and strip inherited source-mapping imports before restoring an independent consumer.
- Public browser calls require the signed `eventstore:surface=ui` claim; agent calls use `agent` when the declared operation permits that surface. The local confidential `hexalith-parties-ui` OAuth client emits this claim; external identity providers must configure it explicitly.
