---
title: 'Refuse ephemeral key custody outside Development'
type: feature
ticket: '1'
created: '2026-12-19'
status: built
baseline_revision: '7b2e94abe3dd01c0a8f908702a71d7c8d3d3e0a8'
route: full
route_source: auto
risk: high
review: quick
review_source: pinned
lenses_ran:
  - quick
review_loop_iteration: 1
context:
  - _bmad-output/initiative-parties/parties-ui-prd/parties-ui-prd.md
  - _bmad-output/initiative-parties/sprint-change-proposal-2026-11-20/sprint-change-proposal-2026-11-20.md
  - _bmad-output/initiative-parties/architecture/epic-8-domain-focus-2026-07-06/epic-8-domain-focus-2026-07-06.md
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Traces:** REQ-01, REQ-02, REQ-03, REQ-04, REQ-05, REQ-06, GATE-KMS, I8

**Problem:** `Hexalith.Parties` unconditionally registers the in-memory `LocalDevKeyStorageBackend` with `Parties:CryptoShredding:IsEnabled=true` by default and has no startup guard outside Development, so a non-Development restart silently destroys all encryption keys and renders regulated personal data unrecoverable.

**Approach:** Register a fail-closed startup lifecycle guard in `Hexalith.Parties` that refuses host startup whenever `!IHostEnvironment.IsDevelopment()`, `Parties:CryptoShredding:IsEnabled` is `true`, and the active `IKeyStorageBackend` is `LocalDevKeyStorageBackend` (or missing), emitting a secret-free critical diagnostic naming the durable key-backend requirement while allowing custom `IKeyStorageBackend` registrations before or after `AddParties`.

## Boundaries & Constraints

**Always:**
- Enforce `GATE-KMS` startup refusal slice and Epic 8 `I8` no-leak diagnostics: fail closed for every non-Development environment (`!IHostEnvironment.IsDevelopment()`, including `Production`, `Staging`, and custom names) when crypto-shredding is enabled without a durable `IKeyStorageBackend`.
- Keep `Parties:CryptoShredding:IsEnabled` (default `true`) strictly independent of `Parties:Compliance:GdprFeaturesActive` (default `false`); toggling `GdprFeaturesActive` must never bypass or weaken the key-custody guard.
- Keep diagnostics and exceptions free of key material, tenant IDs, party IDs, raw config secrets, and PII; use source-generated `[LoggerMessage]`.
- Keep one C# type per `.cs` file and preserve existing Development/Aspire and bare-`ServiceCollection` test workflows.

**Never:**
- Do not modify `src/Hexalith.Parties.Security/` (Story 8.7 rollback surface) or public `IKeyStorageBackend` contracts in `src/Hexalith.Parties.Contracts/`.
- Do not implement a production KMS vendor adapter or claim the deployment-owned restart and second-replica replay portion of `GATE-KMS` is closed.
- Do not modify `src/Hexalith.Parties.AppHost/` or `src/Hexalith.Parties.Mcp/` (frozen legacy hosts).

## I/O & Edge-Case Matrix

| ID | Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----|----------|--------------|---------------------------|----------------|
| REQ-01 | Non-Dev default custody | `Environment` is `Production`, `Staging`, or custom (`QA`); `IsEnabled=true` (default); `LocalDevKeyStorageBackend` | Host fails startup before listening or invoking DAPR | Throw `OptionsValidationException` for `CryptoShreddingOptions` |
| REQ-02 | Failure diagnostic & no-leak | Same non-Dev refusal; synthetic secret/tenant config values present | Critical structured log and exception name durable `IKeyStorageBackend` requirement and `LocalDevKeyStorageBackend`; zero secrets, tenant IDs, or PII | Log `LogLevel.Critical` before throwing `OptionsValidationException` |
| REQ-03 | Development default preserved | `Environment` is `Development` (case-insensitive); default config & `LocalDevKeyStorageBackend` | Host boots and serves health/domain readiness normally; no custody refusal logged | No error expected |
| REQ-04 | Crypto-shredding disabled | `Environment` is `Production`; `Parties:CryptoShredding:IsEnabled=false`; default backend | Host boots without refusing startup or requiring a durable backend | No error expected |
| REQ-05 | Durable provider admitted | `Environment` is `Production`; `IsEnabled=true`; custom non-ephemeral `IKeyStorageBackend` registered before or after `AddParties` | Host completes startup without refusal | No error expected |
| REQ-06 | Compliance flag separation | `Environment` is `Production`; `Parties:Compliance:GdprFeaturesActive=true`; `IsEnabled=true`; `LocalDevKeyStorageBackend` | Startup refusal remains active identically to REQ-01 | Throw `OptionsValidationException` + Critical log |
| I8 | Missing backend in non-Dev | `!IsDevelopment()`; `IsEnabled=true`; no `IKeyStorageBackend` registered | Guard fails closed rather than silently succeeding | Throw `OptionsValidationException` + Critical log |

