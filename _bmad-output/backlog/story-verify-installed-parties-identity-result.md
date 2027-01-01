---
title: "Verify installed identity with source and released clients"
ticket: 13
status: done
interactive: true
review: high
baseline_revision: "eb242e26fec0f1c20308ccdae6d2083e65db72c0"
---

# Story 13 development evidence · 2026-12-31

The maintainer authorized development on main under the single-maintainer workflow. Preserve the [approved scope](../initiative-parties/EXT-PARTIES-IDENTITY-1-scope-approved-2026-12-27.md) and [owner response](../initiative-parties/EXT-PARTIES-IDENTITY-1-owner-response-2026-12-27.md). **Uncommitted. Installed Level 4, consumer Level 5 and production activation remain separate and unverified.** No register, readiness, runtime enrollment, gitlink or dependency changes. The review covers commit `073c5599` and the local corrections listed below. The verifier consumes the Story 12 clients. The other owners supply installation controls and evidence.

## Development acceptance

Decision: 2026-12-31 — **Accepted for development only** at `7fd6c173cb9dc71ece5cac4cc423574352375971`, including the 23 review corrections to `073c5599`. All eight [requirements](story-verify-installed-parties-identity.md#requirements) pass the [offline verification contract](#verification--ac-proof).

- **REQ-01–02.** Recomputed the three [artifact digests](#executable-return) from the commit. All matched. The local `check` exited 1 with `Refused` and `qualified: false` before contact.
- **REQ-03–06.** Repeated V and C below. All 26 verifier and 131 binding tests passed, including 161 checks per consumer. Both probes exercised seven scenarios on loopback with 210 steps and 327 calls per mode. The comparison covered original receipts, eligibility at decision time, both tenants' state and restart observations.
- **REQ-07–08.** The negative cases rejected missing, substituted and inconsistent evidence. The receipt checks retained only sanitized results on partial failure.

The [recorded regressions](#automated-verification) include 28 identity integration tests using the temporary EventStore 8.0.0 source. The [8.2.0 package build failure](bug-package-build-fails-with-eventstore-8-2-0.md#reproduction) remains separate. Local packages and synthetic controls provide no installed proof. [Owner gates](../initiative-parties/initiative-parties.md#identity-qualification) remain closed.

## Executable return

Working directory is the pinned Hexalith.Parties root. [Owner contract](../../eng/installed-identity/owner-contract.md) specifies Linux, Python 3.14.4, SDK 11.0.101, runtime 11.0.1, the private file locations and the independent service exchange. Proposed registered command follows. **Do not run before acceptance and execution clearance.**

```bash
/usr/bin/python3 -ISB eng/installed-identity/verify.py installed
```

| Reviewed working tree artifact | SHA-256 |
| --- | --- |
| [Verifier file map](../../eng/installed-identity/gate.py#L83) | `822acb59f2bd50b383ef1c7613d80d1949776869def01797c94ffb38f0ccc6f1` |
| [Seven cases](../../eng/installed-identity/cases.json) | `935b4f62e7dca0acd8f3a47e4cf2fb9b4072cc7bbf926037db053eb5b34ee27d` |
| [Pending references](../../eng/installed-identity/inputs.pending.json) | `4d7541996cf799ce6e574c69cf98c38cbbae692ff4b9a53c53ced30103300ba0` |

Only the verifier and case pins are populated for review. The pending file deliberately fails admission. The registrar must replace nulls with exact owner nominations and bind the final inputs.json digest and directory to the nine-field decision. The pending file hash grants no authority.

## Verification & AC Proof

From the repository root, **V** is `run-with-temp bash tests/installed-identity/verify.sh`. **C** is `run-with-temp bash tests/current-bindings/verify.sh -showLiveOutput`. Paths in the implementation column are under [eng/installed-identity](../../eng/installed-identity/). G and R identify [admission tests](../../tests/installed-identity/test_gate.py) and [protocol tests](../../tests/installed-identity/test_run.py). All results below are local.

| ID | Implementation (file:line) | Executed Test / Command | Observed Result |
| --- | --- | --- | --- |
| REQ-01 | owner-contract.md:9, gate.py:83 | V G exact_inputs | Literal invocation, input layout and seven ordered groups. External nominations pending. |
| REQ-02 | gate.py:145, 189, 242 | V G every_authority, loaded_bytes, owner_socket, R invalid_second_permit | Missing authority, changed target, expired proof, missing peer, substituted project DLL or invalid permit blocked dispatch. |
| REQ-03 | Probe.cs:51, verify.py:161 | V R local_tls, all_steps | Source and package probes called public APIs out of process on loopback. Full plan exercised through synthetic owner adapters. Installed calls NOT VERIFIED. |
| REQ-04 | verify.py:39, 282 | V R false_passes, all_steps | Compared decision, original source, receipt, versions, intervals and state. Rejected missing rows and unequal results. |
| REQ-05 | scenarios.py:31, 55, verify.py:114 | V R configuration_and_denial, every_predefined_party, all_steps | Checked distinct candidates, second candidate refusal, roles, Facilitator, participation, read access and three alias conflicts. Compared retained action evidence. |
| REQ-06 | scenarios.py:306, verify.py:241 | V R stream_heads_and_swaps, false_passes, C | Swaps exercised read and write paths. Rejected foreign access, changed other tenant and missing restart observations. |
| REQ-07 | GatewayTrace.cs:50, verify.py:212 | V R malformed_positive, history_refusal, false_passes | Missing, malformed, substituted and refusal-only evidence failed. |
| REQ-08 | verify.py:131, 312 | V R offline_preflight, all_steps | Compared sanitized per-step summaries and checked for raw synthetic values. No live receipt issued. |
| Provision exactly once | scenarios.py:215 | V, C | Checked one assignment before creation, denied second assignment and distinct reserved mappings for the shared Agent ULID. |
| Verify the original receipt | scenarios.py:236 | V, C | The reserved rejection precedes an atomic batch at positions 2–4. Retries require the original marker even when later rejections advance the head. Both Agents existed and neither had joined when the membership checks rejected a different live Organization and the wrong tenant. |
| Establish, rebind and revoke | scenarios.py:196, 268, 349 | V, C | Person head 2 leads to receipt positions 3, 4 and 5. Tested shared boundary, races, retries and both disable orders. |
| Separate caller and candidate | scenarios.py:279 | V, C | Both in-flight reads refused across a committed rebind. Fresh reads required the successor. Wrong purpose, version and hints failed. |
| Return minimum evidence | scenarios.py:291, verify.py:39 | V, C | Exact field sets, correlation, UTC interval and all fourteen fault classes for both purposes. |
| Apply AD-8 | scenarios.py:295 | V R all_steps | Checked all configured candidates, their contributions and the surviving independent peer after exclusion. Agents runtime remains closed. |
| Prove isolation and independence | scenarios.py:306 | V, C | Observed both scoped snapshots before and after restart. Required closed history and current replay without historical custody. |
| Bundled verifier and readiness | gate.py:145 | C, scoped file inspection | Existing guards and bundled command unchanged. |
| No activation or joint authority | gate.py:172 | V G every_authority | Even Committed dependencies fail this standalone procedure. No consumer route opens. |
| No secrets, profiles or raw identifiers | Probe.cs:12, verify.py:131 | V G command_refuses, R all_steps | Only bounded failure fields and sanitized references leave the verifier. Private credential and wire data stay inside trusted processes. |
| Historical refusal | verify.py:52 | V R history_refusal, C | Unavailable only. Both positions zero, observation and binding absent. |

## Automated verification

- V passed all 26 tests. It built Debug source and Release package-only processes. The complete synthetic protocol replay exercised 210 steps and 327 planned calls per mode. Both client processes sent the full plan to a loopback TLS responder. The verifier compared the two sets of results. Extra negative tests rejected duplicate 403 fields, a command envelope on a query and unexpected history metadata. Both packages came from a disposable feed. The protocol tests use simulated authority, observer responses and expected snapshots, including deliberate corruptions. They cannot prove deployed behavior or package publication.
- C passed 131 tests with zero failures, skips or unrun tests. Source and candidate consumers passed 161 checks each. This suite includes provisioning and current binding persistence in development fixtures.
- All 28 identity integration tests passed with zero failures, skips or unrun tests. Used the [existing isolated copy procedure](story-preserve-hexa-provisioning-receipt-result.md#offline-checks) with the working sources, Builds `2d3665a65ca6647b57537dffa4351f0e4e8e659d` and the [Story 12](story-separate-caller-and-approver-resolution-result.md#regression-results) temporary EventStore checkout at `2ecaf16cdea445be8310d0a1666528f8ddfd50a5`. For `t=Hexalith.Parties.IntegrationTests` ran `dotnet build "tests/$t/$t.csproj" -c Release -m:1 --disable-build-servers -v:q -p:MinVerVersionOverride=1.0.0` and `dotnet "tests/$t/bin/Release/net11.0/$t.dll" -class "$t.Identity.*"`.
- `/usr/bin/python3 -ISB eng/installed-identity/verify.py check` exited 1 with qualified false and status Refused. The registrar directory is absent. No installed contact. `git diff --check` flags CRLF on edited C# lines. `git -c core.whitespace=cr-at-eol diff --check` passed.
- **NOT VERIFIED** — published package provenance, actual distributed state or transport, live owner services and credentials, restart and isolation controls, production activation, full repository CI and Level 5. No live command ran.

## Additional offline coverage

The isolated Release procedure also passed 183 `HttpPartiesIdentityClientTests` and 22 `ContractsPublicApiSnapshotTests` and `PersonalDataInventoryTests` combined. No skips or unrun tests. The approval service, control service, observer and external issuer remain owner prerequisites.

## Original development review

High depth, four independent session-model reviewers in two waves due to the concurrency limit. Covered control flow, cross-file behavior, test gaps and contract compliance. A fresh reviewer checked the integrated changes. All reviewers included untracked implementation, tests and relevant callers.

- Corrected Unix socket access for the enrolled non-root UID and checked root peer credentials. Validate all permits before dispatch. Recheck authority before the observer.
- Fixed raw error capture and historical refusal fields. Verified typed ProblemDetails, request bytes and independent wire attribution. Separated workload and bearer credentials and required proof of history-reader admission to test custody refusal.
- Corrected Person and Organization positions for display-name and rejection events. Required a sanctioned isolated partition per mode, independent restart proof and actual cross-tenant revoke attempts.
- Added real second-candidate reads at configuration and unavailable results at configuration and runtime. Rechecked action evidence across both restarts.

The final sweep found three more gaps. Regression tests first reproduced acceptance of an invalid gateway port and tenant, failure to distinguish a rejected historian from absent custody, and missing unrelated-actor controls. Fixed all three. No rejected findings. The remaining interoperability risks are the external controls and ingress listed below.

## External prerequisites

1. Parties release and Security must nominate published Client and Contracts versions, package and assembly hashes, both source roots and graphs, server image, verifier revision and operational time window. Coordinate a supported evidence date and explicitly accept all nine fields in the Agents register with date, approver, decision and source.
2. Platform, EventStore and Tenants must install compatible positive ingress, writer and independent operator exchange, scoped reader, registry, issuer and workload trust, ACLs, fresh membership, roles and global authority, conditional storage, replay and protection. Current development dispatch and ordinary gateway policies cannot establish that installation.
3. Register the trusted control and independent observer, measured inventory, two synthetic tenants and scoped credentials, isolated state, controlled faults, restart, storage inspection, access logs and private receipt store. Require exact passing Available evidence for Host Base, Secrets Base, Conversations AI and any extra seam exercised. No joint procedure is approved.
4. Agents and Conversations must nominate builds and certify assignment, membership, retry, action and AD-8 vectors. Preserve 5.26, 5.27, 5.6, the historical custody deferral, readiness filters and all consumer gates. Complete installed Level 4 before claiming Available. Keep the two Platform form references, Level 5 and explicit production authorization outstanding.

**Ruling** — Use registrar-controlled Linux files and Unix sockets for independent controls, with direct certificate-pinned HTTPS for the clients. This keeps local test inputs out of the installed command. Owners must support alternating isolated partitions, an independent occupied assignment, the full runtime digest and a shared future revocation time. Enroll the cleanup authority before contact. The operator must observe disablement before issuing each cleanup proof. The registrar binds the release to the specific request. Both modes must fit the five-minute proof window. If that timing or transport is unavailable, the command refuses and the owners must revisit the proposed installation before acceptance.

## Code Review

### 2026-12-31

**Code review complete.** 0 `decision-needed`, 23 `patch`, 0 `defer`, 0 rejected.

High depth, local change review, sharded across the verifier, client, contracts, domain and tests. The locations below refer to the reviewed commit. Development checks passed. The owner must still publish and accept an immutable revision of these changes. The register remains Uncommitted. The four final sweep findings covered the full predefined roster, membership denial causes, the losing writer’s start time and the reserved tenant. All four passed the final offline checks.

- [x] [Review][Patch] Require request-specific query envelopes [eng/installed-identity/GatewayTrace.cs:75]
- [x] [Review][Patch] Accept only bounded history metadata [eng/installed-identity/GatewayTrace.cs:78]
- [x] [Review][Patch] Separate scope and target swaps on the wire [eng/installed-identity/scenarios.py:304]
- [x] [Review][Patch] Prove occupied conflict in independently assigned partition [eng/installed-identity/scenarios.py:222]
- [x] [Review][Patch] Require live permits through completion [eng/installed-identity/verify.py:86]
- [x] [Review][Patch] Recheck proof window before contacts [eng/installed-identity/verify.py:246]
- [x] [Review][Patch] Prove refusal cause per delivery [eng/installed-identity/verify.py:57]
- [x] [Review][Patch] Pin protected runtime tree [eng/installed-identity/gate.py:223]
- [x] [Review][Patch] Hold both reads across committed rebind [eng/installed-identity/scenarios.py:259]
- [x] [Review][Patch] Obtain cleanup approval after disablement at shared scheduled boundary [eng/installed-identity/scenarios.py:172]
- [x] [Review][Patch] Require retired keys and actor-free closed intervals [eng/installed-identity/scenarios.py:184]
- [x] [Review][Patch] Remove fictitious facilitator candidate [eng/installed-identity/scenarios.py:271]
- [x] [Review][Patch] Enforce the 30-second transport deadline for both current reads [src/Hexalith.Parties.Client/HttpPartiesIdentityClient.Current.cs:53]
- [x] [Review][Patch] Retain verified sanitized rows on failure [eng/installed-identity/verify.py:258]
- [x] [Review][Patch] Test offline orchestration and receipt schema [tests/installed-identity/test_run.py:128]
- [x] [Review][Patch] Test boot continuity [tests/installed-identity/test_run.py:178]
- [x] [Review][Patch] Test race and disconnect ordering [tests/installed-identity/test_run.py:70]
- [x] [Review][Patch] Test client expiry boundaries [tests/current-bindings/consumer/Program.cs:59]
- [x] [Review][Patch] Document Agents checkout [docs/architecture.md:389]
- [x] [Review][Patch] Evaluate every predefined candidate and retain each contribution [eng/installed-identity/scenarios.py:284]
- [x] [Review][Patch] Isolate membership denials with two existing unjoined Agents and another active Organization [eng/installed-identity/scenarios.py:243]
- [x] [Review][Patch] Require both writers to observe head 3 before commit [eng/installed-identity/verify.py:212]
- [x] [Review][Patch] Refuse the reserved system tenant before contact [eng/installed-identity/scenarios.py:78]

**Rejected** — None.
