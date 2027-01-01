---
title: "Native Admin UI composition fails JWT validation"
ticket: 17
status: built
interactive: true
review: high
baseline_revision: "7fd6c173cb9dc71ece5cac4cc423574352375971"
---

# Admin UI authentication verification · 1 January 2027

**All four original HTTP cases and six negative startup controls passed.**
The Development fixture supplied a key and an empty authority. EventStore
binds the human bearer to `EventStore:Authentication` and reports validation
errors under `Authentication:JwtBearer`. After restoring the missing inputs,
the private pipeline also needed the SDK's HTTP inventory middleware and
named human policy. The [private test host](../../tests/Hexalith.Parties.EventStoreAdminUI.TestHost/PrivateAdminUiComposition.cs#L26)
now uses those protections on Razor and static assets. It leaves unmatched
requests at 404 without re-executing a protected error page.

## Candidate and reproduction

Linux, .NET SDK 11.0.101, Builds and module CLI 6.27.1, EventStore 8.2.0,
Memories 4.6.0. Used `run-with-temp`, a disposable copy of the baseline
plus all existing working changes for Bugs #14–16 and the same 11 direct
owners. The [standalone Release build](../../docs/development-guide.md#2-build)
passed before and after with zero warnings and errors, all-level dependency
audits from low severity and warnings as errors. No production, owner,
dependency, CI or gitlink changes.

Ran the [ticket reproduction](bug-native-admin-ui-composition-fails-jwt-validation.md#reproduction)
on that first build. Exit 2, four failures, zero skips. Both discovery rows,
the assets/authentication case and Razor each threw `OptionsValidationException`
with `Authentication:JwtBearer:Issuer must be configured.` The JWT-only
correction exposed three private security-enrollment failures and a native
HTTP 401. The authenticated page then exposed two obsolete text assertions.

## Verification & AC Proof

Used `dotnet test --project "tests/$t/$t.csproj" -c Release --no-build --no-restore --filter-class "$t.$cls"`.
The two classes below are in `Hexalith.Parties.IntegrationTests.Topology`.
The original class still contains four cases. Both classes also passed with
conflicting environment values for issuer, authority, key, indexed algorithms,
audiences, inventory contract and HTTPS port.

| ID | Implementation (file:line) | Executed Test / Command | Observed Result |
| --- | --- | --- | --- |
| BUG-01 | [Isolated inputs](../../tests/Hexalith.Parties.IntegrationTests/Topology/PrivateAdminUiCompositionTests.cs#L135) and [host security](../../tests/Hexalith.Parties.EventStoreAdminUI.TestHost/PrivateAdminUiComposition.cs#L32) | PrivateAdminUiCompositionTests | Both hosts started and reported `Bearer/human-bearer`. Each host has independent random signing and sidecar credentials. The native UI token provider supplied the authenticated requests. |
| BUG-02 | [Startup controls](../../tests/Hexalith.Parties.IntegrationTests/Topology/PrivateAdminUiAuthenticationTests.cs#L15) | PrivateAdminUiAuthenticationTests | 6/6. Both hosts refused each of missing issuer, 30-byte signing key and RS256 with a symmetric key. Each failure matched the owner's options type and sole expected diagnostic. |
| BUG-03 | [Native comparison](../../tests/Hexalith.Parties.IntegrationTests/Topology/PrivateAdminUiCompositionTests.cs#L180) | Discovery, privateClient=false | Anonymous HTTP 401. Authenticated sidecar GET returned 200, exactly `[]`, no Location. See comparison scope below. |
| BUG-04 | [Private discovery](../../tests/Hexalith.Parties.IntegrationTests/Topology/PrivateAdminUiCompositionTests.cs#L40) | Discovery, privateClient=true | No matched endpoint, HTTP 404 and no Location with an HTTPS redirect target configured. |
| BUG-05 | [Asset bytes](../../tests/Hexalith.Parties.IntegrationTests/Topology/PrivateAdminUiCompositionTests.cs#L75) | PrivateUiServesExactNativeAssetsAndRetainsAuthentication | Authenticated `css/app.css`, `js/interop.js` and `js/download.js` each matched both the bound source and host output. |
| BUG-06 | [Fluent bundle](../../tests/Hexalith.Parties.IntegrationTests/Topology/PrivateAdminUiCompositionTests.cs#L81) | Same assets case | HTTP 200, nonempty `text/css`. |
| BUG-07 | [Anonymous requests](../../tests/Hexalith.Parties.IntegrationTests/Topology/PrivateAdminUiCompositionTests.cs#L69) | Same assets case | HTTP 401 for `/secured-control`, `/settings` and `/css/app.css`. |
| BUG-08 | [Razor assertions](../../tests/Hexalith.Parties.IntegrationTests/Topology/PrivateAdminUiCompositionTests.cs#L101) | PrivateUiRendersTheNativeRazorApplication | Authenticated settings page matched the pinned title, full preferences message, app CSS, interop, download and Blazor scripts. No generic error, authentication failure or access denial. |
| BUG-09 | [Original class](../../tests/Hexalith.Parties.IntegrationTests/Topology/PrivateAdminUiCompositionTests.cs#L26) | PrivateAdminUiCompositionTests | 4/4 after correction and 4/4 again on the final combined build. Exit 0, zero skipped. |
| BUG-10 | [Initial fixture](../../tests/Hexalith.Parties.IntegrationTests/Topology/PrivateAdminUiCompositionTests.cs#L135) | Unmodified pre-#17 class on the combined candidate | Reproduced 4/4 failures. The no-change condition did not apply. |

## Approved comparison scope

- The [pinned owner](../../references/Hexalith.EventStore/src/Hexalith.EventStore.Admin.UI/AdminUIServiceExtensions.cs#L215)
  is outbound-only. The native pipeline without a discovery handler returned
  401 on the anonymous request. The approved HTTP-only comparison adds the
  real Dapr `MapSubscribeHandler().RequireEventStoreChannel()` in the fixture
  only. It returned the actual empty subscription list. The redirect middleware
  reported no HTTPS port. A separate diagnostic with port 443 returned 307 on
  that comparison and still returned 404 on the private client. This result
  does not qualify stock or dual-port native discovery.
- Checked the actual HTML for both v7.3.0 strings. Neither
  “Settings - Hexalith EventStore” nor “Configure admin dashboard preferences.”
  appeared. The approved assertions require the exact [current title](../../references/Hexalith.EventStore/src/Hexalith.EventStore.Admin.UI/Pages/Settings.razor#L8)
  “Settings - Event Store Admin” and [current message](../../references/Hexalith.EventStore/src/Hexalith.EventStore.Admin.Abstractions/Deferred/DeferredCapabilityCatalog.cs#L222)
  “Editable Admin dashboard preferences are deferred to the Admin shell and accessibility slice.”

## Artifact and regressions

The native UI came from `23bcf15b2730e408a3cf2667663bda2960015d31`.
The final local `qualified/prepared.json` SHA-256 was
`a2cc1b34e12a597d8b9ebc85a6cab545834c4ca3e5fabc57561d091501acd624`.
Verified the owner receipt digest, all 392 file hashes and five public
8.2.0 archives from `73f7c664e8323be142acf45e5019de3c5e33e31b`.
Admin.Abstractions, Client, Contracts, ServiceDefaults and SignalR DLLs
matched the archive entries in both the host and integration outputs.
Both copies of the UI assembly matched the owner's build.

| Regression | Final passed / total |
| --- | ---: |
| PartiesAuthenticationCompositionTests | 2 / 2 |
| NativeAdminUiBuildProfileTests including older owners, drift and refusals | 33 / 33 |
| NativeAdminUiAssetStagingTests | 3 / 3 |
| AspireRuntimePreparationTests | 234 / 234 |
| EventStoreGatewayRoutingTests on standalone, catalog and explicit 8.2.0 | 82 / 82 each |
| AppHostTenantsTopologyTests | 34 / 34 |
| ProjectionTransportPackageTests | 3 / 3 |
| MemoriesRefreshCompilationTests | 56 / 56 |
| PrivateCatalogWorkloadAuthenticationTests | 6 / 6 |
| PartiesAspireTopologyFixtureTests | 21 / 21 |
| Hexalith.Parties.Tests full assembly | 3,132 / 3,132 |

All rows exited 0 with zero skips. Used
`dotnet tests/Hexalith.Parties.Tests/bin/Release/net11.0/Hexalith.Parties.Tests.dll`
for the full assembly. For the two extra routing runs, built that project
with the same Release flags and separate `--artifacts-path` directories,
with and without `-p:HexalithEventStoreVersion=8.2.0`, then ran each DLL
with `-class Hexalith.Parties.Tests.Gateway.EventStoreGatewayRoutingTests`.
`git diff --check` and `bash scripts/check-no-warning-override.sh` passed.
Compared the 30 original changed or untracked files by SHA-256. Only
`.gitattributes` gained an appended CRLF block, preserving its original bytes.

## Review

High depth, four independent session-model reviewers in two waves plus a
fresh independent gap sweep. Reviewed control flow, cross-file behavior,
test coverage and contracts. Fixed the confirmed findings below. The sweep
found no further issues. No rejected findings. Scanned the before and final
composition logs for JWTs, signing material, bearer headers and channel
tokens. Independent inspection of sanitized output found no credentials.

- [Discovery](../../tests/Hexalith.Parties.IntegrationTests/Topology/PrivateAdminUiCompositionTests.cs#L144) now exercises an explicit redirect
  target on the private host. Confirmed and documented the HTTP-only scope
  of the approved native comparison above.
- [Topology clients](../../tests/Hexalith.Parties.IntegrationTests/Topology/PartiesTopologyIsolationTests.cs#L389) now use HTTPS directly for
  protected UI requests so redirect handling cannot discard the bearer.
  The sample UI also required a bearer. Kept the unauthenticated discovery
  probe on HTTP with automatic redirects off.
- The [Development fixture](../../tests/Hexalith.Parties.IntegrationTests/HealthChecks/PartiesAspireTopologyFixture.cs#L333) lacked the symmetric
  algorithm and skipped both UI receiver configurations for external OIDC.
  The [new model test](../../tests/Hexalith.Parties.IntegrationTests/Topology/PartiesAspireTopologyFixtureTests.cs#L170) reproduced the missing
  authority, exit 2 with 19 passes and one failure. The three final cases
  verify HS256, loopback OIDC and HTTPS OIDC. Both OIDC cases select RS256
  with no symmetric key. Only the HTTP loopback realm permits HTTP metadata.

**NOT VERIFIED** — live distributed or browser execution and hosted CI.
`dotnet tool run hexalith-module -- debug --manifest module/hexalith.module-manifest.v2.json`
exited 2 with HXR012. The isolated Dapr home did not report CLI 1.19.1
and runtime 1.19.3. Additional classes exited 0 with environment-gated
skips. PartiesTopologyIsolationTests passed 3 with one live concurrent mTLS
case skipped. PartiesPublishEnvironmentTests passed 13 with seven live
Memories Production startup cases skipped. These require the seeded topology
and owned Redis/FalkorDB resources respectively. The HTTPS clients and live
OIDC exchange therefore remain unqualified. Bug #14 retains its separate
Platform HXW011 hold. Bug #18's runtime rebuild was outside this run.