</frozen-after-approval>

## Code Map

- `src/Hexalith.Parties/Program.cs` (lines 53–60) -- builds `WebApplication app` and runs top-level startup checks before `app.Run()`; invoke `app.Services.GetRequiredService<CryptoShreddingKeyCustodyStartupGuard>().Validate()` immediately after `builder.Build()` so bare non-Development hosts fail with a single `OptionsValidationException` before `StartupValidator` (JWT validation), EventStore startup validators, Kestrel, or DAPR.
- `src/Hexalith.Parties/Extensions/PartiesServiceCollectionExtensions.cs` (lines 148–161) -- binds `CryptoShreddingOptions` with `ValidateOnStart()` (do NOT attach an `IKeyStorageBackend`-resolving `.Validate<IServiceProvider>(...)` delegate here) and unconditionally calls `services.AddSingleton<IKeyStorageBackend, LocalDevKeyStorageBackend>()`. Change to `TryAddSingleton` and register `CryptoShreddingKeyCustodyStartupGuard` as a shared singleton + `IHostedService`.
- `src/Hexalith.Parties/Compliance/MvpComplianceWarning.cs` -- existing compliance constants (`Parties:Compliance:GdprFeaturesActive`); keep untouched and independent from key-custody guard.
- `src/Hexalith.Parties/HealthChecks/PartyReadModelHealthCheck.cs` (lines 58–68) -- reference pattern for source-generated `[LoggerMessage]` in `Hexalith.Parties` (`Hexalith.Parties.csproj` already wires `_RestoreLoggerMessageGenerator`).
- `src/Hexalith.Parties.Contracts/Security/IKeyStorageBackend.cs` & `CryptoShreddingOptions.cs` -- read-only contracts (`ConfigurationSection = "Parties:CryptoShredding"`, `IsEnabled = true`). Do not modify.
- `src/Hexalith.Parties.Security/LocalDevKeyStorageBackend.cs` -- `public sealed class LocalDevKeyStorageBackend : IKeyStorageBackend`. Do not modify.
- `src/Hexalith.Parties.Security/PartyPayloadProtectionService.cs` (lines 27, 77) -- reads `IOptionsMonitor<CryptoShreddingOptions>.CurrentValue` on requests; proves why `CryptoShreddingOptions` validation must never resolve `IKeyStorageBackend` from DI.
- `tests/Hexalith.Parties.Tests/Security/SecurityRegistrationTests.cs` (lines 84–98) -- existing host startup `OptionsValidationException` template using `HealthEndpointIntegrationTests.HealthTestFactory`.
- `tests/Hexalith.Parties.Tests/HealthChecks/HealthEndpointIntegrationTests.cs` (lines 344–414) -- `HealthTestFactory` (`WebApplicationFactory<Program>`); note lines 373–376 overwrite `Authentication:JwtBearer:*` *after* applying `settings`, so any test overriding `Authentication:JwtBearer:SigningKey` must do so inside `WithWebHostBuilder`.
- `tests/Hexalith.Parties.Tests/Projections/ProjectionPlatformAdapterTests.cs` (lines 88–97) -- bare `ServiceCollection` test calling `AddParties` without `IHostEnvironment` and resolving `PartyPayloadProtectionService`; must stay unbroken.
- `docs/index.md` (line 88) & `docs/architecture.md` (line 299) -- note the new non-Development startup refusal while keeping `GATE-KMS` explicitly `unverified` pending deployment-owner restart and replica replay proof.

## Tasks & Acceptance

