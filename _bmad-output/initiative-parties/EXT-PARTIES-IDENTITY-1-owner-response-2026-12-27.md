# Parties owner response for Agents Story 5.26

**EXT-PARTIES-IDENTITY-1 · 2026-12-27 · Uncommitted · For Agents Product Owner reconciliation**

Keep the replacement out of the committed records. The target, integration date and executable part of the compatibility field remain open. No maintainer has accepted this nine-field return. There is no exact-target live receipt in the reviewed material. No qualification ran.

## Decision record

- **2026-12-27, Parties maintainer** — The [recorded “yes”][decision] approved Branch B and the seven scenarios only. The reviewed draft SHA-256 was `ee153e8738ee723f352d571870ae098207be4e3bad5f3f0dc7985634409838cb`. The [approved text](EXT-PARTIES-IDENTITY-1-scope-approved-2026-12-27.md#approved-compatibility-scenarios) governs this response unchanged.
- **2026-12-27, Agents product decision** — The [handoff][handoff] and [register][register] separate commitment, owner verification and consumer qualification. Zero of three base commitments accepted. The decision approved sequencing only.
- **2026-12-27, project owner** — The owner replied “approve” in this conversation to the linked reconciliation response and delivery backlog. The reviewed response had SHA-256 `38595cf5dbc7036a78ec750a42469474da2d72c120e5667645863d1e66478d67`. This records approval of the `Uncommitted` handoff and the four [delivery stories](#parties-delivery-stories) in order. Story 10 is ready for a separate start decision. Stories 11–13 retain their prerequisites. No implementation, register edit or live run was authorized.
- **Full commitment approval pending.** Once fields 4–6 are complete, return the table to the Parties maintainer for an explicit decision on all nine fields for this ID in the Agents register. Capture the date, approver, decision, exact reviewed revision and source link. Do not treat this response, scope approval or backlog review as acceptance.

## Nine fields for reconciliation

| Field | Parties return |
| --- | --- |
| `Owner` | Parties Maintainer |
| `Repository` | `Hexalith.Parties` |
| `RequiredArtifact` | Public versioned `Hexalith.Parties.Contracts` and `Hexalith.Parties.Client` with matching Parties service through the authenticated EventStore gateway. Branch B create-only provisioning and original receipt, protected current Human lifecycle, classification and liveness, caller verification and separate scoped PartyId-only approver lookup without post-erasure custody. |
| `TargetVersionOrCommit` | **TBD** for Contracts, Client, immutable service source/image and matching verifier revision. No compatible release set nominated. |
| `TargetIntegrationDate` | **TBD**. No supported calendar date for consumption of both the installation and its compatibility evidence. |
| `CompatibilityContractAndVerificationCommand` | AD-2, AD-7, AD-8, AD-17 and AD-30. All [seven scenarios][cases] in both client modes. **TBD** for literal installed invocation, confirmed working directory and immutable sanitized inputs. See [verifier requirements](#verifier-and-evidence-date). |
| `RequiredEvidenceLevel` | Live installed Level 4 component proof for `Available`. Separate Level 5 cross-system qualification at the consuming release gate and `RQ-1`. |
| `AcceptedStatus` | `Uncommitted`. No authority to execute the replacement. |
| `ConsumingStories` | 5.26 live qualification, prospective 5.27 local contract only, 5.5–5.7 where Party evidence is required, 5.10 approver inputs, 6.1, 6.6, 7.1–7.5, 8.8 and `RQ-R0`, `RQ-R1a`, `RQ-R1b`. All other profile prerequisites still apply. |

## Seven compatibility checks

The following findings use Parties `6ab8ae75d79afec3f6d4c4c3f2d8c84813748c79` and Agents `a42705773d781dc2905b44af8d2f008b3539f3a0`. The [handoff][handoff] and [register][register] at that local Agents revision have SHA-256 `fb8d82ce37f6a962e3c3db66865395b2af9e28d10ae9a6a183f2d461c3d13f40` and `25ce57411b72e2d0819e3eb5f45c25f4e9ad786e632a96760673c5e5515063ae` respectively.

1. **One assigned hexa.** [The mapping](../../src/Hexalith.Parties.Contracts/ValueObjects/AgentPartyIdMapping.cs) reserves a deterministic zero-time ULID per tenant and Agent ULID. Freeze `TenantId`, `AgentId`, `PartyId`, `ContractVersion = 1`, `LogicalId`, 64-hex `CreationFingerprint` and `CreatedAt`. Agents must retain one assignment per tenant across retries. Platform Operator initiates enablement. Only the authenticated Agents Service Principal provisions before Agent creation. A second Agent ID maps to another slot, so mapping alone cannot enforce that rule.
2. **Original receipt.** [The aggregate](../../src/Hexalith.Parties/Domain/PartyAggregate.Identity.cs) emits Organization creation, display name and one marker together. Exact retries return stored intent, positive marker `ProvisioningRevision` and `SourceId`. [The client](../../src/Hexalith.Parties.Client/HttpPartiesIdentityClient.cs) checks intent, positive revision and nonblank source. Verify equality to the persisted original after simultaneous deliveries, new attempt IDs, lost acknowledgement and restart. Reject changed intent, occupied unmarked IDs, reserved generic creates, wrong workload, role or tenant, linking and replacement. Verify immutable tenant and ID on every path including membership. Check liveness separately. Never remap legacy `agent-{id}` or infer authority from a label or type.
3. **Current transitions.** [Processing](../../src/Hexalith.Parties/Domain/PartyDomainProcessor.cs) exempts provisioning but requires history policy and custody for all three Human writes. The aggregate derives expiry from custody and requires active targets even on revoke. Require separate writer and operator provenance, exact tenant, Party revision, actor revision, binding version and immutable intent. Only an eligible Person and active actor can gain a binding. Maintain one UTC `[ValidFrom, ValidUntil)` interval, a shared rebind boundary, exclusive revocation and monotone versions. Test idempotency, races and both disable/revoke orders. Disablement removes eligibility immediately.
4. **Caller versus candidate.** [The current query](../../src/Hexalith.Parties.Contracts/Queries/ResolvePartyIdentity.cs) has no expected binding version. [Resolution](../../src/Hexalith.Parties/Queries/PartyIdentityQueryService.cs) needs both expected and admitted actors plus custody. [The API](../../src/Hexalith.Parties.Client/Abstractions/IPartiesIdentityClient.cs) lacks a dedicated candidate lookup. Require an authenticated tenant, Party, actor and version match for the caller. For the trusted resolver, Parties selects the sole binding from scoped `PartyId` alone. Platform confirms the selected actor against the same observation and binding. Reject caller-supplied identity hints. Recheck through admission after asynchronous work and resolve afresh on change.
5. **Fresh minimum evidence.** The current service accepts a registry revision at least as new as the stored one and returns stored evidence. Client and service check future observations without establishing the request-start lower bound. Require the exact scenario 5 field set, positive head, in-request UTC observation, current verified actor revision and valid binding through admission. Cover every listed refusal, including overlap, rollback, restriction, erasure and unavailable sources. No profile data or usable binding on refusal.
6. **Approvers.** The [Agents directory][directory] conditionally compiles current reads for source builds, checks old IDs and custody, and refuses legacy provisioning. [The resolver][resolver] retains bundled gates. Require fresh predefined checks at configuration and every applicable runtime decision. Return `ApproverPartyInvalid(NonHuman)` at configuration and no runtime contribution for non-Humans. Combine current roles, participation, Facilitator status and read access as applicable. Exclude caller, last editor and regeneration requester by stable actor across aliases. Record action-time actor, version and validity. Uncertainty grants nothing.
7. **Isolation and custody.** [State](../../src/Hexalith.Parties.Contracts/State/PartyState.cs), [stream replay](../../src/Hexalith.Parties/Queries/PartyIdentitySourceFold.cs) and [event and snapshot protection](../../src/Hexalith.Parties.Security/PartyPayloadProtectionService.cs) still carry historical obligations. Prove protected current writes, replay, reads and revoke with custody and retained readers absent. Swap subjects, scopes, targets and proofs for two authenticated tenants sharing the same Agent ULID. Inspect both streams and foreign-read observations before and after restart. Keep `ResolveAtAsync` closed without qualified historical policy, reader and custody. Never substitute today's binding. Preserve the [365-day historical policy](actor-history-retention-policy-v1/actor-history-retention-policy-v1.md#lifetime-and-profile-erasure), original exclusive expiry, destruction and restore checks. `EXT-PARTIES-HISTORY-CUSTODY-1` remains deferred to `RQ-R2`.

## Comparison pins only

These are source and cache observations. The local tag `v4.2.1` points to the reviewed Parties revision `6ab8ae75` with the same identity and verifier gaps. None is a nominated replacement. Preserve the [original comparison set](EXT-PARTIES-IDENTITY-1-scope-approved-2026-12-27.md#immutable-comparison-inputs) and all recorded gitlinks.

| Cached Contracts and Client versions | NuGet repository commit | SHA-256 of Contracts, then Client |
| --- | --- | --- |
| Both `4.1.0` | `205316559c1527b1e679c745b4379cdee0a0856a` | `06eb3f91895008987a455974afa155b741a97d96053c287bd1219a9e95199954` / `127a94aef9d3347fcf81c300da3e7e202799b3dac8524a07921f9b5cd3979a95` |
| Both `4.2.0` | `b4aa462828315a977c35206c11f5bfb3082d79bd` | `ed525d473495062cdded4000dbff7a13c878c43962318b4a86673b5b34c4b1e6` / `4236829cfac0c5fc103f6b460c3fcf7a2eb1967dd1f0f2bc88958240a2809103` |

Both pairs declare EventStore.Contracts `7.6.0`. Neither client supplies the distinct approver operation. The Parties and Agents recorded Builds pin `4abb324547789db4f304f0a56fda67b3f90f1866` selects Parties `4.1.0`, EventStore `8.0.0` and Tenants `8.2.6`. The [Platform lock][lock] includes Parties Contracts and EventStoreExtensions `4.1.0`, Gateway `8.0.0` and Tenants.Server `8.2.6`. Its SHA-256 is `11d50edf0829c9edfa2c0c7e6774a694fa014128d5d53490a7eedb7f9c4819f0`. A declared dependency does not establish a loaded version.

| Recorded root | Parties or Agents peer | Platform | EventStore | Tenants |
| --- | --- | --- | --- | --- |
| Parties `6ab8ae75` | — | `504e7ebf429db1c8c3ef6599db01f528dcb1c13d` | `1885c4e842523c390e8601175673470e316ffc6f` | `bb8d3feccfb4086af5202a77cd744b0f7edb2065` |
| Agents `a4270577` | Parties `78b382f6dfbfa99644fa126d4fb0c5a1afa47169` | `6a870ca208faadc75623bfa2de8e7d0ddb3ca3d1` | `9a7bdde3d0a35aca1f08101754628cdf54eaeacf` | `4ba62e9a73f5a504c298f15532df09a792dcb154` |
| Platform as pinned by Agents | Agents `0484b9f6eea650e19094951586a40240ba49d4c8` and Parties `b4aa462828315a977c35206c11f5bfb3082d79bd` | `6a870ca208faadc75623bfa2de8e7d0ddb3ca3d1` | `062e2d883c616e4ac04f3b6b30ece28e7c869020` | `f7c7b7e6d1bee245c89ba09f8a8ef492aceea8d6` |

At initial inspection the Parties working tree had different Builds `0818c1c0401f41507392b5a58382f57395c9d5c3`, Platform `239c87adf2efd852dc8b7b35398b17df93fdb59a` and Tenants `f7c7b7e6d1bee245c89ba09f8a8ef492aceea8d6` checkouts. That Builds catalog selects EventStore `7.7.0`. At final inspection these three checkouts matched the recorded revisions. The tracked gitlinks remained unchanged throughout.

## Owner inputs and delivery order

Before commitment, nominate one reproducible installation and the planned verification inputs. These owners can coordinate in parallel with local Parties work.

| Accountable owner | Missing deliverable |
| --- | --- |
| Parties maintainer, Security and release owners | Name exact public package versions and matching immutable service and verifier revisions. Define protected current validity, replay of existing streams, safe failure and rollback without relaxing historical protections. Supply the executable and coordinate the evidence date. |
| Platform identity and host | Pin host, identity adapters, registry, issuer/audience, workload trust, proof format, permissions, profile and subject mapping. [Admission][admission] currently takes the actor from the request and needs an active target for every binding write. Separate provisioner, operator-backed writer, caller and trusted candidate purposes. Bind tenant, operation, Party, intent and payload to admission. Allow authorized cleanup after disablement without granting access. Replace unavailable backends in the nominated installation. Coordinate [Platform 12.6 and 12.9][platform]. |
| Tenants | Pin service and authority sources for authenticated membership, roles and global administrators. Require contiguous positive heads, in-request UTC observations, expiry and revocation for `system/tenants/{tenantId}` and `system/global-administrators/global-administrators`. Verify Platform Operator against the latter. Keep Party-free administrators independent of Party membership. |
| EventStore | Pin gateway, SDK, extensions, operation catalog, authenticated trust and ACLs. [The catalog][catalog] names six existing operations. Protect every new purpose before dispatch. Support scoped admission, conditional append, original result transport, authoritative reads and protected replay. Provide controlled restart, fault and independent persisted-state observation. |
| Agents and applicable Conversations owner | Pin Server and public-client consumer builds, assignment and retry vectors, membership checks and AD-8 cases. Supply tenant/role, participation, Facilitator, read-access and alias exclusions as applicable. Preserve Server boundaries and align source and package behavior when 5.27 is eligible. Provide owner-test inputs independently of opening consumer routes. |

### Parties delivery stories

The standalone backlog had eight completed tickets and [blocked erasure work](../backlog/story-implement-erasure-requested-worker-seam.md). UI relay, SDK selection and package startup do not verify this contract. The [bundled continuation](spec-ext-parties-1-continuation/continuation-plan.md) delivered M0 only. Keep M1 conditional, the V2 stop, frozen fixtures, [history safeguards and deferrals](deferred-work.md#dw-130-qualify-ordinary-replay-after-retained-history-expiry), erasure gates and blocked Epic 8 work unchanged. No existing delivery story covered this replacement.

| Approved story in dependency order | Handoff |
| --- | --- |
| [10 · Original provisioning receipt](../backlog/story-preserve-hexa-provisioning-receipt.md) | **First independently buildable story.** Verify existing v1 handling locally in a separate two-tenant fixture without history services. No external delivery needed. |
| [11 · Protected current bindings](../backlog/story-maintain-current-human-bindings.md) | Reuse 10's restart fixture. Agree protection and disabled-target revocation first. Deliver current transitions and replay. |
| [12 · Caller and approver reads](../backlog/story-separate-caller-and-approver-resolution.md) | Consume 11's state with agreed authority and purpose contracts. Exercise identical public behavior in source and candidate package modes. |
| [13 · Installed verifier](../backlog/story-verify-installed-parties-identity.md) | Consume 12's public operations. Deliver the executable, manifest and comparison checks. Run only under the later owner gate. |

The owner approved this delivery order on 2026-12-27. Owners can specify verification cases and reserve a release window while the stories proceed. Story completion and live results are not conditions for accepting a complete forward commitment. No story has started.

## Verifier and evidence date

**Commitment inputs.** [The legacy runner](../../eng/verify-ext-parties-1.ps1) prepares an offline `LivePlan` and exits 1 on both `Live` paths. The earlier 13 passing fixture cases used test custody. Neither supplies the required command. Proposed working directory is the pinned `Hexalith.Parties` repository root. Parties must confirm it and supply a real copyable invocation with runtime version, immutable executable and sanitized manifest path and digest. No placeholder invocation qualifies.

Pin both client roots, exact public versions, package hashes and restore graph, expected assembly identities, server image, gateway and extension builds, authority and installation references above, two synthetic tenants and principals by role, restart and fault controls, state reader, access observer, harness and case digests. Use opaque references only. Compare actual loaded assemblies and images to the nominated set during execution. Reject local project fallback in released mode.

**Date owner.** Parties must obtain the release slot, compatible Platform, Tenants and EventStore installation window, Agents case and build availability, dependencies of the verifier and time for two client runs, restart, correction, rerun and sanitized evidence review. Agree a calendar date through handoff of consumable results. No confirmed window supports a date yet. Do not reuse the missed bundled date.

**After commitment.** Only the named owner may run the registered command at the exact accepted installation. Check every additional dependency used, including `EXT-HOST-BASE-1` and `EXT-SECRETS-BASE-1` where applicable. Require `Available` and passing at that target. A merely `Committed` dependency requires a separately approved and registered joint procedure naming participants, targets, inputs, commands, order and pass criteria. None exists here. Missing or uncommitted dependencies stop execution.

**Availability evidence.** Exercise all seven cases twice out of process on real authenticated transport. Record harness, environment, target and input digests, UTC timestamps, individual outcomes, original marker and receipt, positions, intervals, revocation, restart, foreign-state and read checks, and sanitized evidence links. Compare behavior and persisted outcomes across modes. No skipped, simulated, refusal-only or drifted result qualifies. The [Platform form][form] still lacks `currentAuthorityAndBindingEvidenceReference` and `acceptedIntegrationReference` under `mvpOperationalInputs.currentIdentityAndApprovers`. These are subsequent proof gaps. Preserve the bundled form. Only a passing installed Level 4 result establishes `Available`.

## Agents reconciliation

- Keep `EXT-PARTIES-1` `Committed` and unavailable at `56cb4401c4179d431385ad3d931fefa402e4fc5a` with missed date `2026-10-08`, original command and bindings. Preserve all old records and hashes. Story 5.4 grants no replacement authority.
- All three base records must reach at least `Committed` before splitting local 5.27. Preserve AD-17 matrix v9, 110 routes, both prefixes, Server ports and retired-route HTTP 422. No external execution. Live 5.26 requires 5.27 and all other prerequisites complete plus all three `Available` and passing at the installed targets.
- Keep the four-record filter, `CommittedAgentDependencyAvailability`, `AgentLaunchReadinessPolicy`, `DependencyNotAvailable`, `PayloadProtectionUnavailable`, FR-34, 5.6 topology and Level 5 gates. Failure or target mismatch blocks use. Changing owner, artifact, target, behavior, command or evidence level resets the record to `Uncommitted` pending renewed acceptance. All profiles remain **NOT READY**.

[decision]: https://github.com/Hexalith/Hexalith.Parties/blob/8d57904c37f6f53165382ba3834bda75aeef9888/_bmad-output/initiative-parties/EXT-PARTIES-IDENTITY-1-scope-approved-2026-12-27.md
[cases]: EXT-PARTIES-IDENTITY-1-scope-approved-2026-12-27.md#approved-compatibility-scenarios
[handoff]: ../../../agents/_bmad-output/initiative-agents/tickets/epic-live-governed-setup-and-honest-readiness/evidence/story-5-26-owner-commitments-2026-12-27.md#acceptance-and-sequencing
[register]: ../../../agents/_bmad-output/initiative-agents/external-dependency-register.md#accepted-status-semantics
[directory]: ../../../agents/src/Hexalith.Agents.Server/Ports/PartiesAgentPartyDirectory.cs
[resolver]: ../../../agents/src/Hexalith.Agents.Server/Ports/ProjectedApproverPolicyResolver.cs
[lock]: https://github.com/Hexalith/Hexalith.Platform/blob/6a870ca208faadc75623bfa2de8e7d0ddb3ca3d1/eng/owner-packages.lock.json
[admission]: https://github.com/Hexalith/Hexalith.Platform/blob/6a870ca208faadc75623bfa2de8e7d0ddb3ca3d1/src/Hexalith.Platform.Identity/PlatformIdentityGatewayAdmission.cs
[platform]: https://github.com/Hexalith/Hexalith.Platform/blob/6a870ca208faadc75623bfa2de8e7d0ddb3ca3d1/_bmad-output/initiative-platform/tickets/epic-enroll-the-agents-host-composition-ext-host-1/operational-control-plane.md
[catalog]: https://github.com/Hexalith/Hexalith.EventStore/blob/9a7bdde3d0a35aca1f08101754628cdf54eaeacf/src/Hexalith.EventStore.Contracts/Security/IdentityOperationCatalog.cs
[form]: https://github.com/Hexalith/Hexalith.Platform/blob/6a870ca208faadc75623bfa2de8e7d0ddb3ca3d1/docs/implementation/story-5-4-coupled-delivery-2026-10-25/owner-decisions.json
