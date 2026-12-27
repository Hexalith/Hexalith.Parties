---
title: "Preserve the original hexa provisioning receipt across retries"
ticket: 10
status: built
interactive: true
review: high
baseline_revision: "a8688a6b348611a1518b6942023c2a596b9bff67"
---

# Original provisioning receipt

The owner authorized local implementation on 2026-12-27. [Story 10](story-preserve-hexa-provisioning-receipt.md) covers synthetic v1 provisioning only. The external commitment remains unchanged.

## Product gap

Both generic creation commands accepted an ordinary payload ID on a reserved envelope target. The two mismatched-ID cases produced success before the fix. [PartyDomainProcessor](../../src/Hexalith.Parties/Domain/PartyDomainProcessor.cs#L623) now returns `PartyCommandValidationRejected` with `RouteMismatch` before replay. Matching reserved IDs still return `CompositeOperationConflict`. The guard applies only to generic creates targeting reserved streams.

## Verification & AC Proof

[AgentProvisioningReceiptTests](../../tests/Hexalith.Parties.IntegrationTests/Identity/AgentProvisioningReceiptTests.cs) uses the [in-process transport](../../tests/Hexalith.Parties.IntegrationTests/Identity/SyntheticProvisioningTransport.cs), [registered services](../../tests/Hexalith.Parties.IntegrationTests/Identity/SyntheticIdentityHost.cs) and [disposable streams](../../tests/Hexalith.Parties.IntegrationTests/Identity/SyntheticPartyStreams.cs). Line references below refer to that test class unless qualified.

| ID | Implementation (file:line) | Executed Test / Command | Observed Result |
| --- | --- | --- | --- |
| REQ-01 | PartyAggregate.Identity.cs:38 | ConcurrentDeliveryAndLostAcknowledgementPreserveTheStoredReceiptAcrossRestart (33) | Agent `01HX0000000000000000000001` mapped to `0000000000TXYDY097JGTSDVEX` in tenant-a and `0000000000T5XCJN74D4TBDG0Y` in tenant-b. A different Agent mapped separately. |
| REQ-02 | PartyAggregate.Identity.cs:60 | StoredReceipt (349) | One batch held Organization creation, display name and one marker in order. A prior rejection advanced tenant-b by one. |
| REQ-03 | HttpPartiesIdentityClient.cs:34 | ProvisionAsync (325), StoredReceipt (349) | The initial acknowledgement and retries matched all seven intent fields. Marker positions were 3 and 4. Both retained the issuing source. |
| REQ-04 | PartyAggregate.Identity.cs:50 | RaceAsync (296), restart (56) | Eight distinct deliveries across two tenants. Each stale append lost to a committed attempt whose acknowledgement was discarded. Reprocessing and service replacement recovered the stored receipt with no duplicate events. |
| REQ-05 | PartyAggregate.Identity.cs:50, ProvisionAgentPartyValidator.cs:15 | ChangedIntentAndUnmarkedOrganizationNeverReplaceOwnership (114) | Seven single-field changes failed. Invalid mapping/version returned validation rejections. Valid divergent intent returned `intent-conflict`. An unmarked Organization with the same label returned `occupied-unmarked-identity`. Replaying admitted rejections preserved ownership. |
| REQ-06 | PartyDomainProcessor.cs:157,625 | GenericCreationCannotOccupyReservedStream (85), SwappedSubjectsScopesAndProofsCannotReadOrWriteEitherStream (197) | Both generic paths persisted only a rejection. Wrong subjects, role-only callers, exchanged proofs and mismatched scopes failed without stream access or changes before and after restart. Authorized reads reached their own streams. |
| REQ-07 | HttpPartiesIdentityClient.cs:55 | AcceptedResponseRequiresCompleteMatchingReceipt (270) | All eight malformed acknowledgements produced `PartiesClientException` with status 503, including changes to only the creation fingerprint or instant. |
| REQ-08 | PartyIdentityQueryService.cs:159,200 | AssertEligibilityAsync (386), restart (56) | Deactivation advanced the current head and returned `Ineligible` with no Human binding. Retry kept the original receipt. Historical lookup returned `Unavailable` without evidence. |

## Offline checks

.NET SDK 11.0.101, Release, xUnit v3. All 921 selected tests passed with zero skipped or unrun. The identity namespace included 15 new and 13 unchanged bundled cases. Server passed 110, Client 178, Contracts 2 and domain/gateway 603. All five commands exited 0. `git diff --check` passed. The v1 client, contracts, bundled verifier and existing fixture files have no diff.

Run from the module root with the direct Builds and EventStore Git objects available. This copies the working sources into a private workspace.

```bash
run-with-temp bash -euo pipefail -c '
d="$TMPDIR/parties"
mkdir -p "$d/references/Hexalith.Builds"
git archive HEAD -- . ":(exclude)references" ":(exclude)_bmad-output" | tar -xf - -C "$d"
git ls-files -m -o --exclude-standard -z -- tests/ src/ | tar --null -T - -cf - | tar -xf - -C "$d"
git -C references/Hexalith.Builds archive "$(git rev-parse HEAD:references/Hexalith.Builds)" | tar -xf - -C "$d/references/Hexalith.Builds"
git clone -q --local --shared --no-checkout references/Hexalith.EventStore "$d/references/Hexalith.EventStore"
git -C "$d/references/Hexalith.EventStore" checkout -q --detach "$(git rev-parse HEAD:references/Hexalith.EventStore)"
cd "$d"
buildtest() {
  local t=Hexalith.Parties.$1
  shift
  dotnet build "tests/$t/$t.csproj" -c Release -m:1 --disable-build-servers -v:q
  dotnet "tests/$t/bin/Release/net11.0/$t.dll" "$@"
}
buildtest IntegrationTests -namespace Hexalith.Parties.IntegrationTests.Identity
buildtest Server.Tests -class Hexalith.Parties.Server.Tests.Aggregates.AgentPartyProvisioningTests -class Hexalith.Parties.Server.Tests.Aggregates.PartyAggregateCreateTests -class Hexalith.Parties.Server.Tests.Aggregates.PartyAggregateCompositeTests
buildtest Client.Tests -class Hexalith.Parties.Client.Tests.HttpPartiesIdentityClientTests
buildtest Contracts.Tests -class Hexalith.Parties.Contracts.Tests.Serialization.PartyIdentityContractTests
buildtest Tests -class Hexalith.Parties.Tests.Domain.PartyDomainProcessorValidationTests -class Hexalith.Parties.Tests.Domain.PartyIdentityAdmissionTests -class Hexalith.Parties.Tests.Domain.PartyIdentityBoundaryTests -class Hexalith.Parties.Tests.Gateway.PartyIdentityQueryHandlerTests -class Hexalith.Parties.Tests.Gateway.PartyIdentityRetentionConfigurationTests
'
```

## Review

High review used four independent session-model reviewers for control flow, cross-file behavior, test gaps and contract compliance, followed by a fresh gap sweep. All four findings were confirmed and fixed. The fixture now persists admitted rejections, preserves refused subjects, tests individual receipt fields and cleans up on construction or disposal failure. The final sweep found no remaining defects or coverage gaps in the approved offline scope.

**NOT VERIFIED** — Live transport, installed admission, real storage concurrency and protected persistence. The fixture simulates gateway authorization and conditional append, uses synthetic plaintext events and verifies actual signed scopes in Parties. Neither history custody nor a retained reader is registered. Story 11 can reuse the restart and stream boundaries and must supply its own protection checks. Agents retains assignment and legacy-path policy.
