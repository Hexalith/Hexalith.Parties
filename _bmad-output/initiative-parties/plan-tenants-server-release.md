---
title: Qualify Tenants server authorization for Parties Stage 4
type: bugfix
ticket: ''
created: '2026-12-18'
status: built
baseline_revision: '8cf41e5dfba49bb664634ef2205a2b80015d299f'
route: oneshot
route_source: auto
risk: high
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 1
context: ['../tenants/docs/production-auth-claim-contract.md', 'docs/ci.md']
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

Resolve the 69 server failures blocking Tenants release qualification. Preserve signature validation, workload binding, exact permissions, canonical grant validation and persisted administrator verification. Keep every quality gate in force.

Success requires the complete Release server project with zero failures and skips and successful package validation including real consumers. Report any remaining release risks. Only run Parties Stage 4 after publication, artifact verification and delivery of compatible Builds and Platform catalogs.

</frozen-after-approval>

## Implementation Notes

The baseline identifies the local Tenants compatibility branch. During baseline testing the shared checkout received bootstrap, tenant grant and actor binding changes. Preserve that work and verify the combined result. Remaining changes are focused regression assertions and contract guidance.

The unmodified server project reproduced the same 69 named failures as the [hosted compatibility job](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50355928034/job/155345118953). The local run passed 1,935 of 2,004 tests with zero skipped.

The shared branch advanced while testing. The server fix at `4282f5b88c25252744caeee3c06bebb9be8603d5` includes the signed boolean in TenantBootstrapCredentialProvider, the SDK validation callback in four bootstrap fixtures, canonical tenant projection tests, and an authenticated actor in the administrator verifier and recovery tests. I added negative role-only and false cases, checks on the signed claim type, unrelated-tenant denial, reserved grant cases and a check that role and string hints confer no administrator authority. No validator or verifier behavior changed.

## File List

- `references/Hexalith.EventStore`

| Path | Baseline | Target |
| --- | --- | --- |
| references/Hexalith.EventStore | 15230ec554cbb02bf73636a01eae6a26059c9118 | 946688d8e2aa177e9117d54c9eef52fb5dbe836a |

## Completion Notes List

The shared branch advanced independently in the concurrent Tenants dependency commit `608690695ed2b9c5c67705ce88fa21a48ec38c69`. This matches the repository commit in the restored EventStore.Aspire 7.2.0 package. Qualify this exact snapshot separately from the working copy. Leave the other session's integration test edits intact.

A later independent commit `9c72fef28ab0b825b3575b8d2ba3c21be5d23c01` only changes the gateway integration tests. It is outside the frozen validation snapshot.

The Release build on the pinned source passed with six Aspire deprecation warnings. The complete server project passed 2,013 tests with no skips. All 31 package guard and profile tests passed. All five archives validated and compiled discovery produced 25 routes, 25 operations and 14 adapters. Both consumer checks passed. The follow-up credential suite passed all 56 tests. Hosted approval, publication and Parties Stage 4 remain pending.

The resumed Tenants Release build matched the source and tests at `47c6ba14c40ece15e0aa968c73eb772370e3bae9`. It passed with six Aspire deprecation warnings. All 2,014 server tests and 790 ordinary integration tests passed without skips. All 31 package checks, five local archives and both consumer checks passed. Compiled discovery found 25 routes, 25 operations and 14 adapters. The later Docker selection change affects only the cold profile launcher and its regression test. The Tenants story gitlink check passed through that change.

The [Parties product patch](../../artifacts/parties-builds-6.22.0-recovery.patch) qualified the delivered main revision for Builds 6.22.0. Both disposable build workspaces were removed and no processes retaining their TMPDIR remained. This is local scratch cleanup only.

## Plan Change Log

Review extended coverage to the topology token generator and its read-only corpus. The quickstart now spells out the signed claim type for operators.

