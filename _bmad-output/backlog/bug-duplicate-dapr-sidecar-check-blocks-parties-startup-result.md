---
title: "Duplicate dapr-sidecar check blocks Parties startup"
ticket: 15
status: built
interactive: true
review: medium
baseline_revision: "7fd6c173cb9dc71ece5cac4cc423574352375971"
---

# Parties startup verification · 31 December 2026

**All 23 startup regressions passed.** The domain SDK now owns the single
outbound readiness check when present. Parties adds its existing Dapr client
probe after registration only if the name is absent. Other registrations,
publishers and startup guards remain in place.

## Candidate and reproduction

Linux, .NET SDK 11.0.101, Builds 6.27.1, EventStore DomainService and
ServiceDefaults 8.2.0, Memories Client.Rest and Contracts 4.6.0. Used
`run-with-temp` copies of the working candidate and verified all 11 direct
owners against the gitlinks. The [Bug #14 patch](bug-package-build-fails-with-eventstore-8-2-0-result.md#verification--ac-proof)
matched the archived `final/candidate.patch` byte for byte before and after.
The separate Bug #15 code, test and whitespace patch has SHA-256
`ede120444758e592a80074ecaf2386b0039c67acde6fdbfcb1f1f9125a25d57d`.

Ran the [standalone Release build](../../docs/development-guide.md#2-build)
before and after. Both passed with all-level audits from low severity, warnings
as errors, zero warnings and zero errors. Ran the assembly directly and each
class below using the [shared commands](../initiative-parties/initiative-parties.md#compatibility-verification).

| EventStore 8.2.0 class under `Hexalith.Parties.Tests` | Original failures | Final passes |
| --- | ---: | ---: |
| `HealthChecks.HealthEndpointIntegrationTests` | 12 | 15/15 |
| `Erasure.PartyErasureObservabilityAndHealthTests` | 1 | 9/9 |
| `Security.KeyCustodyStartupGuardTests` | 6 | 27/27 |
| `Security.SecurityRegistrationTests` | 4 | 4/4 |
| `HealthChecks.ConfiguredComponentHealthCheckTests` | 0 | 3/3 |
| `HealthChecks.DaprSidecarHealthCheckTests` | 0 | 4/4 |
| `Gateway.EventStoreGatewayRoutingTests` | 0 | 82/82 |

The [host](../../src/Hexalith.Parties/Program.cs#L24) adds the SDK before
Parties. Both registered `dapr-sidecar`. On the original candidate 20 cases
threw the duplicate directly and three invalid-store assertions wrapped it.
All 30 failures matched the archive. Replaying the final host composition
test against the original registration reproduced the duplicate.

## Verification & AC Proof

| ID | Implementation (file:line) | Executed Test / Command | Observed Result |
| --- | --- | --- | --- |
| BUG-01 | [Registration](../../src/Hexalith.Parties/HealthChecks/PartiesHealthCheckExtensions.cs#L39) | [Production composition and sampling](../../tests/Hexalith.Parties.Tests/HealthChecks/HealthEndpointIntegrationTests.cs#L54) | One SDK check, tagged ready, no live tag, Unhealthy on failure, three seconds. Secret-store and catalog checks retained. One outbound GET per evaluation, no fallback call. |
| BUG-02 | [Fallback](../../src/Hexalith.Parties/HealthChecks/PartiesHealthCheckExtensions.cs#L33) | [Standalone registration and duplicate control](../../tests/Hexalith.Parties.Tests/HealthChecks/ConfiguredComponentHealthCheckTests.cs#L14), DaprSidecarHealthCheckTests and plain 8.0.0 host | One bounded probe tracked availability. An unrelated duplicate still threw. |
| BUG-03 | [Tenants](../../src/Hexalith.Parties/HealthChecks/PartiesHealthCheckExtensions.cs#L73) | [Enabled and disabled cases](../../tests/Hexalith.Parties.Tests/HealthChecks/HealthEndpointIntegrationTests.cs#L199) | Healthy 200 in both. Disabled Tenants received no call. |
| BUG-04 | [Readiness](../../src/Hexalith.Parties/HealthChecks/PartiesHealthCheckExtensions.cs#L58) | [Outbound failure and recovery](../../tests/Hexalith.Parties.Tests/HealthChecks/HealthEndpointIntegrationTests.cs#L78), enabled Tenants and state-store outages | Unhealthy 503 for each isolated outage. Only 204 passed the outbound check. HTTP 200, 503 and timeout failed. The next 204 recovered. |
| BUG-05 | [Host probes](../../src/Hexalith.Parties/Program.cs#L38) | [Sidecar and store failures](../../tests/Hexalith.Parties.Tests/HealthChecks/HealthEndpointIntegrationTests.cs#L257) | Each independently returned Unhealthy 503 on `/health`. |
| BUG-06 | [SDK mapping](../../src/Hexalith.Parties/Program.cs#L99) | [Running dependency loss](../../tests/Hexalith.Parties.Tests/HealthChecks/HealthEndpointIntegrationTests.cs#L232) | `/alive` stayed 200 during sidecar, store and Tenants failure. |
| BUG-07 | [Diagnostics](../../src/Hexalith.Parties/HealthChecks/PartiesHealthCheckExtensions.cs#L66) | [Read models and Memories](../../tests/Hexalith.Parties.Tests/HealthChecks/HealthEndpointIntegrationTests.cs#L123), pub/sub, [erasure](../../tests/Hexalith.Parties.Tests/Erasure/PartyErasureObservabilityAndHealthTests.cs#L253) | Each returned Degraded 200. Verified overdue counts, missing credentials and recovery. |
| BUG-08 | [Diagnostic tags](../../src/Hexalith.Parties/HealthChecks/PartiesHealthCheckExtensions.cs#L81) | Same four isolated diagnostic outages | `/ready` stayed Healthy 200. |
| BUG-09 | [Writer selection](../../src/Hexalith.Parties/HealthChecks/PartiesHealthCheckExtensions.cs#L47) | [Public response](../../tests/Hexalith.Parties.Tests/HealthChecks/HealthEndpointIntegrationTests.cs#L348), configured components, disabled search cleanup and erasure | Redacted 8.2.0 JSON and status-only fallback. Verified names, data, retained credentials and cleanup via internal reports and observed calls. |
| BUG-10 | [Security registration](../../tests/Hexalith.Parties.Tests/Security/SecurityRegistrationTests.cs#L89) | InvalidSecurityStoreFailsAtStartupBeforeDaprOperations and production round trips | Empty, space and tab refused before Dapr calls. Erasure, audit and rotation round trips passed. |
| BUG-11 | [Custody guard](../../src/Hexalith.Parties/Program.cs#L68) | [Production refusal and permitted starts](../../tests/Hexalith.Parties.Tests/Security/KeyCustodyStartupGuardTests.cs#L38) | Production rejected ephemeral custody with shredding enabled. Allowed starts and single durable backend resolution passed. |
| BUG-12 | [Four affected classes](#candidate-and-reproduction) | Complete class runs | 55/55 including all 23 original failures. Zero skipped. |
| BUG-13 | [Reproducer](bug-duplicate-dapr-sidecar-check-blocks-parties-startup.md#reproduction) | Direct assembly run before editing the host | Exit 1. No-change condition did not apply. |

## Review

Independent medium two-pass review covered registration, callers, public and
internal reports, security and erasure. Confirmed one compatibility finding.
The first fixture assumed the 8.2.0 HTTP transport and JSON on the plain
8.0.0 build. Its 16 endpoint cases failed. With the fallback responding,
the older writer still exposed the configured store name. Fixed both issues
and rechecked with the reviewer. No rejected findings.

**Fallback decision** — Use framework status-only output when Parties supplies the
fallback. This keeps private details out of legacy development responses.
Tools that consumed the older detailed development JSON must use internal
health reports for those details. SDK 8.2.0 retains its own redacted writer.

The plain Release project control used the default 8.0.0 and Memories 4.3.0
with the same audit and warning policy. The six affected and fallback classes
passed 62/62. A separate Kestrel process on 8.2.0 issued one
`GET /v1.0/healthz/outbound` for each controlled sample. The timeout took
3.01 seconds. While state storage was deliberately unavailable, readiness
remained 503 and liveness 200 even after the sidecar recovered.

## Remaining failures and holds

The direct command `dotnet tests/Hexalith.Parties.Tests/bin/Release/net11.0/Hexalith.Parties.Tests.dll`
exited 1 on both runs. Before, 3,085 of 3,115 passed. After, 3,113 of 3,120
passed. Five new cases cover composition, sampling, disabled Tenants, fallback
and duplicate validation. No skips or unrun cases. All seven failures match
[Bug #16](bug-memories-4-6-0-refresh-is-disabled.md) under `Hexalith.Parties.Tests.Search`.

- `PartyMemoryRestClientRecoveryTests.SelectedPackageSendsRefreshRevisionAndAdvertisesItsCompiledCapability`
- `PartyMemoryRecoveryTests.ChangedMappingRetainsCanonicalWorkflowEvidenceForCleanupRetry`
- `PartyMemoryRecoveryTests.SupersededAcknowledgedAttemptSurvivesCurrentRevisionAndRestartUntilTerminalCleanup`
- `PartyMemoryCleanupServiceTests.MissingExpiredOrUnavailableSupersededStatusRetainsOnlyItsUncertainObligation` for transport (0), 404, 410 and 503.

**NOT VERIFIED** — distributed source topology, hosted CI and native profiles.
`dotnet tool run hexalith-module -- debug --manifest module/hexalith.module-manifest.v2.json`
exited 2 with HXR012 on the default isolated Dapr home (runtime 1.19.1,
required 1.19.3). Verified a separate 1.19.3 installation. The package checks
used controlled dependencies.
Bugs #17 and #18 remain separate. [Bug #14 stays blocked on HXW011](../initiative-parties/initiative-parties.md#platform-release-identity).
Story #13 stays development-only. All [qualification and rollout gates](../initiative-parties/initiative-parties.md#next-parties-task),
including automatic erasure, remain unchanged.