**Execution:**
- [x] `src/Hexalith.Parties/Compliance/CryptoShreddingKeyCustodyStartupGuard.cs` -- create `internal sealed partial class` implementing `IHostedLifecycleService` with `[LoggerMessage(EventId = 1, Level = LogLevel.Critical)]`, a `Validate()` method (idempotent once succeeded via `Interlocked.Exchange` so `StartingAsync` does not re-resolve `IKeyStorageBackend`), and strict non-null `IHostEnvironment` injection -- enforces fail-closed non-Development startup refusal without `OptionsFactory` re-entrancy or repeated root-scope resolution.
- [x] `src/Hexalith.Parties/Extensions/PartiesServiceCollectionExtensions.cs` -- keep `CryptoShreddingOptions` binding/logging without any `IKeyStorageBackend`-resolving `.Validate(...)` delegate, switch `IKeyStorageBackend` default registration from `AddSingleton` to `TryAddSingleton`, and register `CryptoShreddingKeyCustodyStartupGuard` as a shared singleton (`TryAddSingleton`) plus `IHostedService` (`TryAddEnumerable` forwarding to the singleton) -- admits durable `IKeyStorageBackend` before or after `AddParties`, avoids options re-entrancy, and covers non-`Program.cs` generic hosts while leaving bare-`ServiceCollection` tests untouched.
- [x] `src/Hexalith.Parties/Program.cs` -- call `app.Services.GetRequiredService<CryptoShreddingKeyCustodyStartupGuard>().Validate();` immediately after `WebApplication app = builder.Build();` (before `app.Run()`) -- ensures bare `ASPNETCORE_ENVIRONMENT=Production` hosts throw a single `OptionsValidationException` directly before `StartupValidator` (JWT validation), EventStore security validators, Kestrel, or DAPR.
- [x] `tests/Hexalith.Parties.Tests/Security/CapturingStartupLoggerProvider.cs` (plus one-type-per-file companions `CapturedStartupLogEntry.cs`, `CapturingStartupLogger.cs`, `StubDurableKeyStorageBackend.cs`, and `OptionsReadingDurableKeyStorageBackend.cs` if needed) -- create thread-safe test `ILoggerProvider` and durable test stubs -- enables deterministic verification of REQ-02 logs and REQ-05 options-reading durable backends.
- [x] `tests/Hexalith.Parties.Tests/Security/KeyCustodyStartupGuardTests.cs` -- add host startup (`WebApplicationFactory<Program>` + `HostApplicationBuilder`) and direct unit tests covering REQ-01..REQ-06, bare default Production config throwing `OptionsValidationException` directly (not `AggregateException`), durable `IKeyStorageBackend` reading `IOptions<CryptoShreddingOptions>.Value` and `IOptionsMonitor<CryptoShreddingOptions>.CurrentValue` in its constructor without cycle/overflow, single-resolution idempotency, pre/post-`AddParties` durable provider admission, missing-backend fail-closed behavior, and non-vacuous no-leak assertions (overriding `Authentication:JwtBearer:SigningKey` inside `WithWebHostBuilder`) -- proves every matrix row and prevents regressions.
- [x] `docs/index.md` and `docs/architecture.md` -- update the stale "no production guard" note to reflect non-Development startup refusal while keeping `GATE-KMS` explicitly unverified -- keeps architecture and index guidance accurate without overclaiming gate closure.

**Acceptance Criteria:**
- REQ-01, REQ-02: WHEN the built `Hexalith.Parties` host boots with `ASPNETCORE_ENVIRONMENT=Production` and default configuration, the process shall exit non-zero immediately before listening or invoking DAPR, logging a secret-free `Critical` diagnostic naming the durable `IKeyStorageBackend` requirement.
- REQ-03, REQ-04, REQ-05, REQ-06: WHEN automated unit, integration, and topology test suites run, all existing Development hosts and bare-`ServiceCollection` tests shall continue passing and every I/O Matrix scenario shall pass.

## Implementation Notes

