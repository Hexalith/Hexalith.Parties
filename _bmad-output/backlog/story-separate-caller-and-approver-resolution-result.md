---
title: "Verify callers and resolve predefined approvers separately"
ticket: 12
status: done
interactive: false
review: high
baseline_revision: "eb242e26fec0f1c20308ccdae6d2083e65db72c0"
---

# Story 12 verification · 2026-12-31

**Implementation complete for development.** All ten [requirements](story-separate-caller-and-approver-resolution.md#requirements) passed. Two independent consumer processes passed 149 checks each. The coordinated suite passed 131 tests, including the 64 [Story 11](story-maintain-current-human-bindings-result.md) cases. Production remains disabled. [Story 13](story-verify-installed-parties-identity.md) retains installed qualification.

## Development decisions

- Use two additive methods on [IPartiesIdentityClient](../../src/Hexalith.Parties.Client/Abstractions/IPartiesIdentityClient.cs#L13). Older implementations default to Unavailable. VerifyPartyCallerAsync compares the expected actor and version with an independent issuer, subject, tenant and Party mapping. ResolvePredefinedApproverAsync takes tenant scope and one PartyId. Only the dedicated resource-bound workload can use that purpose.
- Platform requires exact permission, [fresh Tenants membership](../../../tenants/src/Hexalith.Tenants/Authorization/BindingReaderAuthority.cs#L18) and the [mapping generation](../../../platform/src/Hexalith.Platform.Identity/CurrentReaderGrant.cs). EventStore checks the signed grant before Party access. Parties selects from the full protected stream. Platform signs the original proof digest and the exact observation digest after checking the registry. EventStore compares the complete source and rechecks authorization, custody, binding and time under the shared lock before release.
- Reuse the existing POST /api/v1/queries envelope. A new client-generated X-Correlation-ID binds each observation to one request. Contract v1 uses UTC, the existing exclusive 90-day interval and a 30-second ceiling. The configured query timeout and earlier authority or grant expiries also apply. Denied and Unavailable omit evidence.
- Agents owns policy and action records. The [example](../../../agents/tests/identity/PredefinedApproverExample.cs#L10) consumes a fresh decision on every call. No Agents runtime activation, policy change, action writes or production provider registration.

## Verification & AC Proof

From Parties run `run-with-temp bash tests/current-bindings/verify.sh -showLiveOutput` with sibling checkouts as below. **V** uses [CurrentReadTests.cs](../../tests/current-bindings/CurrentReadTests.cs). **B** uses [CurrentBindingTests.cs](../../tests/current-bindings/CurrentBindingTests.cs). **C** uses [consumer/Program.cs](../../tests/current-bindings/consumer/Program.cs) in both processes. Numbers following those letters identify test lines in this revision.

| ID | Implementation (file:line) | Executed Test / Command | Observed Result |
| --- | --- | --- | --- |
| REQ-01 | [Platform admission:52](../../../platform/src/Hexalith.Platform.Identity/PlatformIdentityGatewayAdmission.Read.cs#L52), [Party reader:64](../../src/Hexalith.Parties/Queries/CurrentPartyIdentityReader.cs#L64) | V 51, 99, 123, 266 | Matched both authenticated subjects in their own tenants. Foreign subject, wrong actor or version, delegated, premature and service subjects failed. |
| REQ-02 | [Resolver query:5](../../src/Hexalith.Parties.Contracts/Queries/ResolvePredefinedApprover.cs#L5), [lifecycle:98](../../src/Hexalith.Parties/Domain/CurrentBindingLifecycle.cs#L98) | V 51, 266, C 23 | Party-only lookup returned the sole current actor. Fresh lookup after rebind selected the successor. |
| REQ-03 | PlatformIdentityGatewayAdmission.Read.cs:46, 74, 91 | V 51, 99, 123, 152 | Hints, duplicate selectors, foreign proofs, wrong resource, operation or permission failed before Party access. Newly overlapping authority failed at release. |
| REQ-04 | [Platform confirmation:119](../../../platform/src/Hexalith.Platform.Identity/PlatformIdentityGatewayAdmission.Read.cs#L119), [dispatch:93](../../../eventstore/src/Hexalith.EventStore.Server/Identity/CurrentIdentityReadDispatch.cs#L93) | V 199, 266 | Inactive, unknown, substituted or differently revised actor, replay and changed observation or binding failed. |
| REQ-05 | CurrentIdentityReadDispatch.cs:75, 96, 115 | V 123, 199, 266, 291 | Neither purpose released stale evidence after a head, mapping, alias, permission, tenant, key, time or binding change. A new request succeeded after rebind. |
| REQ-06 | [Observation:16](../../src/Hexalith.Parties.Contracts/Models/CurrentPartyObservation.cs#L16), CurrentPartyIdentityReader.cs:70 | C 33, 38, V 51 | Exact scoped v1 fields, positive position and in-request UTC time. Distinct observation IDs. |
| REQ-07 | [Human evidence:9](../../src/Hexalith.Parties.Contracts/Models/CurrentHumanEvidence.cs#L9) | C 33, 40 | Only opaque actor ID, actor revision, binding version and two interval endpoints. |
| REQ-08 | CurrentIdentityReadDispatch.cs:32, [result:8](../../src/Hexalith.Parties.Contracts/Models/CurrentPartyResult.cs#L8) | V 51, 183, 199, 266, B 396, 412, C 101 | 28 refusal cases per purpose returned only the typed outcome. Revocation, pending and completed erasure also withheld evidence. |
| REQ-09 | [HTTP client:34](../../src/Hexalith.Parties.Client/HttpPartiesIdentityClient.Current.cs#L34) | C 42–83 | Rejected replays, omissions, duplicates, unknown fields, stale metadata and incorrect scope, version, actor, time, classification or interval. |
| REQ-10 | CurrentPartyIdentityReader.cs:62, HttpPartiesIdentityClient.Current.cs:75 | C 94–95 | Exact active Organization carried no Human binding. Configuration returned ApproverPartyInvalid(NonHuman) and runtime contributed no approver. |
| No profile data | CurrentPartyObservation.cs:16 | C 38–40, Contracts tests | Exact field sets and privacy inventory passed. |
| No historical fallback | CurrentBindingLifecycle.cs:98 | V 51, B 608, identity integration | Restart and current reads worked without historical custody. Historical attribution returned no evidence. |
| No optional-actor shortcut | [Caller query:7](../../src/Hexalith.Parties.Contracts/Queries/VerifyPartyCaller.cs#L7) | V 51, 152 | Separate inputs and authorization. No cross-purpose success. |
| No new public host route | [Registration:210](../../src/Hexalith.Parties/Extensions/PartiesServiceCollectionExtensions.cs#L210) | V 199, [HTTP fixture:32](../../tests/current-bindings/CurrentReadParityTests.cs#L32) | Scoped internal selection refused outside Development. Only the test server mapped the existing gateway path. |
| Protect both purposes through the gateway | [Catalog:13](../../../eventstore/src/Hexalith.EventStore.Contracts/Security/IdentityOperationCatalog.cs#L13), PlatformIdentityGatewayAdmission.cs:35 | [Controller:38](../../../eventstore/tests/Hexalith.EventStore.Server.Tests/Controllers/IdentityGatewayDenialTests.cs#L38), [ordinary reader:19](../../../platform/tests/Hexalith.Platform.Identity.Tests/PlatformIdentityGatewayReadTests.cs#L19) | Missing admission returned 403 before mediator. Ordinary proof issuance stayed closed for both protected reads. Legacy control passed. |
| Agents owns policy and action records | PredefinedApproverExample.cs:10 | C 94–100 | Fresh calls for configuration and runtime. Non-Human, unreadable and excluded candidates contributed no runtime approver. |
| Preserve the history API and deadline, cancellation and authorization checks | CurrentIdentityReadDispatch.cs:41, CurrentPartyIdentityReader.cs:30 | V 99, 291, 320, Client and identity integration | Noncooperative confirmation timed out without evidence. Cancellation propagated. Existing historical behavior passed. |
| Two subjects and two tenants without retained history | [Development host:66](../../tests/current-bindings/CurrentBindingHost.Read.cs#L66) | V 51, 152 | Both protection settings passed before and after restart. Inspected stream bytes and access records. No foreign Party access or mutation. |
| Disable before cleanup, rebind, expiry, regression and replay | CurrentIdentityReadDispatch.cs:96 | V 199, 266, C 42 | Both purposes refused. Fresh resolution required. |
| Compare the response field set and non-Humans | CurrentPartyIdentityReader.cs:70 | V 199, C 38, 94 | Matched both field sets and Agents decisions. Raw refusal carried no observation. |
| Identical vectors against source and candidate | [Consumer builds:12](../../tests/current-bindings/consumers.sh#L12) | [Parity:16](../../tests/current-bindings/CurrentReadParityTests.cs#L16) | Both processes returned the same success count with all assertions satisfied. |
| Repeat after revocation | CurrentBindingLifecycle.cs:98 | V 51, C 101 | Both methods refused after restart, including the third tenant in both consumer modes. The unaffected tenant still resolved. |

## Tested inputs

Each row identifies the tested HEAD plus uncommitted inputs, including existing Story 11 work. Hash the sorted UTF-8 lines `<SHA-256 of raw bytes>  <owner-relative path>\n` with two spaces, for all changed and untracked nonignored files under src, tests and scripts. Use lowercase SHA-256.

| Owner | HEAD | Files | Working SHA-256 |
| --- | --- | ---: | --- |
| Parties | `eb242e26fec0f1c20308ccdae6d2083e65db72c0` | 27 | `6dd1a12d87a7763e133048c5853b0e3b3325a06cad74f4264fb3432ee26ed754` |
| Platform | `39bd15134c42c078ceacfea55f05c0286c969fee` | 8 | `5ef3fbdf642250ac4bbbd62c20c6990f1300189040e3e4474951da3e54b80ec2` |
| Tenants | `0afc5d20a682ff852ba3e44cb0c2bbcbf737e67e` | 7 | `7077381dc37eac9c44ca68386ab3511609ac8458d8840ea2eb989960f78d835c` |
| EventStore | `3cd588b5b4addd77ccf483788f9022d4988d38c5` | 8 | `7eda0aaaad59660933444c9e512fa1f4a353a69908d6e85939299e41c6e61de0` |
| Agents | `463790d2200b4e2d4061411bb1b07629b8ca15d6` | 1 | `0406e3a1605030d2142677c4fd31e5a769a666f949523523ac06d3afbe979409` |

Tenants moved concurrently from `504636632a8ceba53282adb728dddbbce5a241d4` on main to `fix/tenants-eventstore-820`. The final tests used the revision above. This task left edits unstaged and made no branch, commit, push, dependency or gitlink changes. Builds inputs were `2d3665a65ca6647b57537dffa4351f0e4e8e659d` for Parties, Platform and Tenants, and `1d72b6423af72badf922eec5fa673f1051e550dd` for EventStore. Only the Agents example compiled.

The [runner](../../tests/current-bindings/verify.sh) used SDK 11.0.101, the EventStore 8.2.0 package catalog, linked unpublished dispatchers and sibling Platform and Tenants sources. It launched a local Kestrel fixture and separate Debug project-reference and Release package-only processes. The runner verified both restore graphs, rejected project fallback and compared loaded application directory DLLs against package bytes. The disposable candidate version was `1.0.0-current.10809.29257`. Package SHA-256 values follow.

| Package | SHA-256 |
| --- | --- |
| Contracts | `695a74d87ec85465786e9831f7d1bd47ca1dacc2fd2fc1652e2abb4c7b0121b7` |
| Client | `6f2df3d75788adf93a1baeada1b4152d4caf315c5ac973c87f6495229f49f757` |

## Regression results

Used disposable copies under `run-with-temp`. For each project X ran `dotnet build tests/$X/$X.csproj -c Release -m:1 --disable-build-servers -v:q -p:MinVerVersionOverride=1.0.0` then `dotnet tests/$X/bin/Release/net11.0/$X.dll` with the indicated filters. All listed runs exited zero with no failures or skips.

| Project | Passed | Scope |
| --- | ---: | --- |
| Hexalith.Parties.Contracts.Tests | 273 | Full |
| Hexalith.Parties.Client.Tests | 356 | Full |
| Hexalith.Parties.Server.Tests | 359 | Full |
| Hexalith.Parties.Security.Tests | 355 | Full |
| Hexalith.Parties.Tests | 3,127 | Full |
| Hexalith.Parties.IntegrationTests | 28 | `-class 'Hexalith.Parties.IntegrationTests.Identity.*'` |
| Hexalith.Platform.Identity.Tests | 363 | Full |
| Hexalith.Tenants.Server.Tests | 2,069 | Full. Repeated 32 with `dotnet-coverage collect -f cobertura` and `-class '*BindingReaderAuthorityTests'`. All reported BindingReaderAuthority branches covered. |
| Hexalith.EventStore.Server.Tests | 228 | `-class '*Identity.*' -class '*IdentityGatewayDenialTests' -class '*QueriesController*'` |

Used [Story 11’s reference constraint](story-maintain-current-human-bindings-result.md#regression-runs) for the existing integration project only. Its temporary EventStore checkout matched SDK 8.0.0 at `2ecaf16cdea445be8310d0a1666528f8ddfd50a5`. The coordinated suite independently ran against 8.2.0. Early copies missed Git history or Tenants’ tracked test summary. All repository checks passed after restoring those inputs in scratch. `git -c core.whitespace=cr-at-eol diff --check -- src tests docs scripts` passed in all five checkouts.

## Review

High depth. Four fresh session-model reviewers in two waves due to the concurrency limit covered control flow, cross-file behavior, test gaps and contract compliance. One fresh independent sweep covered all owners, callers, new files, tests and scenarios 4–7. The sweep reported no further findings. **Development verdict** — confirmed findings repaired and affected suites rerun. No rejected findings.

- Rebuilt workload assertions initially failed. Replaced legacy assumptions with EventStore’s verified expiration, operation, domain, tenant, Party and service surface. Also rejected delegated and premature callers. V 99 passed.
- A stalled registry confirmation outlived the selection deadline. The EventStore deadline now spans admission through release. V 291 and 320 passed.
- Separated mutation cases by purpose and host. Added raw refusal checks, a plausible wrong caller version at a later head, ordinary gateway controls and post-revocation consumer checks. V 199, C 42–83 and 101 passed.
- Two additional failing overlap checks showed that a configured JWT service subject could match a Human mapping and a resolver could gain an ordinary reader role while waiting. Platform now checks dedicated trust before access and at release. Both V 123 cases passed.

## Simulation and deployment limits

The HTTP fixture uses synthetic validated principals and the real workload evaluator. It calls the conditional dispatcher directly. The installed QueriesController has no positive enrollment. Subject mapping, permission grants, registry proxy, native storage, clock, signing keys, custody and the shared in-process lock are development substitutes. Restart replaces services with the fixture inventory still alive. The same-process fence does not establish distributed ordering.

**NOT VERIFIED** — live authenticated ingress, installed providers, independent replicas, crash recovery, production custody and copy controls, full Agents policy and persistence, released clients and deployed compatibility. No topology, external installation, release pipeline or activation ran. Keep the Story 11 holds, nine-field commitment, separate Level 4 and Level 5 evidence and explicit production authorization outstanding.
