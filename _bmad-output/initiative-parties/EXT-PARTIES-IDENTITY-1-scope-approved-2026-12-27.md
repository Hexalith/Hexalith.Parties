# EXT-PARTIES-IDENTITY-1

**Story 5.26 · 2026-12-27 · Branch B scope and seven compatibility scenarios approved · Uncommitted**

**Decision source** — On 2026-12-27 the Parties maintainer replied “yes” in this conversation to “Do you approve the proposed Branch B scope and seven compatibility scenarios?” The reviewed draft was `EXT-PARTIES-IDENTITY-1-2026-12-27.md` with SHA-256 `ee153e8738ee723f352d571870ae098207be4e3bad5f3f0dc7985634409838cb`. The seven scenarios below are unchanged.

**Decision boundary** — This approval covers scope and compatibility requirements only. Under the [handoff][handoff] and [PRD §8][prd], commitment still requires an immutable delivery target, a supported integration date, an executable owner command with working directory and sanitized input pins, and explicit acceptance of all nine fields in the [Agents register][rules] with a dated decision and source link. Live Level 4 evidence is required for `Available` after commitment. This approval authorizes no implementation, access change, register update or live run.

## Nine-field return

| Register field | Owner return pending full acceptance |
| --- | --- |
| `Owner` | Parties Maintainer. Scope and seven compatibility scenarios approved on 2026-12-27. Full nine-field acceptance pending. |
| `Repository` | `Hexalith.Parties` |
| `RequiredArtifact` | Public, versioned `Hexalith.Parties.Contracts` and `Hexalith.Parties.Client` APIs plus the matching `Hexalith.Parties` domain service through the authenticated EventStore gateway. Deliver Branch B create-only provisioning, current classification and liveness, authorized Human binding writes, caller verification and predefined approver resolution by Party ID. Current operations must work without post-erasure history custody. |
| `TargetVersionOrCommit` | **TBD.** No reviewed release or commit supplies this complete contract. Nominate exact package versions and the matching immutable server and verifier revisions. The comparison pins below identify existing code only. |
| `TargetIntegrationDate` | **TBD.** No supported calendar date was found. Parties must confirm when packages, server and verifier can be delivered, then agree a compatible installation and evidence window with Platform, Tenants, EventStore and Agents. The date must cover consumable evidence. |
| `CompatibilityContractAndVerificationCommand` | [AD-2, AD-7, AD-8, AD-17 and AD-30][scope] and all cases below. **Installed owner command, working directory and sanitized input manifest TBD.** No reviewed command can pass this replacement. The executable fixture check below only reproduces the bundled baseline. |
| `RequiredEvidenceLevel` | Level 4 installed component for `Available`. Level 5 cross-system proof separately at the consuming release gate and `RQ-1`. |
| `AcceptedStatus` | **Uncommitted.** Scope approved. Target, date, qualifying command with pinned inputs and dated acceptance of all nine fields in the [Agents register][rules] are outstanding. Live evidence follows commitment. |
| `ConsumingStories` | 5.26 live qualification, prospective 5.27 local contract work only, 5.5–5.7 where Party evidence is required, 5.10 approver inputs, 6.1, 6.6, 7.1–7.5, 8.8 and the `RQ-R0`, `RQ-R1a` and `RQ-R1b` gates. Each profile retains its other prerequisites. |

## Approved compatibility scenarios

