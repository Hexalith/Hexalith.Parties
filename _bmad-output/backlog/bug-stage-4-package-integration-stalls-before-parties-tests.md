---
id: 6
type: bug
title: "Stage 4 package integration stalls before Parties tests"
covers: []
invariants: []
context:
  - "_bmad-output/initiative-parties/initiative-parties.md"
  - "_bmad-output/initiative-parties/sprint-change-proposal-2026-11-20/sprint-change-proposal-2026-11-20.md"
  - "docs/ci.md"
  - "docs/architecture.md"
after: []
refined: false
hitl: true
risk: high
severity: P1
---

# Stage 4 package integration stalls before Parties tests

## Description

Hosted Stage 4 fails with `HXR021` before the runner launches the native `platform-package` tests. The release owner needs verified creation, query, persistence and cleanup on the exact Parties revision. Upstream owners must qualify the release inputs before the Parties maintainer can adopt them.

## Reproduction

1. Inspect [CI on Parties fbc5c0c2](https://github.com/Hexalith/Hexalith.Parties/actions/runs/51621807991/job/159559261497) and its [hexalith-ci-results artifact](https://github.com/Hexalith/Hexalith.Parties/actions/runs/51621807991/artifacts/17783999556). Stages 2 and 3 and the after-unit hook passed. The ordinary integration suite recorded 406 passes, 47 skips and zero failures.
2. In `runner-owned/platform-package/`, match `execution.json`, `test-result.json`, termination and both cleanup receipts to run `735dbc0404fb75e427cc77c57cd8a543`. The topology reported `HXR021`, “Readiness stalled at resource 'apphost-start'”, after 600.337 seconds against the 600-second startup deadline. Exit 3. No native child started. Both cleanup receipts verified empty inventories.
3. For local comparison use a disposable Linux checkout, private caches and the committed direct dependencies. Restore the pinned tool and run managed Stage 2. Run `hexalith-module test` with the Parties manifest, profile `platform-package`, mode `package` and that build's prepared receipt and digest. Verify cleanup for the issued run ID. Hosted qualification requires the managed job.

Expected behavior is a ready environment and a completed native suite. The [release identity check](https://github.com/Hexalith/Hexalith.Parties/actions/runs/51628083910/job/159580297758) stopped publication because CI failed on this revision.

## Cause Hypothesis

The hosted artifact lacks startup progress and worker logs. `apphost-start` is a fallback label. The failing hosted operation remains unconfirmed.

Local package run `c732ab0b2d74b948e1dad9ddeee1198d` reached `memories-active-observing` with 22 healthy resources and six committed catalogs. Memories recorded five Forbidden responses during tenant registration. The released Memories 4.2.0 image (`sha256:daaab43140fc13d7ec7edef2fd3c898f0f8500d15573e9eef9a3217c41092bbf`) contains EventStore.Client 6.0.0. A local compatibility check against EventStore 7.5.1 returned HTTP 403 with that client and 202 with client 7.5.1. This supports a provisioning incompatibility. Command admission alone leaves persistence unverified.

## Dependencies and ownership

| Owner | Evidence required to unblock Parties |
| --- | --- |
| Memories | Publish compatible packages and images with source and digest provenance. Prove tenant registration and reads against the selected EventStore. [Main CI passed](https://github.com/Hexalith/Hexalith.Memories/actions/runs/51664317213) at `7d131a37`. The latest published version on 24 December was still 4.2.0. |
| Platform | Admit the released images by digest and qualify the composition. Verify the [tenant-free operator requirement](https://github.com/Hexalith/Hexalith.Memories/blob/7d131a37d03fe77f0b447962f21e9de7865a26a6/src/Hexalith.Memories.Server/Endpoints/TenantLifecycleEndpoints.cs#L151-L156) for provisioning separately from tenant observation. [Platform 2.29.0](https://github.com/Hexalith/Hexalith.Platform/blob/v2.29.0/src/Hexalith.Platform.Composition/PlatformNativeTestPreparation.cs#L178-L201) uses one tenant-scoped probe for both. [2.29.2](https://github.com/Hexalith/Hexalith.Platform/blob/v2.29.2/src/Hexalith.Platform.Composition/Declarations/provenance.json) still selects Memories 4.2.0 with EventStore 7.5.1. |
| Builds and CiCd | Qualify a matching catalog and CLI, then deliver through CiCd. Builds 6.23.2 selects Memories 4.2.0, EventStore 7.5.1 and Tenants 8.2.4. Send the job link to these owners to request redacted readiness and preparation diagnostics. |
| Parties and release | Verify the delivered versions, immutable image identities and approved direct pins. Record required signoff and rollback before adoption. Obtain hosted evidence on the resulting Parties SHA. |

## Acceptance Criteria

- **BUG-01 — Startup:** WHEN hosted Stage 4 requests `platform-package`, the runner shall record readiness within the existing 600-second startup deadline.
- **BUG-02 — Tenant:** WHEN the suite checks the synthetic tenant, Memories shall report the same tenant as Tenants with status active.
- **BUG-03 — Create:** WHEN the suite submits the synthetic party, the gateway shall report Completed for that party.
- **BUG-04 — Query:** WHEN the suite queries the created party, the gateway shall return matching details with Current freshness.
- **BUG-05 — Persistence:** WHEN the suite reads the stored stream, the persisted events shall match the accepted command under the existing exact-stream assertions.
- **BUG-06 — Cleanup:** WHEN the runner finalizes the invocation, it shall verify that no owned resources remain.
- **BUG-07 — Regression:** WHEN the release owner compares hosted runs, the owner shall record both outcomes with their exact revisions and dependency identities.
- **BUG-08 — No-change proof:** IF current main already passes BUG-01 through BUG-06, THEN the maintainer shall record the qualifying hosted evidence without a Parties patch.

## Verification

| Check | Evidence on one Parties revision |
| --- | --- |
| BUG-01–02 | Successful managed Stage 2 receipt. Match readiness, native test launch and active tenant observations to one `platform-package` run ID. |
| BUG-03–05 | Passing `PartyEnvironmentTests.RealDependencies_CreateQueryAndPersistMatchingPartyEvents`, including the current projection, matching PartyCreated event, correlation, causation and sequence metadata. |
| BUG-06–08 | Successful package result, termination record and verified cleanup receipts for the same run ID. Link the job, artifact and pin comparison. A timeout with clean teardown fails qualification. |

## References

- release gate — _bmad-output/initiative-parties/sprint-change-proposal-2026-11-20/sprint-change-proposal-2026-11-20.md, Implementation handoff, audit-package-integration
- scope — _bmad-output/backlog/bug-release-preparation-rejects-the-parties-module-cli.md, Verification
- profiles — docs/ci.md, Local verification
- persistence — docs/architecture.md, 11. Testing & CI
- composition — https://github.com/Hexalith/Hexalith.Platform/blob/v2.29.0/src/Hexalith.Platform.Composition/Declarations/provenance.json
- catalog — https://github.com/Hexalith/Hexalith.Builds/blob/7077a301e6156e21f0f5fdf74d9cc3c6e8a2ac73/Props/Directory.Packages.props

## Notes

- Decision: 2026-12-24 — Track Stage 4 separately from the accepted Stage 2 repair. P1 because failed exact-source CI blocks release. High risk because premature acceptance would leave tenant isolation and persistence unverified.
- Preserve authorization, readiness deadlines, dependency audits, test selection and the CiCd-owned perimeter, including the Builds gitlink. Keep owner fixes upstream.
- Additional release check — Verify `lifecycle-package` and `attached-lifecycle-package` pass on the same audited build before claiming release readiness. Deployment approval remains separate.
