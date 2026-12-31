---
title: "Verify installed identity with source and released clients"
ticket: 13
status: built
interactive: true
review: high
baseline_revision: "eb242e26fec0f1c20308ccdae6d2083e65db72c0"
---

# Story 13 development evidence · 2026-12-31

The maintainer authorized development on main under the single-maintainer workflow. Preserve the [approved scope](../initiative-parties/EXT-PARTIES-IDENTITY-1-scope-approved-2026-12-27.md) and [owner response](../initiative-parties/EXT-PARTIES-IDENTITY-1-owner-response-2026-12-27.md). **Uncommitted. Installed Level 4, consumer Level 5 and production activation remain separate and unverified.** No register, readiness, runtime enrollment, gitlink or dependency changes. The Parties verifier consumes the uncommitted Story 12 clients. The other owners supply installation controls and evidence.

## Executable return

Working directory is the pinned Hexalith.Parties root. [Owner contract](../../eng/installed-identity/owner-contract.md) specifies Linux, Python 3.14.4, SDK 11.0.101, runtime 11.0.1, the private file locations and the independent service exchange. Proposed registered command follows. **Do not run before acceptance and execution clearance.**

```bash
/usr/bin/python3 -ISB eng/installed-identity/verify.py installed
```

| Development artifact | SHA-256 |
| --- | --- |
| [Verifier file map](../../eng/installed-identity/gate.py#L83) | `d490691645a86a1ec63908754d22979ce39568207d449de97d15dcaefb6c759d` |
| [Seven cases](../../eng/installed-identity/cases.json) | `98d8f6a2a25193821db6f6db1935282560eeb2ac949ad930dc8d22a8abde29a0` |
| [Pending references](../../eng/installed-identity/inputs.pending.json) | `641a7d1d180f95e653c20c10dd83a4f502f666594b2844c41e4d145d7a959fb1` |

Only the verifier and case pins are populated for review. The pending file deliberately fails admission. The registrar must replace nulls with exact owner nominations and bind the final inputs.json digest and directory to the nine-field decision. The pending file hash grants no authority.

## Verification & AC Proof

From the repository root, **V** is `run-with-temp bash tests/installed-identity/verify.sh`. **C** is `run-with-temp bash tests/current-bindings/verify.sh -showLiveOutput`. Paths in the implementation column are under [eng/installed-identity](../../eng/installed-identity/). G and R identify [admission tests](../../tests/installed-identity/test_gate.py) and [protocol tests](../../tests/installed-identity/test_run.py). All results below are local.

| ID | Implementation (file:line) | Executed Test / Command | Observed Result |
| --- | --- | --- | --- |
| REQ-01 | owner-contract.md:9, gate.py:83 | V G exact_inputs | Literal invocation, input layout and seven ordered groups. External nominations pending. |
| REQ-02 | gate.py:143, 186, 215 | V G every_authority, loaded_bytes, owner_socket, R invalid_second_permit | Missing authority, changed target, expired proof, missing peer, substituted project DLL or invalid permit blocked dispatch. |
| REQ-03 | Probe.cs:51, verify.py:142 | V R local_tls, all_steps | Source and package probes called public APIs out of process on loopback. Full plan exercised through synthetic owner adapters. Installed calls NOT VERIFIED. |
| REQ-04 | verify.py:39, 229 | V R false_passes, all_steps | Compared decision, original source, receipt, versions, intervals and state. Rejected missing rows and unequal results. |
| REQ-05 | scenarios.py:31, 53, verify.py:113 | V R configuration_and_denial, all_steps | Checked distinct candidates, second candidate refusal, roles, Facilitator, participation, read access and three alias conflicts. Compared retained action evidence. |
| REQ-06 | scenarios.py:281, verify.py:174 | V R stream_heads_and_swaps, false_passes, C | Swaps exercised read and write paths. Rejected foreign access, changed other tenant and missing restart observations. |
| REQ-07 | GatewayTrace.cs:47, verify.py:175 | V R malformed_positive, history_refusal, false_passes | Missing, malformed, substituted and refusal-only evidence failed. |
| REQ-08 | verify.py:130, 216 | V R all_steps | Compared sanitized per-step summaries and checked for raw synthetic values. No live receipt issued. |
| Provision exactly once | scenarios.py:194 | V, C | Checked one assignment before creation, denied second assignment and distinct reserved mappings for the shared Agent ULID. |
| Verify the original receipt | scenarios.py:208 | V, C | The reserved rejection precedes an atomic batch at positions 2–4. Retries require the original marker even when later rejections advance the head. Membership substitutions failed. |
| Establish, rebind and revoke | scenarios.py:177, 242, 319 | V, C | Person head 2 leads to receipt positions 3, 4 and 5. Tested shared boundary, races, retries and both disable orders. |
| Separate caller and candidate | scenarios.py:252 | V, C | Separate credentials and purpose, wrong version, hint, source change and fresh resolution. |
| Return minimum evidence | scenarios.py:264, verify.py:39 | V, C | Exact field sets, correlation, UTC interval and all fourteen fault classes for both purposes. |
| Apply AD-8 | scenarios.py:269 | V R all_steps | Configuration, action and exclusion decisions checked against owner-test vectors. Agents runtime remains closed. |
| Prove isolation and independence | scenarios.py:281 | V, C | Observed both scoped snapshots before and after restart. Required closed history and current replay without historical custody. |
| Bundled verifier and readiness | gate.py:143 | C, scoped file inspection | Existing guards and bundled command unchanged. |
| No activation or joint authority | gate.py:169 | V G every_authority | Even Committed dependencies fail this standalone procedure. No consumer route opens. |
| No secrets, profiles or raw identifiers | Probe.cs:12, verify.py:130 | V G command_refuses, R all_steps | Only bounded failure fields and sanitized references leave the verifier. Private credential and wire data stay inside trusted processes. |
| Historical refusal | verify.py:52 | V R history_refusal, C | Unavailable only. Both positions zero, observation and binding absent. |

## Automated verification

- V passed all 16 tests. It built Debug source and Release package-only processes. The complete synthetic protocol replay exercised 210 steps and 299 planned calls per mode. The TLS subset drove 43 requests per mode across all seven scenarios against a loopback responder, plus a malformed 403 exercise. Both packages came from a disposable feed. The protocol tests use simulated authority, observer responses and expected snapshots, including deliberate corruptions. They cannot prove deployed behavior or package publication.
- C passed 131 tests with zero failures, skips or unrun tests. Source and candidate consumers passed 149 checks each. This suite includes provisioning and current binding persistence in development fixtures.
- All 28 identity integration tests passed with zero failures, skips or unrun tests. Used the [existing isolated copy procedure](story-preserve-hexa-provisioning-receipt-result.md#offline-checks) with the working sources, Builds `2d3665a65ca6647b57537dffa4351f0e4e8e659d` and the [Story 12](story-separate-caller-and-approver-resolution-result.md#regression-results) temporary EventStore checkout at `2ecaf16cdea445be8310d0a1666528f8ddfd50a5`. For `t=Hexalith.Parties.IntegrationTests` ran `dotnet build "tests/$t/$t.csproj" -c Release -m:1 --disable-build-servers -v:q -p:MinVerVersionOverride=1.0.0` and `dotnet "tests/$t/bin/Release/net11.0/$t.dll" -class "$t.Identity.*"`.
- `/usr/bin/python3 -ISB eng/installed-identity/verify.py check` exited 1 with qualified false and status Refused. The registrar directory is absent. No installed contact. `git diff --check` flags existing Story 12 CRLF lines. `git -c core.whitespace=cr-at-eol diff --check` passed. No edits to those files.
- **NOT VERIFIED** — published package provenance, actual distributed state or transport, live owner services and credentials, restart and isolation controls, production activation, full repository CI and Level 5. No live command ran.

## Review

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

**Ruling** — Use registrar-controlled Linux files and Unix sockets for independent controls, with direct certificate-pinned HTTPS for the clients. This keeps local test inputs out of the installed command. Owners must support these controls and preissue operator proofs for both modes within one five-minute validity window. If that timing or transport is unavailable, the command refuses and the owners must revisit the proposed installation before acceptance.
