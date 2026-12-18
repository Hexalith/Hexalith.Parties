---
title: Restore Parties package integration with a compatible Tenants release
type: bugfix
ticket: ''
created: '2026-12-18'
status: blocked
blocked_reason: 'The available Tenants 8.1.3 image predates the SDK proof fix. A corrected published image and matching Builds and Platform catalogs are required.'
baseline_revision: '12441118aa3a54136885b4b11ff6e9970f30913b'
route: oneshot
route_source: auto
risk: medium
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context: ['docs/ci.md']
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

Restore the failing Parties Stage 4 package integration run. Preserve the signed workload checks, the published image requirement and every existing test gate. Success requires the package profile and its dependent lifecycle profiles to complete on the delivered releases.

Verify the existing Tenants proof fix. Prepare a separate patch against Tenants main for the package test that is blocking its own CI. Leave Parties' dependency selection intact until the corrected release and its matching catalog are available.

</frozen-after-approval>

## Implementation Notes

The change to the upstream package test is small and isolated. The release dependency prevents a complete local repair in Parties.

The [Parties main run](https://github.com/Hexalith/Hexalith.Parties/actions/runs/50313156608) and the [preceding PR run](https://github.com/Hexalith/Hexalith.Parties/actions/runs/50299055572) reported HXR027 during owner preparation. The disposable checkout reproduced exit 3 on the [tested Parties revision](https://github.com/Hexalith/Hexalith.Parties/commit/2e5be0f517f55fbd1ae707403be36e9f12a38639). The subsequent baseline change only touched BMAD tooling. The local run used Aspire 17.0.1, Dapr CLI 1.19.1 with runtime 1.19.3 and an isolated NuGet cache after a shared Memories archive failed lock validation. The runner verified cleanup.

The Tenants 8.1.3 container matched [the pinned source](https://github.com/Hexalith/Hexalith.Tenants/commit/793d805d7220fc0e40f8d4bedcd371bd480e9927). Its administrator stream read returned 403 during CreateSyntheticTenant, followed by Tenants 503 and gateway 500. The released client omits the proof purpose required by EventStore 7.1.0. Two of four transport tests failed at BoundStreamReadProof.Verify on both the pinned source and the [parent of the fix](https://github.com/Hexalith/Hexalith.Tenants/commit/1f86b41240fee9170d4f99e9e815b5966c1c4cf6). All four passed with [the SDK proof fix](https://github.com/Hexalith/Hexalith.Tenants/commit/87146c86d9dd2703d0bbda51d4d65639f0498558) and on [Tenants main](https://github.com/Hexalith/Hexalith.Tenants/commit/d4d727f049c5fb007fa16636327dbf17a622091d).

[Tenants CI](https://github.com/Hexalith/Hexalith.Tenants/actions/runs/50297918838/job/155144286747) failed its ordinary package default assertion. The [proposed Tenants patch](../../artifacts/tenants-catalog-default.patch) compares the project against the supplied Builds catalog, retains the separate McpCli requirement and leaves explicit historical compatibility checks intact. It applies cleanly to the Tenants main revision above. The patch is a local deliverable outside tracked product files.

All four package guard tests passed on the first revision. After review tightened the version format, the only changed test passed again on the final patch. The [verification log](../../artifacts/parties-stage4-tenants-verification.txt) records the focused comparisons and package checks. No change was pushed or applied to a dependency.

## Plan Change Log

## Review Triage Log

Quick review found two issues. Both were addressed.

- Medium. A three-part version with a leading zero could pass the proposed test. The final patch requires canonical numeric components. Three valid and ten invalid samples behaved as expected.
- Low. Local reproduction alone could not establish the hosted lifecycle result. The final verification below records the outstanding profiles.

## Verification

- Run `dotnet tool run hexalith-module -- test --manifest module/hexalith.module-manifest.v2.json --profile platform-package --mode package --output json` in the disposable Parties checkout.
- Compare the Tenants server test class `Hexalith.Tenants.Server.Tests.Authorization.TenantOwnerSourceTargetTests` against EventStore 7.1.0 before and after the proof fix.
- Run `python3 -B tests/scripts/test_catalog_artifact_guards.py -v` against the proposed Tenants patch and verify it applies to the clean upstream source.

After Tenants publishes the corrected release and the matching catalogs reach Parties, require the hosted Stage 4 run to pass `platform-package`, `lifecycle-package` and `attached-lifecycle-package` using one audited Release build with verified cleanup. This qualification is pending.
