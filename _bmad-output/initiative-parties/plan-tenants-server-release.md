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

## Plan Change Log

Review extended coverage to the topology token generator and its read-only corpus. The quickstart now spells out the signed claim type for operators.

## Review Triage Log

Three findings, one high, one medium and one low.

- High, patched. The Aspire topology fixture added a reserved tenant alias to every token and used a role. It now issues exact direct grants and a signed boolean, with a negative check on read-only tokens. The separate session recorded the topology fixture and claim documentation in `9c14786d166ac98b29a5a85f11d4cecdb04461df`.
- Medium, deferred. The Keycloak sample realm retains legacy settings. The existing quickstart requires operator configuration and a server test pins this fixture. Clarified the operator setup without adding permissions to a shared realm. Live Keycloak qualification remains separate.
- Low, patched. The current auth contract now distinguishes an empty grant set from a nonempty one lacking the requested tenant.

## Verification

- Run the server project with `dotnet test --project tests/Hexalith.Tenants.Server.Tests/Hexalith.Tenants.Server.Tests.csproj --configuration Release --no-build --no-restore --fail-skips on` after a serialized package build in Tenants.
- Build the standalone Release solution. Run the package guard and consumer tests and the five-package validation commands from `scripts/run-product-unit-checks.sh` against disposable local archives.
- Compare the published release source and catalog versions with the Parties pins. Require the three package profiles on one audited build and verified cleanup once admitted.