[Parties Stage 2](https://github.com/Hexalith/Hexalith.Parties/actions/runs/50339620760/job/155288379466) now fails before Stage 4. The delivered Builds 6.22.0 selects EventStore 7.2.0 and FrontComposer 6.6.0. Qualify those exact versions, preserve rejection of unknown versions and match the local module CLI to the delivered producer. The previous tool failed package preparation with HXW009. Test against [the current Parties delivery](https://github.com/Hexalith/Hexalith.Parties/commit/1768e86c88298d2dc1a46ca51f38f28bb8b6fa05) in isolation because the local branch diverged.

## Review Triage Log

Initial review found one high, one medium and one low issue.

- High, patched. The Aspire topology fixture added a reserved tenant alias to every token and used a role. It now issues exact direct grants and a signed boolean, with a negative check on read-only tokens. The separate session recorded the topology fixture and claim documentation in `9c14786d166ac98b29a5a85f11d4cecdb04461df`.
- Medium, deferred. The Keycloak sample realm retains legacy settings. The existing quickstart requires operator configuration and a server test pins this fixture. Clarified the operator setup without adding permissions to a shared realm. Live Keycloak qualification remains separate.
- Low, patched. The current auth contract now distinguishes an empty grant set from a nonempty one lacking the requested tenant.

### Resumed review

- Medium, deferred. The live corpus fixture already accepted 100 distinct tenant IDs before this change. EventStore 7.2.0 rejects a 65th grant. The existing Tenants DW-704 qualification explicitly exercises 100 IDs and the 8,192-character limit. Reconcile those contracts in Tenants without truncating grants or dropping the boundary checks.
- Medium, patched. The missing principal case never supplied an authenticated workload without an actor. A separate theory case now verifies that the SDK strips the assertion without consulting administrator authority.
- Medium, patched. The unauthenticated direct callback test now checks the stream sequence is zero and the event list is empty after HTTP 401. A concurrent Tenants session recorded both test changes in `47c6ba14c40ece15e0aa968c73eb772370e3bae9`.

## Hosted recovery on 18 December 2026

[Tenants main](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50375854534/job/155414475606) stopped in the guard. Commitlint rejected the PR #90 merge commit with `subject-empty` and `type-empty`. The [PR build and ordinary tests](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50371530915/job/155399448082) passed. Checkout failed for [REST](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50371530915/job/155419071935), [anonymous UI](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50371530915/job/155419071963) and [catalog owner](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50371530915/job/155419072083) with connection failures or truncated fetches.

The [persisted](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50371530915/job/155419072003) and [authenticated UI](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50371530915/job/155419071889) reports passed seven and three tests respectively. Both jobs failed the shutdown deadline with a `catatonit` process retaining private TMPDIR. The cold profile now selects its provisioned Docker runtime for Aspire and DCP. The concurrent Tenants session recorded the fix in `bd23399421ba539b1ab125e5271558672a0df177`. The Release AppHost made two Podman probes under automatic selection and none under the explicit setting. All 36 script tests passed, including failure on a persistent consumer. Fresh hosted runs must still verify cleanup.

[Tenants 8.1.3](https://github.com/Hexalith/Hexalith.Tenants/releases/tag/v8.1.3) remains the latest release. All five NuGet archives match the Platform intake hashes, as do the tenants and tenants-api image indexes. Both architectures and all packages identify `793d805d7220fc0e40f8d4bedcd371bd480e9927`, which excludes the [SDK proof fix](https://github.com/Hexalith/Hexalith.Tenants/commit/87146c86d9dd2703d0bbda51d4d65639f0498558). [Builds 6.22.0](https://github.com/Hexalith/Hexalith.Builds/blob/v6.22.0/Props/Directory.Packages.props), [Platform 2.26.0](https://github.com/Hexalith/Hexalith.Platform/blob/v2.26.0/eng/module-intake.json), both catalog heads and the older Platform pin in Parties all still select 8.1.3.

## Verification

- [x] Run the server project with `dotnet test --project tests/Hexalith.Tenants.Server.Tests/Hexalith.Tenants.Server.Tests.csproj --configuration Release --no-build --no-restore --fail-skips on` after a serialized package build in Tenants.
- [x] Build the standalone Release solution. Run the package guard and consumer tests and the five-package validation commands from `scripts/run-product-unit-checks.sh` against disposable local archives.
- [x] Compare the published release source and catalog versions with the Parties pins.
- [x] Verify the Parties Stage 2 repair on the delivered main revision. The mapped Release build passed with full NuGet audit, analyzers, warnings as errors and five authenticated native UI archives. Passed 114 capability cases, nine native UI cases, three SignalR transport tests, 66 declaration and observation tests, 33 browser configuration tests, TypeScript checks, five restored asset scenarios and 86 Chromium tests.
- [ ] Obtain green hosted Tenants qualification and a published release containing the proof fix. Verify its package and image provenance and matching delivered catalogs.
- [ ] Run `platform-package`, `lifecycle-package` and `attached-lifecycle-package` on one audited Release build with verified cleanup. The Stage 2 diagnostic build against 8.1.3 does not qualify.