1. **Provision exactly once.** The Platform Operator initiates tenant enablement. Only the authenticated Agents Service Principal may submit `ProvisionAgentParty`, before Agent creation, for the one assigned `hexa` Agent ULID in that tenant. Freeze the [v1 intent][intent] of `TenantId`, `AgentId`, `PartyId`, `ContractVersion = 1`, `LogicalId`, `CreationFingerprint` (64 hex characters) and `CreatedAt`. [AgentPartyIdMapping.Create][mapping] hashes UTF-8 `hexalith-agent-party-v1\0{tenantId}\0{agentId}` with SHA-256 and encodes six zero bytes followed by the first ten digest bytes as a canonical ULID. Agents must preserve the assigned Agent ID and original intent across retries. The mapping alone allows different Agent IDs in a tenant and cannot enforce the single-`hexa` rule.
2. **Verify the original receipt.** The [aggregate][aggregate] emits Organization creation, display name and one immutable `AgentPartyProvisioned` marker together. Verify the [receipt][receipt] contains that exact intent, original positive `ProvisioningRevision` and `SourceId`. With concurrent retries, fresh delivery IDs, lost acknowledgement and restart, require one creation, one marker and the same receipt. Changed intent, occupied unmarked ID, reserved-ID generic creation, wrong tenant, role or workload, linking and replacement must fail without changing the identity. Check the original tenant and ID on every path including membership. Check current liveness separately. An Organization label or type cannot establish identity or Human authority. Preserve the legacy `agent-{id}` refusal and never remap an existing Party.
3. **Establish, rebind and revoke.** Require a separately authorized writer with verified operator provenance. Bind only an active, unrestricted, unerased Person to a verified active actor. Check tenant, Party revision, actor revision, binding version and immutable transition intent. Persist exactly one current binding with half-open UTC validity `[ValidFrom, ValidUntil)`. On rebind, close the predecessor and start the successor at the same instant. Revoke at the exclusive boundary and advance the version. An exact retry is idempotent. Racing or divergent changes cannot restore the predecessor. Exercise both orders of Party revocation and upstream actor disablement. A disabled actor immediately loses eligibility, even if a cleanup write is pending.
4. **Separate caller and candidate.** For the caller, Platform must derive the stable actor and applicable Party from the authenticated subject and current tenant authority. Require an exact tenant, Party, actor and binding-version match. For predefined approvers, authorize a dedicated read purpose for the trusted resolver using only the scoped candidate `PartyId`. Parties selects the sole current binding from its authoritative source. Platform verifies that selected actor's current registry status and revision through a trusted exchange bound to the same tenant, Party, observation and binding. Reconfirm after asynchronous work and through admission. A caller-supplied actor, label, claim or guessed ID cannot bootstrap the lookup. Reject a changed binding and resolve afresh.
5. **Return minimum evidence.** Return contract version, tenant and Party, classification, active/restricted/erasing-or-erased flags, positive source position, observation ID and UTC observation time. For a qualified Human include the stable non-PII `AuthenticatedHumanActorId`, actor revision, `HumanActorBindingVersion` and validity interval. Require observation within the request and all authorities still valid at admission. Return typed refusals without usable binding evidence for missing, ambiguous, overlapping, expired, revoked, stale, rolled-back, mismatched, inactive, restricted, erasing, erased, denied or unavailable cases. Never return Party profile data.
6. **Apply [AD-8][approvers].** Freshly verify predefined candidates at configuration and every applicable runtime decision. Reject a predefined non-Human with `ApproverPartyInvalid(NonHuman)`. At runtime a non-Human contributes no approver. Agents combines current Parties evidence with Tenants roles and Conversations participation, Facilitator status and read access as applicable. Exclude the caller, last editor and regeneration requester by stable actor across aliases. Fail closed on uncertainty. Record the observed actor, binding version and validity for the action. Never use today's mapping to reinterpret it.
7. **Prove isolation and independence.** Use two authenticated tenants, including the same Agent ULID in both. Swap subjects, scopes, targets and proofs. Check persisted state and absence of foreign reads or mutations before and after restart. With history custody and retained readers absent, current writes, replay, reads and revocation must still work with appropriate protection. Preserve [`ResolveAtAsync` refusal][history] without qualified historical custody, with no current fallback. `EXT-PARTIES-HISTORY-CUSTODY-1` remains deferred to `RQ-R2`.

## What blocks the replacement

