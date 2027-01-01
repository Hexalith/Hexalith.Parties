---
id: 15
type: bug
title: "Duplicate dapr-sidecar check blocks Parties startup"
covers: []
invariants: []
context:
  - "_bmad-output/backlog/bug-package-build-fails-with-eventstore-8-2-0-result.md"
  - "_bmad-output/initiative-parties/initiative-parties.md"
  - "docs/ci.md"
  - "docs/development-guide.md"
  - "_bmad-output/initiative-parties/architecture/epic-8-domain-focus-2026-07-06/epic-8-domain-focus-2026-07-06.md"
after: []
refined: true
hitl: false
risk: high
severity: P1
---

# Duplicate dapr-sidecar check blocks Parties startup

## Description

The Parties domain host fails before it can serve health probes or enforce some startup checks. Restore a single working sidecar readiness check across supported host compositions. This is the first development priority.

## Reproduction

1. Use the [verified package candidate](../initiative-parties/initiative-parties.md#compatibility-verification) with EventStore 8.2.0. Bare `7fd6c173` fails earlier during routing compilation.
2. Run `dotnet tests/Hexalith.Parties.Tests/bin/Release/net11.0/Hexalith.Parties.Tests.dll`. Expect valid hosts to start. Instead, the direct or inner exception is `System.ArgumentException : Duplicate health checks were registered with the name(s): dapr-sidecar (Parameter 'registrations')`.
3. Match these 23 failures to the archived list. The seven [Memories failures](bug-memories-4-6-0-refresh-is-disabled.md) have a separate cause.

| Class under `Hexalith.Parties.Tests` | Failed cases | Regression focus |
| --- | ---: | --- |
| `HealthChecks.HealthEndpointIntegrationTests` | 12 | Probe status, configured components, disabled search cleanup |
| `Erasure.PartyErasureObservabilityAndHealthTests` | 1 | Overdue work and missing credentials |
| `Security.KeyCustodyStartupGuardTests` | 6 | Development and permitted production starts, single backend resolution |
| `Security.SecurityRegistrationTests` | 4 | Store binding, round trips and three invalid names |

## Cause hypothesis

The EventStore domain SDK and Parties both register the same named check. Inspect the final service registrations in the real host. The SDK probes outbound HTTP. A test double for the older Dapr client alone may miss that call.

## Acceptance criteria

- **BUG-01** WHEN a valid Parties host starts with EventStore 8.2.0, the host shall expose exactly one SDK-owned `dapr-sidecar` readiness registration.
- **BUG-02** WHEN a supported composition lacks SDK sidecar registration, the host shall retain one effective sidecar readiness probe.
- **BUG-03** WHEN all required dependencies are healthy, `/ready` shall report Healthy with HTTP 200 for both disabled and healthy enabled Tenants configurations.
- **BUG-04** IF the sidecar, state store or enabled Tenants dependency fails in isolation, THEN `/ready` shall return 503.
- **BUG-05** IF the sidecar or state store is unavailable, THEN `/health` shall return 503.
- **BUG-06** WHILE a running host loses a dependency, `/alive` shall return 200.
- **BUG-07** IF only pub/sub, read models, Memories or erasure monitoring degrades, THEN `/health` shall report Degraded with HTTP 200.
- **BUG-08** WHILE only a diagnostic check degrades, `/ready` shall report Healthy with HTTP 200.
- **BUG-09** WHEN a health response is public, the host shall exclude private identifiers, credentials and backend details.
- **BUG-10** IF the security store name is blank, THEN startup shall refuse the configuration before Dapr operations.
- **BUG-11** IF production uses ephemeral custody with shredding enabled, THEN startup shall refuse that backend.
- **BUG-12** WHEN the four suites run, the candidate shall pass all 23 previously failing cases without skips.
- **BUG-13** IF the current candidate already satisfies these checks, THEN the developer shall record no-change proof in the result.

## Verification

Run each full class above using the shared command. Add a regression that fails on duplicate registration through production composition. Inspect name, `ready` tag, Unhealthy failure status and three-second bound. Exercise the real SDK probe against controlled `GET /v1.0/healthz/outbound` responses (204, non-204, timeout, recovery). Count one outbound request per sidecar evaluation. Check the report status as well as HTTP codes because both Healthy and Degraded map to 200. Exercise the fallback with `ConfiguredComponentHealthCheckTests` and `DaprSidecarHealthCheckTests`.

Prove configured store and pub/sub names, diagnostic entries and cleanup through internal health reports or observed calls. Keep the SDK's public redaction intact. Exercise custody refusal and audit/rotation round trips. Rerun the full assembly and `Gateway.EventStoreGatewayRoutingTests` (82 original cases). Report any residual failures by name, including any newly exposed by startup.

## References

- Evidence — [Bug #14, later failures](bug-package-build-fails-with-eventstore-8-2-0-result.md#later-failures-and-holds)
- Scope and dependencies — [Parties compatibility order](../initiative-parties/initiative-parties.md#package-compatibility-order)
- Verification — [candidate and controls](../initiative-parties/initiative-parties.md#compatibility-verification) · [CI product boundary](../../docs/ci.md#product-boundary)
- Architecture — [Epic 8 readiness and rollback, I1a](../initiative-parties/architecture/epic-8-domain-focus-2026-07-06/epic-8-domain-focus-2026-07-06.md#L169)

## Notes

- High risk because a false ready signal can admit traffic without command dependencies. Independently check that an unrelated duplicate still fails registration validation.
- Preserve the SDK readiness dependencies and publisher behavior. Do not mask duplicates by renaming probes, clearing registrations or changing only fixtures. Keep the existing rollback surface and automatic erasure hold.