- **Startup validation ordering in .NET 11:** On `net11.0`, `Host.StartAsync` executes `StartupValidator.ValidateAsync` (all `.ValidateOnStart()` registrations) before `IHostedLifecycleService.StartingAsync`, and `AddEventStoreDomainService` also registers `EventStoreDomainServiceSecurityStartupValidator` as an `IHostedLifecycleService` before `AddParties`. To ensure the key-custody diagnostic fires first even on bare `ASPNETCORE_ENVIRONMENT=Production` default config (without masking by JWT or EventStore credential validation) while keeping bare-`ServiceCollection` tests unbroken, `AddParties` registers `CryptoShreddingOptions` `.Validate<IServiceProvider>(CryptoShreddingKeyCustodyStartupGuard.ValidateAtStartup, CryptoShreddingKeyCustodyStartupGuard.FailureMessage).ValidateOnStart()` first alongside `AddHostedService<CryptoShreddingKeyCustodyStartupGuard>()`. `ValidateAtStartup` skips only when `IHostEnvironment` is absent (bare `ServiceCollection` tests), while `CryptoShreddingKeyCustodyStartupGuard` (`IHostedLifecycleService`) strictly requires non-null `IHostEnvironment` and runs the same shared `ValidateCustody` check in `StartingAsync`.
- **One C# type per file:** Supporting test types were placed in dedicated files (`CapturedStartupLogEntry.cs`, `CapturingStartupLogger.cs`, `CapturingStartupLoggerProvider.cs`, `StubDurableKeyStorageBackend.cs`, `KeyCustodyStartupGuardTests.cs`).
- **Loop 1 re-derivation (2026-12-19):** Removed `OptionsBuilder<CryptoShreddingOptions>.Validate<IServiceProvider>(...)` completely; `Program.cs` now invokes `app.Services.GetRequiredService<CryptoShreddingKeyCustodyStartupGuard>().Validate()` immediately after `builder.Build()` while `AddParties` registers the shared singleton guard + `IHostedService` forwarding with success-idempotent `_validated` flag. Added `OptionsReadingDurableKeyStorageBackend.cs`, single-resolution and non-caching failure tests, direct `OptionsValidationException` bare-Production test, and non-vacuous `WithWebHostBuilder` canary signing-key assertion (20/20 tests passing; live `ASPNETCORE_ENVIRONMENT=Production` binary exits 134 immediately with direct `OptionsValidationException` and Critical EventId=1 log before JWT or EventStore startup).
- **Pass 2 patches (2026-12-19):** Wrapped `Program.cs` guard invocation in `try/catch` calling `app.DisposeAsync().AsTask().GetAwaiter().GetResult()` before rethrowing so async logging providers flush the `Critical` diagnostic on refusal; switched `ProductionHost_ResolvesDurableKeyStorageBackendOnlyOnceAcrossProgramAndHostedLifecycleAsync` to `AddTransient<IKeyStorageBackend>` and asserted `ShouldBeSameAs` between `IHostedService` and the singleton guard.

## Plan Change Log

- **Loop 1 (2026-12-19):**
  - **Triggering findings:** Quick review Findings #1 (re-entrant `OptionsFactory<CryptoShreddingOptions>` cycle and repeated root-scope `IKeyStorageBackend` resolution via `Validate<IServiceProvider>(ValidateAtStartup, ...)`) and #3 (bare non-Development startup throwing `AggregateException` after JWT validation instead of a direct `OptionsValidationException` before JWT validation), plus #2 (`HealthTestFactory` overwriting `Authentication:JwtBearer:SigningKey` after `settings`).
  - **What was amended:** Updated `Code Map`, `Tasks & Acceptance`, and `Design Notes` to remove `.Validate<IServiceProvider>(...)` from `AddOptions<CryptoShreddingOptions>()`, add a direct `app.Services.GetRequiredService<CryptoShreddingKeyCustodyStartupGuard>().Validate()` call in `src/Hexalith.Parties/Program.cs` immediately after `builder.Build()` (before `app.Run()`), make `CryptoShreddingKeyCustodyStartupGuard` a shared singleton + `IHostedLifecycleService` with success-idempotent validation (`_validated`), add explicit tests for durable backends reading `IOptions<CryptoShreddingOptions>`/`IOptionsMonitor<CryptoShreddingOptions>` and bare Production throwing `OptionsValidationException` directly, and override `Authentication:JwtBearer:SigningKey` inside `WithWebHostBuilder` in the REQ-02 no-leak test.
  - **Known-bad state avoided:** Never resolve `IKeyStorageBackend` inside `OptionsBuilder<CryptoShreddingOptions>.Validate(...)` (causes `Lazy<T>` re-entrancy / `StackOverflowException` for durable backends reading `CryptoShreddingOptions` and repeats resolution on `IOptionsMonitor.CurrentValue`), never rely on `.ValidateOnStart()` ordering to preempt `PartiesAuthenticationOptions` (produces `AggregateException` after JWT validation), and never pass `Authentication:JwtBearer:SigningKey` only in `HealthTestFactory(settings)` (overwritten at `HealthEndpointIntegrationTests.cs:375`).
  - **KEEP instructions:** Keep one C# type per file (`CapturedStartupLogEntry`, `CapturingStartupLogger`, `CapturingStartupLoggerProvider`, `StubDurableKeyStorageBackend`, `KeyCustodyStartupGuardTests`), keep `TryAddSingleton<IKeyStorageBackend, LocalDevKeyStorageBackend>()`, keep source-generated `[LoggerMessage(EventId = 1, Level = LogLevel.Critical)]` with blank-environment `"Unknown"` fallback and secret-free message, keep `ConfigureProductionHostSettings` for REQ-04/REQ-05 valid Production host boots, keep `HostApplicationBuilder` pre/post-`AddParties` durable provider tests, keep accurate `docs/index.md` and `docs/architecture.md` updates keeping `GATE-KMS` unverified, and keep `src/Hexalith.Parties.Security/`, `src/Hexalith.Parties.Contracts/`, `AppHost`, and `Mcp` untouched.

