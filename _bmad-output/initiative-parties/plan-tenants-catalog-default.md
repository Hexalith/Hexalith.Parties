---
title: Verify the Tenants package default and Stage 4 prerequisites
type: bugfix
ticket: ''
created: '2026-12-18'
status: built
baseline_revision: '7a6a97b2f9cb33c6502a71eb2e9cb742936ee0f1'
route: oneshot
route_source: auto
risk: medium
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 1
context: ['docs/ci.md']
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

Verify that ordinary Tenants package builds select the EventStore version supplied by Builds. Preserve the independent McpCli pin, historical compatibility cases and all existing release gates. Verify the SDK workload proof against EventStore 7.1.0 and assess the current release candidate.

Resume Parties Stage 4 only when the corrected published Tenants release and matching Builds and Platform catalogs are available. Success requires the three package profiles to pass from one audited Release build with verified cleanup.

</frozen-after-approval>

## Implementation Notes

The prepared patch changes one assertion in the Tenants package fixture. The [committed 7.1.0 expectation](https://github.com/Hexalith/Hexalith.Tenants/commit/9b7b72688eaf0afae2399aa6aaada06b9085ab18) matched Builds 6.21.0. The [next Tenants delivery](https://github.com/Hexalith/Hexalith.Tenants/commit/b4d0b6aa312ab666b9cfabffa3e1cc2b9fd41060) selects 7.2.0 through Builds 6.22.0.

Applied the prepared patch to the [local Tenants baseline](https://github.com/Hexalith/Hexalith.Tenants/commit/d4d727f049c5fb007fa16636327dbf17a622091d) and verified the adapted diff against the newer delivery. The expected version comes from the Builds XML copied into the pack fixture. MSBuild evaluates the actual version separately. The test rejects noncanonical versions and still requires McpCli 6.0.0.

The [SDK fix](https://github.com/Hexalith/Hexalith.Tenants/commit/87146c86d9dd2703d0bbda51d4d65639f0498558) issues the signed stream-read proof and sets the header through the SDK. All four source transport cases passed with the published 7.1.0 and 7.2.0 packages. Full project runs uncovered additional failures in claim normalization, administrator verification and bootstrap scenarios. Keep release approval pending.

The [hosted 7.1.0 job](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50335845434/job/155275293416) passed the four guard tests and then failed archive admission in `scripts/verify-catalog-package-consumer.py`. The net11 consumer with McpCli 6.0.0 recognized only EventStore 5.8.0 and 6.0.0. It now also accepts the exact stable SDK declared by Builds. The consumer tests cover both deliveries, mismatches and invalid versions. Retained net10 pairs, metadata checks, restored dependency checks, archive hashes and discovery still apply.

## Plan Change Log

Extended the test to check Release package mode as well as ordinary defaults. Included the matching archive verifier correction when the hosted run exposed the second stale check.

## Review Triage Log

- Medium, fixed. A Release-only override could have escaped the default project query. The test now evaluates both sets of properties.
- Low, fixed. Removed plan links to local patches excluded from Git. The plan identifies the source revisions and changes directly.
- Medium, fixed. Resolving the current catalog for historical archives would introduce a new dependency. A regression test prevents those paths from using the lookup.
- Low, fixed. A fixture now supplies a different Builds CLI default and verifies that the Tenants pin still wins.

## Verification

- Run `python3 -B tests/scripts/test_catalog_artifact_guards.py -v` in Tenants with the delivered Builds catalog.
- Run `python3 -B tests/scripts/test_catalog_package_consumer.py -v` and the real package validators against all five local packages in a disposable workspace.
- Build the Tenants server tests in Release package mode. Check the restored package versions and run `TenantOwnerSourceTargetTests` and the full project with skips treated as failures.
- Check Tenants CI, the release source, Builds declarations and Platform intake before running the profiles in [Parties CI documentation](../../docs/ci.md).

## Release decision

Hold release approval. The standalone build passed with six warnings and no errors. Both SDK configurations passed the four workload proof tests, 24 archive metadata tests, independent CLI pin check, five-package validation and compiled consumer discovery of 25 routes, 25 operations and 14 adapters. The four original artifact checks passed on the first revision against Builds 6.22.0. The revised Release-mode lifecycle test and additional CLI case passed separately.

On each SDK, the server project ran 2,004 tests with 1,935 passing, 69 failing and zero skipped. The same 49 bootstrap, 16 tenant claim and four administrator verification or recovery cases failed. No authorization behavior or quality gate was relaxed.

[Parties main](https://github.com/Hexalith/Hexalith.Parties/commit/1768e86c88298d2dc1a46ca51f38f28bb8b6fa05) still selects [Tenants 8.1.3](https://github.com/Hexalith/Hexalith.Tenants/releases/tag/v8.1.3) through Builds and Platform. The corrected image and matching catalogs are pending. Stage 4 remains blocked.