| Boundary | Observed behavior and required owner action |
| --- | --- |
| Parties storage and transitions | [The processor][writes] exempts provisioning but requires history policy and custody for all three Human writes. [The aggregate][bind] derives binding expiry from custody and checks active target authority even for revocation. [State][state], [source replay][fold], [event protection][protection] and [snapshots][snapshots] also require history evidence. Define a protected current lifecycle including restart, existing-stream handling and revocation after actor disablement. Preserve existing historical safeguards. |
| Parties reads and client | The [public client][api] has no distinct approver lookup. [ResolveAsync][reads] needs one candidate matching both `ExpectedActorId` and admitted actor, plus policy and custody read permission. The [HTTP client][client] checks that same actor and [history custody][matches]. Omitting the optional actor cannot yield a valid Human. Agree a versioned current response, typed failures and a trusted Party-to-actor lookup. |
| Platform, Tenants and EventStore | [Gateway admission][gateway] checks source allowlists, tenant, role and proof scope. It looks up an actor supplied in the request and requires an active target for binding writes. It cannot derive the approver from Party ID alone. Bind authenticated subject mapping, current Tenants membership and roles, revocation, trust, separate provisioner/writer/reader permissions and [protected operations][catalog] across the real gateway. Verify Platform Operator through Tenants global administrators. Keep Party-free administrators independent of Party membership. |
| Platform installation | [Default backends][defaults] return unavailable and the [authority ports][ports] check bundled IDs. Both `mvpOperationalInputs.currentIdentityAndApprovers` references in the [owner form][form] are null — `currentAuthorityAndBindingEvidenceReference` and `acceptedIntegrationReference`. Platform identity, Tenants and Parties must coordinate [installation evidence][dependencies] and involve Conversations where applicable. Keep the legacy form intact. These are proof gaps, separate from the pre-commitment input pins. |
| Agents adoption | [PartiesAgentPartyDirectory][adapter] uses the current client only in source builds, checks `EXT-PARTIES-1` and `EXT-SECRETS-1`, validates custody and refuses label-based provisioning. Agents must preserve the v1 intent and receipt, align Server ports and demonstrate matching package and source behavior. Keep the current guards until the approved local work is eligible. |

## Immutable comparison inputs

The [Platform review][profile] uses a common comparison set. No owner has nominated these as a compatible installed replacement.

| Input | Exact revision or package |
| --- | --- |
| Agents handoff source | `0484b9f6eea650e19094951586a40240ba49d4c8` |
| Agents decision text | `2dead34c90383f7622ac8c861763debea1004334` contains the [approved sequence][sequence]. Its Parties, Platform and EventStore gitlinks match the handoff. |
| Parties server, client and contracts source | `b4aa462828315a977c35206c11f5bfb3082d79bd` (tag `v4.2.0`). The additional Parties checkout reviewed at `78b382f6dfbfa99644fa126d4fb0c5a1afa47169` retains the binding and verifier blockers. |
| Catalogued Parties packages | `Hexalith.Parties.Client 4.1.0` and `Hexalith.Parties.Contracts 4.1.0`. Both cached NuGet manifests identify `205316559c1527b1e679c745b4379cdee0a0856a`. |
| Platform pinned by Agents | `5981ffabbddeb4089d75c62f424548659121492c` |
| Platform comparison root | `504e7ebf429db1c8c3ef6599db01f528dcb1c13d`. Direct Agents, EventStore and Parties references match the handoff sources in this table. |
| EventStore | Agents and Platform comparison root use `062e2d883c616e4ac04f3b6b30ece28e7c869020`. Parties directly pins `1885c4e842523c390e8601175673470e316ffc6f`. |
| Tenants | Platform comparison root and Parties use `f7c7b7e6d1bee245c89ba09f8a8ef492aceea8d6`. Agents pins `cc98de9ffbd82e6cc416cbedbb5a36ab4daa7948`. |
| Builds | Original Agents and Parties comparison sources use `f2b7186a7c9e95a74236320d12aa7ef2db4b38e5` with EventStore 7.6.0. Platform comparison root and Agents decision revision pin `4abb324547789db4f304f0a56fda67b3f90f1866` with EventStore 8.0.0. Both catalogs select Parties 4.1.0. |
| Platform package lock | `eng/owner-packages.lock.json` SHA-256 `11d50edf0829c9edfa2c0c7e6774a694fa014128d5d53490a7eedb7f9c4819f0` at the comparison root. |

**Before accepting a target**, reconcile one explicit installation across the owners. Pin active source roots, exact public packages and hashes, transitive restore graph, loaded assemblies, gateway and extension versions, server image, Platform profile, trust and ACL revisions, subject mapping, synthetic tenant and principal references, restart controls, persisted-state reader, verifier and case manifest digests. Use sanitized references only. The distinct source and package graphs leave compatibility unproven. Preserve all existing pins.

## Executable offline regression check