## Review Triage Log

### Pass 1 (lenses: `quick`) — Verdicts: high=0, medium=2, low=1, false=0, maybe-false=0

| # | Location | Verdict | Route | Evidence |
|---|----------|---------|-------|----------|
| 1 | `PartiesServiceCollectionExtensions.cs:58-63`, `CryptoShreddingKeyCustodyStartupGuard.cs:43-66,91-113` | `medium` | `bad_plan` | Verified against `PartyPayloadProtectionService.cs:27,77`: `.Validate<IServiceProvider>(ValidateAtStartup, ...)` runs inside `OptionsFactory<CryptoShreddingOptions>.Create` (`Lazy<T>` value factory) and on `IOptionsMonitor<CryptoShreddingOptions>.CurrentValue` cache creation, causing re-entrancy failure/overflow for any durable `IKeyStorageBackend` reading `CryptoShreddingOptions` and repeating root-scope `GetService<IKeyStorageBackend>()` calls. Root cause was the plan's inaccurate .NET 11 `StartupValidator` vs `StartingAsync` ordering claim. |
| 2 | `KeyCustodyStartupGuardTests.cs:78-135`, `HealthEndpointIntegrationTests.cs:364-376` | `low` | `patch` (moot — rolled into Loop 1 `bad_plan` re-derivation) | Verified in `HealthEndpointIntegrationTests.cs:375`: `HealthTestFactory.ConfigureWebHost` unconditionally overwrites `Authentication:JwtBearer:SigningKey` after applying `settings`, leaving the synthetic signing-key no-leak check vacuous unless set in `WithWebHostBuilder`. |
| 3 | `PartiesServiceCollectionExtensions.cs:56-63,84-89`, `KeyCustodyStartupGuardTests.cs:51-76` | `medium` | `bad_plan` | Verified in live `ASPNETCORE_ENVIRONMENT=Production` boot and `KeyCustodyStartupGuardTests.cs:62`: `StartupValidator.ValidateAsync` runs all `.ValidateOnStart()` validators including `ValidatePartiesAuthenticationOptions` and throws `AggregateException`, contradicting `REQ-01` (`OptionsValidationException`), the code comment ("before JWT validation"), and the test's name. Shared root cause with #1. |

### Pass 2 (lenses: `quick`) — Verdicts: high=0, medium=1, low=1, false=0, maybe-false=0

| # | Location | Verdict | Route | Evidence |
|---|----------|---------|-------|----------|
| 1 | `src/Hexalith.Parties/Program.cs:53-55` | `medium` | `patch` | Verified: `Program.cs` calls `app.Services.GetRequiredService<CryptoShreddingKeyCustodyStartupGuard>().Validate()` before `app.Run()` without disposing `app` on exception; `ConsoleLoggerProvider` and OTel logging flush buffered logs on `Dispose()`, so throwing before `app.Run()` can drop the `REQ-02` `Critical` diagnostic. Fix by disposing `app` in a `catch` block before rethrowing. |
| 2 | `tests/Hexalith.Parties.Tests/Security/KeyCustodyStartupGuardTests.cs:357-386` | `low` | `patch` | Verified: registering the counting factory with `AddSingleton<IKeyStorageBackend>` invokes the factory at most once regardless of repeated `GetService<IKeyStorageBackend>()` calls, making the single-resolution check vacuous. Fix by using `AddTransient<IKeyStorageBackend>` and asserting the `IHostedService` guard is `ReferenceEquals` to the singleton `CryptoShreddingKeyCustodyStartupGuard`. |

## Design Notes

