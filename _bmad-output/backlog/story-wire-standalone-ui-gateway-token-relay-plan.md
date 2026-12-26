---
title: 'Relay gateway authorization in the standalone Parties UI'
type: bugfix
ticket: '3'
created: '2026-12-20'
status: done
baseline_revision: 'ab401ee0aef2f4c740007a2cf8775c0f0f978abc'
route: full
route_source: pinned
risk: high
review: thorough
review_source: pinned
lenses_ran: [blind-hunter, edge-case-hunter, verification-gap, intent-alignment]
review_loop_iteration: 0
context:
  - "_bmad-output/initiative-parties/parties-ui-prd/parties-ui-prd.md"
  - "_bmad-output/initiative-parties/architecture/architecture.md"
  - "_bmad-output/initiative-parties/ux-parties-2026-06-09/DESIGN.md"
  - "_bmad-output/initiative-parties/ux-parties-2026-06-09/EXPERIENCE.md"
  - "_bmad-output/initiative-parties/sprint-change-proposal-2026-11-20/sprint-change-proposal-2026-11-20.md"
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Traces** REQ-01 through REQ-08, audit-standalone-token-relay

The standalone host registers the gateway clients without the authorization used by the embedded module. Reuse FrontComposer's session-bound relay and preserve the existing sign-in and freshness behavior.

## Boundaries & Constraints

**Always** Keep host-owned OIDC and server-only credentials (FR-Shell, D5), self-scoped consumer operations (D3, NFR3), scoped lifetimes with ValidateScopes enabled (ADR-030), and degraded metadata (NFR2).

**Never** Add public endpoints, change gateway principals, expand the frozen host, redesign UI flows or branding, or address Story 4's stale admin search results.

## I/O & Edge-Case Matrix

| ID | Scenario | Input / State | Expected behavior | Error handling |
|---|---|---|---|---|
| REQ-01 | Read | Signed in | When a user loads a profile, the query shall carry their bearer token. | Deny missing credentials |
| REQ-02 | Update | Signed in | When a user saves a profile, the command shall carry their bearer token. | Deny missing credentials |
| REQ-03 | GDPR | Signed in | When a user invokes GDPR, the request shall carry their bearer token. | Deny missing credentials |
| REQ-04 | Read | Expired | If a session expires, reads shall yield SignInRequired. | No record returned |
| REQ-05 | Update | Expired | If a session expires, writes shall yield SignInRequired. | No mutation |
| REQ-06 | Concurrent consumers | Two bound sessions | When consumers overlap, each shall read and update only their own record with their own token. | Deny cross-party access |
| REQ-07 | Containment | Success and error | When relaying authorization, the host shall keep OIDC tokens server-side. | No tokens or raw authorization in logs or browser responses |
| REQ-08 | Freshness | Authenticated degraded query | When both headers arrive, the caller shall observe degradation and stale age. | Preserve unrelated write behavior |

</frozen-after-approval>

## Code Map

- `src/Hexalith.Parties.UI/Program.cs` owns the OIDC gate, server security, optional clients and test fixture overrides. `src/Hexalith.Parties.UI/Extensions/PartiesUiServiceCollectionExtensions.cs` already wires all three named clients.
- `src/Hexalith.Parties.UI/Services/SelfScopedPartiesClient.cs` derives identity per operation. Keep its API. `src/Hexalith.Parties.UI/Services/ConsumerProfileEditClient.cs` catches generic failures. Use the existing 401 mapping in `src/Hexalith.Parties.UI/Status/StatusPresentation.cs` and challenge in `src/Hexalith.Parties.UI/Components/Account/RedirectToChallenge.razor`.
- `src/Hexalith.Parties.Client/HttpPartiesQueryClient.cs` posts to api/v1/queries. The degraded handler currently inspects only GET and captures a separate factory scope.

## Tasks & Acceptance

- [x] In `tests/Hexalith.Parties.UI.Tests/StandaloneGatewayRelayTests.cs`, boot Program with WebApplicationFactory, real security events, controlled time and recording gateway transport. Exercise the matrix through the typed clients, overlapping circuits and SSR. Inspect cookie contents, markup, errors and logs with synthetic token markers.
- [x] In `src/Hexalith.Parties.UI/Program.cs` and `src/Hexalith.Parties.UI/Extensions/PartiesUiServiceCollectionExtensions.cs`, share client registration, keep fixtures last and remove saved ticket tokens after FrontComposer captures them.
- [x] In `src/Hexalith.Parties.UI/Services/` handle missing relay and gateway 401 in the calling scope. Trigger the existing sign-in challenge before generic failure handling. Keep 403 distinct.
- [x] In `src/Hexalith.Parties.UI/Services/DegradedResponseHeaderHandler.cs` capture query POST headers and retain GET behavior using caller-scoped state. Extend `tests/Hexalith.Parties.UI.Tests/DegradedResponseHeaderHandlerTests.cs` for isolation and unrelated POSTs.

**Acceptance criteria**