From the **Hexalith.Parties repository root** with Bash, `run-with-temp`, Git, tar, the local direct Builds and EventStore Git objects, .NET 11 SDK and normal restore access. The command builds an isolated copy and runs only the bundled [persisted fixture][fixture]. It uses a test custody provider and [recreates services][restart] over a disposable directory. It never contacts an installed identity service.

```bash
run-with-temp bash -euo pipefail -c '
  p=b4aa462828315a977c35206c11f5bfb3082d79bd
  b=f2b7186a7c9e95a74236320d12aa7ef2db4b38e5
  test "$(git rev-parse "$p:references/Hexalith.Builds")" = "$b"
  d="$TMPDIR/parties"
  mkdir -p "$d/references/Hexalith.Builds"
  git archive "$p" -- . ":(exclude)references" ":(exclude)_bmad-output" | tar -xf - -C "$d"
  git -C references/Hexalith.Builds archive "$b" | tar -xf - -C "$d/references/Hexalith.Builds"
  e=1885c4e842523c390e8601175673470e316ffc6f
  test "$(git rev-parse "$p:references/Hexalith.EventStore")" = "$e"
  git clone -q --local --shared --no-checkout references/Hexalith.EventStore "$d/references/Hexalith.EventStore"
  git -C "$d/references/Hexalith.EventStore" checkout -q --detach "$e"
  cd "$d"
  t=Hexalith.Parties.IntegrationTests
  dotnet build "tests/$t/$t.csproj" -c Release -m:1 --disable-build-servers -v:q
  dotnet "tests/$t/bin/Release/net11.0/$t.dll" -class "$t.Identity.PartyIdentityPersistedVerifierTests"
'
```

**Observed on 2026-12-27** — Release build passed with zero warnings and errors. All 13 tests passed with zero skipped or unrun. The first archive omitted EventStore Admin UI and gateway settings needed by the test hosts. The command above supplies the original direct EventStore revision in scratch. The [December 1 report][report] records earlier fixture and refusal checks at a different revision.

## Installed verification and decision

- **Command gap.** [The existing runner][live] uses an offline `LivePlan`. Both `Live` branches exit 1, including with installed inputs. No separate passing owner verifier was found for this ID. Parties must supply the actual executable invocation, working directory and sanitized immutable input references. No exact-target live receipt was found or produced.
- **Pass criteria.** Exercise all seven cases out of process through the installed authenticated gateway using both the source client and released packages. Inspect persisted marker and receipt, stream positions, binding versions, boundaries, revocation and unchanged foreign state across failure and restart. Retain harness and environment identities, target and input digests, UTC timestamps, individual outcomes, persisted end state and sanitized receipt links. No skipped, simulated, refusal-only or drifted result qualifies.
- **Commitment.** Return the immutable delivery, supported integration date and executable verifier with input pins for explicit, dated acceptance of all nine fields in the [register][rules]. This can precede delivery and live proof. Scope approval alone grants no execution authority. Changes to owner, artifact, target, behavior, command or evidence level require renewed acceptance.
- **Availability.** At `Committed`, only the named owner may run the registered command against the accepted installation. Each other dependency actually exercised, including `EXT-HOST-BASE-1` or `EXT-SECRETS-BASE-1` where used, needs a passing exact-target `Available` result. If committed components depend on one another, first obtain separate owner approval and register participants, targets, inputs, commands, order and pass criteria for a bounded joint procedure. None is approved. Only a live Level 4 pass establishes `Available`. Drift or failure blocks use.
- **Consumers.** All three base records must reach at least `Committed` before local 5.27 can be split and refined without external execution. Live 5.26 requires 5.27 and all prerequisites complete plus all three `Available` and passing at the installed targets. Keep the four-record filter, `CommittedAgentDependencyAvailability`, `DependencyNotAvailable`, the retired-route HTTP 422 refusal, `PayloadProtectionUnavailable` and the separate 5.6 and Level 5 gates. All profiles remain **NOT READY**.
- **Preservation.** [`EXT-PARTIES-1`][old] stays `Committed` and unavailable at `56cb4401c4179d431385ad3d931fefa402e4fc5a` with missed date `2026-10-08` and its existing command and bindings. Story 5.4 and its cohort grant no replacement authority.