- **Why `Program.cs` post-`Build()` validation + shared singleton `IHostedLifecycleService` (and NOT `OptionsBuilder<CryptoShreddingOptions>.Validate`):**
  1. On `.NET 11`, `Host.StartAsync` invokes `StartupValidator.ValidateAsync` (all `.ValidateOnStart()` validators, aggregating failures into `AggregateException`) before `IHostedLifecycleService.StartingAsync`, and `AddEventStoreDomainService` registers an earlier `IHostedLifecycleService`. Calling `app.Services.GetRequiredService<CryptoShreddingKeyCustodyStartupGuard>().Validate()` in `src/Hexalith.Parties/Program.cs` immediately after `WebApplication app = builder.Build();` (before `app.Run()`) guarantees bare `ASPNETCORE_ENVIRONMENT=Production` hosts throw a single `OptionsValidationException` directly before JWT validation, EventStore startup validation, Kestrel, or DAPR.
  2. Never attach an `IKeyStorageBackend`-resolving `.Validate<IServiceProvider>(...)` delegate to `AddOptions<CryptoShreddingOptions>()`: `OptionsFactory.Create` runs inside `Lazy<T>` and `IOptionsMonitor.CurrentValue`, which causes re-entrancy cycles for durable backends that read `CryptoShreddingOptions` and repeats root-scope resolution at runtime.
  3. Registering `CryptoShreddingKeyCustodyStartupGuard` as a shared singleton (`TryAddSingleton`) and forwarding `IHostedService` (`TryAddEnumerable(ServiceDescriptor.Singleton<IHostedService, CryptoShreddingKeyCustodyStartupGuard>(static sp => sp.GetRequiredService<CryptoShreddingKeyCustodyStartupGuard>()))`) ensures: (a) strict non-null `IHostEnvironment` with zero fail-open branches; (b) `StartingAsync` still enforces custody for non-`Program.cs` `HostApplicationBuilder` hosts; (c) marking `_validated = 1` via `Interlocked.Exchange` only *after* validation succeeds makes `StartingAsync` a no-op once `Program.cs` has validated (avoiding duplicate `GetService<IKeyStorageBackend>()` calls); and (d) bare-`ServiceCollection` unit tests (`ProjectionPlatformAdapterTests`) never instantiate or run the guard.

```csharp
public void Validate()
{
    if (Volatile.Read(ref _validated) != 0)
    {
        return;
    }

    if (!_options.Value.IsEnabled || _hostEnvironment.IsDevelopment())
    {
        _ = Interlocked.Exchange(ref _validated, 1);
        return;
    }

    IKeyStorageBackend? backend = _serviceProvider.GetService<IKeyStorageBackend>();
    if (backend is not null and not LocalDevKeyStorageBackend)
    {
        _ = Interlocked.Exchange(ref _validated, 1);
        return;
    }

    string env = string.IsNullOrWhiteSpace(_hostEnvironment.EnvironmentName) ? "Unknown" : _hostEnvironment.EnvironmentName;
    LogEphemeralKeyCustodyRefused(_logger, env);
    throw new OptionsValidationException(Options.DefaultName, typeof(CryptoShreddingOptions), [FailureMessage]);
}
```

## Verification

**Commands:**
- `dotnet build Hexalith.Parties.Standalone.slnx --configuration Release` -- expected: 0 warnings, 0 errors.
- `dotnet test --project tests/Hexalith.Parties.Tests/Hexalith.Parties.Tests.csproj --no-build --no-restore --configuration Release --filter-class Hexalith.Parties.Tests.Security.KeyCustodyStartupGuardTests` -- expected: all REQ-01..REQ-06 and edge-case tests pass.
- `pwsh scripts/test.ps1 -Lane unit` -- expected: all 13 unit test projects pass.
- `pwsh scripts/test.ps1 -Lane integration` -- expected: all 3 integration test projects pass (verifying no existing test host breaks outside Development).
- `pwsh scripts/test.ps1 -Lane topology` -- expected: topology test project passes (or record exact environment blocker if Docker/Dapr/Aspire runtime is unavailable).
- `ASPNETCORE_ENVIRONMENT=Production dotnet src/Hexalith.Parties/bin/Release/net11.0/Hexalith.Parties.dll` -- expected: immediate non-zero exit with Critical log and `OptionsValidationException` naming durable `IKeyStorageBackend` requirement and zero secrets.
- `python3 references/Hexalith.Builds/check.py` and `bash scripts/check-no-warning-override.sh` -- expected: exit 0.