- When authentication or gateway settings are absent, the standalone host shall still boot with scope validation.
- When sign-in is required, the challenge shall preserve the local return URL.
- When the browser fixture is enabled, the UI and accessibility suite shall work with its existing overrides.

## Implementation Notes

The standalone host uses FrontComposer's named-client authorization and discards saved tokens before cookie issuance. The relay clears stale request credentials, denies missing tokens before transport, and tells the active router when to challenge. SSR sends the HTTP redirect directly because a page can catch navigation exceptions. Freshness uses the current circuit or request, including POST queries. Fixtures replace the clients after registration.

Release passed with 498 UI tests. OverlappingCircuits exercises REQ-01–03, REQ-06 and REQ-08. ExpiryOnSameClients and GatewayDenial cover REQ-04–05. MismatchedSessionSubject and ServerRendering verify isolation and containment (REQ-06–07). Playwright passed 86 tests. Temporary workspaces used SDK 11.0.101. A simultaneous topology attempt exhausted test process threads on an earlier run. Isolated repetitions passed.

Live qualification remains outstanding. The debug command below returned HXR015 with Aspire 17.0.0, then HXR012 with the default Dapr home. With temporary Aspire 17.0.1 and Dapr CLI 1.19.1 / runtime 1.19.3, the topology stalled waiting for EventStore and Parties. The run was stopped and cleaned up. The manifest also lacks the standalone UI and OIDC provider. In-process tests use synthetic sessions and a recording gateway.

Review patches preserve explicit credentials for embedding hosts, normalize tenant claims before capture, cap relay lifetime at ticket expiry, reject a different configured tenant and prevent retry under a changed session. A one-minute HttpOnly marker bounds repeated automatic sign-in on the same path. The second denial returns HTTP 401 with scripts disabled to prevent a new circuit from restarting the challenge. Failed reads preserve the previous freshness snapshot. The final Release build had zero warnings and all 508 tests passed, including 18 standalone relay cases. No marker or raw bearer header appeared in the detailed test log.