[handoff]: https://github.com/Hexalith/Hexalith.Agents/blob/2dead34c90383f7622ac8c861763debea1004334/_bmad-output/initiative-agents/tickets/epic-live-governed-setup-and-honest-readiness/evidence/story-5-26-owner-commitments-2026-12-27.md#L60-L82
[rules]: https://github.com/Hexalith/Hexalith.Agents/blob/2dead34c90383f7622ac8c861763debea1004334/_bmad-output/initiative-agents/external-dependency-register.md#L26-L65
[sequence]: https://github.com/Hexalith/Hexalith.Agents/blob/2dead34c90383f7622ac8c861763debea1004334/_bmad-output/initiative-agents/tickets/epic-live-governed-setup-and-honest-readiness/evidence/story-5-26-owner-commitments-2026-12-27.md#L132-L147
[prd]: https://github.com/Hexalith/Hexalith.Agents/blob/2dead34c90383f7622ac8c861763debea1004334/_bmad-output/initiative-agents/prd-agents-2026-06-23/prd-agents-2026-06-23.md#L913-L925
[scope]: https://github.com/Hexalith/Hexalith.Agents/blob/0484b9f6eea650e19094951586a40240ba49d4c8/_bmad-output/initiative-agents/architecture-agents-2026-06-23-2/architecture-agents-2026-06-23-2.md#L1731
[approvers]: https://github.com/Hexalith/Hexalith.Agents/blob/0484b9f6eea650e19094951586a40240ba49d4c8/_bmad-output/initiative-agents/architecture-agents-2026-06-23-2/architecture-agents-2026-06-23-2.md#L403-L405
[old]: https://github.com/Hexalith/Hexalith.Agents/blob/2dead34c90383f7622ac8c861763debea1004334/_bmad-output/initiative-agents/external-dependency-register.md#L146-L165
[intent]: https://github.com/Hexalith/Hexalith.Parties/blob/b4aa462828315a977c35206c11f5bfb3082d79bd/src/Hexalith.Parties.Contracts/ValueObjects/AgentPartyIdentity.cs
[mapping]: https://github.com/Hexalith/Hexalith.Parties/blob/b4aa462828315a977c35206c11f5bfb3082d79bd/src/Hexalith.Parties.Contracts/ValueObjects/AgentPartyIdMapping.cs
[aggregate]: https://github.com/Hexalith/Hexalith.Parties/blob/b4aa462828315a977c35206c11f5bfb3082d79bd/src/Hexalith.Parties/Domain/PartyAggregate.Identity.cs#L22-L68
[bind]: https://github.com/Hexalith/Hexalith.Parties/blob/b4aa462828315a977c35206c11f5bfb3082d79bd/src/Hexalith.Parties/Domain/PartyAggregate.Identity.cs#L96-L171
[state]: https://github.com/Hexalith/Hexalith.Parties/blob/b4aa462828315a977c35206c11f5bfb3082d79bd/src/Hexalith.Parties.Contracts/State/PartyState.cs#L139-L214
[writes]: https://github.com/Hexalith/Hexalith.Parties/blob/b4aa462828315a977c35206c11f5bfb3082d79bd/src/Hexalith.Parties/Domain/PartyDomainProcessor.cs#L153-L246
[protection]: https://github.com/Hexalith/Hexalith.Parties/blob/b4aa462828315a977c35206c11f5bfb3082d79bd/src/Hexalith.Parties.Security/PartyPayloadProtectionService.cs#L57-L73
[snapshots]: https://github.com/Hexalith/Hexalith.Parties/blob/b4aa462828315a977c35206c11f5bfb3082d79bd/src/Hexalith.Parties.Security/PartyPayloadProtectionService.cs#L273-L328
[fold]: https://github.com/Hexalith/Hexalith.Parties/blob/b4aa462828315a977c35206c11f5bfb3082d79bd/src/Hexalith.Parties/Queries/PartyIdentitySourceFold.cs#L70-L116
[reads]: https://github.com/Hexalith/Hexalith.Parties/blob/b4aa462828315a977c35206c11f5bfb3082d79bd/src/Hexalith.Parties/Queries/PartyIdentityQueryService.cs#L63-L159
[history]: https://github.com/Hexalith/Hexalith.Parties/blob/b4aa462828315a977c35206c11f5bfb3082d79bd/src/Hexalith.Parties/Queries/PartyIdentityQueryService.cs#L174-L214
[api]: https://github.com/Hexalith/Hexalith.Parties/blob/b4aa462828315a977c35206c11f5bfb3082d79bd/src/Hexalith.Parties.Client/Abstractions/IPartiesIdentityClient.cs
[receipt]: https://github.com/Hexalith/Hexalith.Parties/blob/b4aa462828315a977c35206c11f5bfb3082d79bd/src/Hexalith.Parties.Client/HttpPartiesIdentityClient.cs#L34-L60
[client]: https://github.com/Hexalith/Hexalith.Parties/blob/b4aa462828315a977c35206c11f5bfb3082d79bd/src/Hexalith.Parties.Client/HttpPartiesIdentityClient.cs#L64-L90
[matches]: https://github.com/Hexalith/Hexalith.Parties/blob/b4aa462828315a977c35206c11f5bfb3082d79bd/src/Hexalith.Parties.Client/HttpPartiesIdentityClient.cs#L219-L227
[adapter]: https://github.com/Hexalith/Hexalith.Agents/blob/0484b9f6eea650e19094951586a40240ba49d4c8/src/Hexalith.Agents.Server/Ports/PartiesAgentPartyDirectory.cs#L66-L190
[gateway]: https://github.com/Hexalith/Hexalith.Platform/blob/504e7ebf429db1c8c3ef6599db01f528dcb1c13d/src/Hexalith.Platform.Identity/PlatformIdentityGatewayAdmission.cs#L35-L113
[catalog]: https://github.com/Hexalith/Hexalith.EventStore/blob/062e2d883c616e4ac04f3b6b30ece28e7c869020/src/Hexalith.EventStore.Contracts/Security/IdentityOperationCatalog.cs
[ports]: https://github.com/Hexalith/Hexalith.Platform/blob/504e7ebf429db1c8c3ef6599db01f528dcb1c13d/src/Hexalith.Platform.Agents.Host/PlatformAgentsAuthorityPorts.cs#L176-L260
[defaults]: https://github.com/Hexalith/Hexalith.Platform/blob/504e7ebf429db1c8c3ef6599db01f528dcb1c13d/src/Hexalith.Platform.Agents.Host/PlatformAgentsHostComposition.cs#L428-L450
[form]: https://github.com/Hexalith/Hexalith.Platform/blob/504e7ebf429db1c8c3ef6599db01f528dcb1c13d/docs/implementation/story-5-4-coupled-delivery-2026-10-25/owner-decisions.json#L398-L409
[dependencies]: https://github.com/Hexalith/Hexalith.Platform/blob/2503672ef3495a15c5718fd59ab8a9d3b013656e/_bmad-output/initiative-platform/tickets/epic-enroll-the-agents-host-composition-ext-host-1/operational-control-plane.md#L61-L82
[profile]: https://github.com/Hexalith/Hexalith.Platform/blob/2503672ef3495a15c5718fd59ab8a9d3b013656e/_bmad-output/initiative-platform/tickets/epic-enroll-the-agents-host-composition-ext-host-1/operational-control-plane.md#L88-L105
[live]: https://github.com/Hexalith/Hexalith.Parties/blob/b4aa462828315a977c35206c11f5bfb3082d79bd/eng/verify-ext-parties-1.ps1#L34-L63
[fixture]: https://github.com/Hexalith/Hexalith.Parties/blob/b4aa462828315a977c35206c11f5bfb3082d79bd/tests/Hexalith.Parties.IntegrationTests/Identity/PartyIdentityPersistedVerifierTests.cs#L39-L79
[restart]: https://github.com/Hexalith/Hexalith.Parties/blob/b4aa462828315a977c35206c11f5bfb3082d79bd/tests/Hexalith.Parties.IntegrationTests/Identity/PartyIdentityPersistedVerifierTests.cs#L704-L740
[report]: https://github.com/Hexalith/Hexalith.Parties/blob/b4aa462828315a977c35206c11f5bfb3082d79bd/docs/implementation/ext-parties-1-readiness-2026-12-01.md#L39-L51