Live two-user OIDC and gateway qualification passed on 26 December 2026 against the unmodified Release standalone `Hexalith.Parties.UI` binary (`af5ab8fc`, zero `src/` changes) via the opt-in test `StandaloneOidcGatewayRelayQualificationTests` (`PARTIES_LIVE_OIDC_RELAY_QUALIFICATION=true`, `DAPR_MTLS_RUNTIME_PROFILE=1.19.3`, elapsed `105.562s`, 0 errors/failures/skips). The run booted an ephemeral `quay.io/keycloak/keycloak:26.6.4` realm (`hexalith`, RS256 JWKS, `hexalith-parties-ui` Authorization Code client), packaged EventStore `7.6.0` gateway with active matching route catalog (`PartiesDevelopmentCatalogBootstrap`), Dapr `1.19.3` mTLS control plane, fresh Redis, `parties`, `tenants`, and `memories`. Public `Authentication:JwtBearer` stayed strictly pinned to Keycloak RS256 JWKS (direct gateway probes returned `401` anonymous, `401` forged HS256, and `403` cross-tenant RS256), while internal Dapr workload assertions used `Authentication:WorkloadJwtBearer`. Across two isolated Playwright Chromium browsers (`consumer-a` / `partyIdA`, `consumer-b` / `partyIdB`) and `61` proxied gateway requests (`5` unique RS256 bearer tokens): concurrent `/me` reads (`8` each, zero cross-reads, REQ-01/REQ-06), cross-party URL tampering (`/me?partyId=B`, `/me/edit?partyId=B`, `0` cross-party calls) and `/admin/parties` middleware denial (`/Account/AccessDenied`, REQ-06), concurrent `/me/edit` updates (`Alice-Live Alpha-Verified` and `Bob-Live Beta-Verified`, `UpdatePartyComposite:202`, verified in direct Redis streams as `PersonDetailsUpdated` attributed to each user's Keycloak `sub`, REQ-02/REQ-06), GDPR relay on `/me/consent` (`RecordConsent:202` persisted across reload) and `/me/privacy` (`GetProcessingRecords:200`, `GetErasureStatus:200`, `ExportPartyData:200` + `Download JSON`, `EraseParty:202`, `CancelPartyErasure:202` + `"Deletion request cancelled."`, verified in Redis streams on `partyIdA` with zero GDPR events on `partyIdB`, REQ-03), degraded freshness headers (`X-Service-Degraded: true`, `X-Stale-Data-Age: 42`) on live RS256 client and browser queries (REQ-08), and real `12s` Keycloak access-token expiry (`waitMs=12669`) challenging both `/me` read (`302 /authentication/challenge?returnUrl=%2Fme` -> Keycloak login, REQ-04) and already-open `/me/edit` interactive save (force-load `/authentication/challenge?returnUrl=%2Fme%2Fedit` -> Keycloak login, REQ-05) with `0` post-expiry gateway requests and Party B unmutated in gateway and Redis. Scanning all captured browser cookies, HTTP headers/HTML bodies, SignalR WebSocket frames, `localStorage`/`sessionStorage` (`1,123,336` bytes), and flushed `Hexalith.Parties.UI` stdout/stderr logs (`472,445` bytes) found zero raw bearer tokens, zero JWT signature segments, and zero `Authorization: Bearer` headers (REQ-07). Teardown left zero qualification containers, temp directories, or UI processes.

## Plan Change Log

## Review Triage Log

Pass 1 covered 2 high, 15 medium, 4 low, 1 false, 2 maybe-false.

| Review observation | Verdict | Route | Evidence and action |
|---|---|---|---|
| Blind 1 · Tenant aliases | medium | patch | The transformer derives the canonical tenant after ticket receipt. Normalize it before FrontComposer captures credentials. |
| Blind 2 · Repeat challenge | medium | patch | A rejected fresh login can immediately redirect again. Bound repeated SSR challenges. |
| Blind 3 · GDPR denial | medium | patch | Throwing from the handler skips the GDPR client's 401 result and the erasure adapter reports a transient failure. Return a sanitized response. |
| Blind 4 · Embedded authorization | medium | patch | The embedded opt-in previously kept an explicit Authorization header. Restrict compulsory handling to standalone. |
| Blind 5 · Cancellation | medium | patch | A late 401 can redirect the current page. Observe cancellation before requesting navigation. |
| Blind 6 · Failed reads | medium | patch | A failed headerless query cleared the warning. Update only on successful reads. |
| Blind 7 · Interactive coverage | medium | patch | Manual activation bypassed the inbound handler and router. Exercise the registered handler and full-load navigation. |
| Blind 8 · Tenant mismatch | high | patch | The typed client uses the configured tenant. Reject mismatched identity before transport and assert envelope tenant. |
| Blind 9 · Forbidden responses | low | patch | The client sanitizes authorization detail but tests did not check both exceptions or rendered denial. Add marker checks. |
| Edge 1 · Retry identity | high | patch | Service defaults install standard resilience and the relay reevaluates credentials per send. Keep retries tied to the originating session. |
| Edge 2 · Canceled redirect | medium | patch | The router reads the current URI even for abandoned operations. Check cancellation before signaling. |
| Edge 3 · Persistent 401 | medium | patch | OIDC returns to the failed resource. Limit automatic rechallenge on that return. |
| Edge 4 · Freshness on failure | medium | patch | The old data remains on failed reads. Preserve its freshness until a successful read. |
| Edge 5 · Concurrent status | low | patch | Separate assignments could interleave on concurrent completions. Publish one snapshot. |
| Edge 6 · 403 assertions | low | patch | The test checked status alone. Inspect the error text too. |
| Verification 1 · Circuit navigation | medium | patch | Removing interactive navigation would leave the original SSR checks passing. Assert forced navigation with query string. |
| Verification 2 · GDPR age | low | patch | The identical profile and consent ages masked lost capture. Use different ages and verify preservation after erasure. |
| Verification 3 · Success logs | medium | patch | The overlapping clients had an independent logger. Check it after all successful calls. |
| Verification 4 · Embedded opt-out | medium | patch | Existing composition tests never sent an opted-out request. Add a configured transport test. |
| Intent · Embedded scope | medium | patch | The reset handler altered embedding hosts. Retain the original optional relay. |
| Intent · Real persistence | maybe-false | defer | High impact if deployed isolation fails. Confirm stored results and cross-party denial with real sessions once the local or hosted gateway is ready. |
| Intent · Interactive expiry | medium | patch | A router test covers the interactive branch. The live OIDC round trip remains part of deployment qualification. |
| Intent · Actual header and browser traffic | maybe-false | defer | High impact if credentials surface or headers disappear. Inspect authenticated browser traffic and actual forwarded headers during live qualification. |
| Intent · Optional startup | false | reject | The observation describes no missing behavior. Optional host runs and the browser suite both passed. |

## Design Notes

FrontComposer resolves the active circuit before HTTP context on each send. Its token store binds session, subject and tenant and checks expiry. Reuse this behavior without caching scoped state in pooled handlers. Verify denial even when the relay would otherwise forward an anonymous request.

## Verification

- `dotnet build tests/Hexalith.Parties.UI.Tests -c Release -m:1` and `dotnet test --project tests/Hexalith.Parties.UI.Tests/Hexalith.Parties.UI.Tests.csproj --configuration Release --no-build --no-restore` should pass.
- Run `npm run test:ui` from `tests/e2e` and check for startup and accessibility regressions.
- Run `dotnet tool run hexalith-module -- debug --manifest module/hexalith.module-manifest.v2.json`. When available, qualify both users' own reads and updates, cross-party denial and expiry through real OIDC and EventStore. Report environmental blockers separately.

Use `run-with-temp COMMAND [ARGUMENT ...]` for disposable verification jobs. Keep temporary copies, feeds and build outputs under `$TMPDIR`, save useful logs outside it and wait for child work to finish.
