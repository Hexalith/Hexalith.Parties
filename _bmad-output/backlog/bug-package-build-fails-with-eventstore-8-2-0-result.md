---
title: "Package build fails with EventStore 8.2.0"
ticket: 14
interactive: true
review: high
status: blocked
baseline_revision: "7fd6c173cb9dc71ece5cac4cc423574352375971"
blocked_at: "2026-12-31"
blocked_reason: "Managed preparation requires a release tag on Platform 592e7084 (HXW011). The gitlink must stay unchanged."
---

# Package-mode Release verification · 31 December 2026

**Local compilation and routing passed. Managed preparation is blocked.** The
[reported error](bug-package-build-fails-with-eventstore-8-2-0.md#reproduction)
selected MediatR for a gateway compiled against `IRequestDispatcher`. After
compilation, 80 of 82 routing cases failed because the fixture removed every
readiness dependency. The fixture now keeps the SDK registrations. Its
isolated host still excludes the health publisher.

## Verification & AC Proof

Linux, SDK 11.0.101, `run-with-temp`. The ten-file candidate patch against
the baseline has SHA-256 `dd976ccf35de9aab7ecf2cbf66e1ea2a36489cb12724a99eecaeecee208b5c7c`.
Managed preparation and standalone compilation used the same disposable
detached revision `4f56a0cb8e9bc4a305e1ce2f77190c42195492e3`, tree
`2e3722f98f656bb22907ff5f544d4d09ac4c6800`. Builds commitlint 21.3.0
reported zero problems and warnings. The shared checkout remains uncommitted.

| ID | Implementation (file:line) | Executed Test / Command | Observed Result |
| --- | --- | --- | --- |
| BUG-01 | [Package flags](../../Directory.Build.targets#L4) | Ticket reproduction on the baseline and candidate | One CS1503 and three CS0311 errors became zero errors and warnings. Catalog and selected SDK both 8.2.0. The request pipeline selects `Hexalith.EventStore.Server.Pipeline.IRequestDispatcher`. |
| BUG-02 | [Routing fixture](../../tests/Hexalith.Parties.Tests/Gateway/EventStoreGatewayRoutingTests.cs#L1443) | `EventStoreGatewayRoutingTests` | 82/82 on the catalog build, 82/82 with explicit 8.2.0 and 82/82 on the standalone build. |
| BUG-03 | [Selection matrix](../../tests/Hexalith.Parties.Ci.Tests/AspireRuntimePreparationTests.cs#L914) | `AspireRuntimePreparationTests` | 234/234 including 34 matrix cases. Explicit 8.2.0 keeps an empty or mismatched catalog identity. Both paths support the four catalog capabilities, JWT inventory, dispatcher and retired callback. Older 7.5.1, 7.6.0, 7.7.0 and 8.0.0 controls passed. |
| BUG-04 | [Exact SDK list](../../scripts/prepare-native-admin-ui-artifact.py#L13) | [NativeAdminUiBuildProfileTests](../../tests/Hexalith.Parties.Ci.Tests/NativeAdminUiBuildProfileTests.cs#L15) | 33/33. Unqualified inputs including 7.5.2, previews, foreign metadata and 8.2.0.0 exited 1 before any compiler call and removed both markers. |
| BUG-05 | [Native target](../../tests/Hexalith.Parties.EventStoreAdminUI.TestHost/Hexalith.Parties.EventStoreAdminUI.TestHost.csproj#L103) | [Standalone Release command](../../docs/development-guide.md#2-build) and receipt checks below | Local build passed with zero warnings and errors, all-level dependency audits and warnings as errors. Five SDK archives and DLLs verified. Managed profile receipt **blocked** before compilation. |
| BUG-06 | [Delivered owner](../../tests/Hexalith.Parties.Ci.Tests/NativeAdminUiBuildProfileTests.cs#L15) and matrix | Replay final tests against baseline targets and preparer | Four matrix failures and one native refusal in 35 tests. All 35 passed on the candidate. |
| BUG-07 | [Original routing branch](../../tests/Hexalith.Parties.Tests/Gateway/EventStoreGatewayRoutingTests.cs#L63) | Unmodified baseline reproduction | Exit 1. The no-change condition did not apply. |

Built `Hexalith.Parties.Ci.Tests` once for the final run. Invoked each class
with `dotnet test --project tests/$t/$t.csproj -c Release --no-build --no-restore --filter-class "$t.$cls"`.
Authentication passed 2/2, AppHost and guide checks 34/34, projection transport 3/3.
`git diff --check` on product changes and `bash scripts/check-no-warning-override.sh` passed.

## Producer and native evidence

- `dotnet tool restore` and `dotnet tool run hexalith-module -- --version` returned
  `6.27.1+2d3665a65ca6647b57537dffa4351f0e4e8e659d`, matching the Builds tag and gitlink.
- `python3 -I references/Hexalith.Builds/Github/lib/ci_pipeline.py --repository Hexalith/Hexalith.Parties --phase build`
  exited 1 with “Platform identity has no local release tag” after fetching tags.
  `dotnet tool run hexalith-module -- prepare-build --manifest module/hexalith.module-manifest.v2.json --workspace "$TMPDIR/local" --mode package --output json`
  exited 2 with HXW011. No published tag or peeled tag in 225 remote rows matched
  `592e70840650d414b6b66695541323cc460deeaf`. No synthetic tag, dependency advance or CI/CD change.
- The standalone host used direct EventStore source `23bcf15b2730e408a3cf2667663bda2960015d31`.
  Its `native-admin-ui/qualified/prepared.json` SHA-256 was
  `3146df1e569a1d73ce49c90ff04c8a84535ad863d7caa023884bc96a77ff62c9`.
  Rechecked the owner receipt digest, all 392 bound files, the UI DLL copied to
  the host, host restore identities and five deployed DLLs against independently
  retrieved public archives. Admin.Abstractions, Client, Contracts, ServiceDefaults
  and SignalR all reported 8.2.0 and source `73f7c664e8323be142acf45e5019de3c5e33e31b`.
  Receipts describe disposable outputs. They cannot authorize a hosted run.

## Review

High depth, four independent session-model reviewers in two waves and one
fresh gap sweep. Reviewed control flow, cross-file behavior, coverage and
contract compliance. Confirmed and fixed both findings. No rejected findings
or additional sweep findings.

- Separated current-owner qualification from historical SDK controls. All 11
  older SDKs failed against the current Admin UI because its new API dependencies
  are absent. They passed against the previously qualified v7.3.0 UI exported
  from direct history at `1885c4e842523c390e8601175673470e316ffc6f`.
  This test-only pairing preserves archive and drift checks. An SDK override
  alone cannot make the current UI compatible with those packages.
- Corrected the getting-started checksum link to the delivered producer.
  Both revisions contain the same checksum bytes.

## Later failures and holds

- `dotnet tests/Hexalith.Parties.Tests/bin/Release/net11.0/Hexalith.Parties.Tests.dll`
  ran 3,115 cases, 3,085 passed, 30 failed, zero skipped. Duplicate `dapr-sidecar`
  registration between the SDK and Parties affected health, erasure observability,
  custody startup and security registration (23). Memories 4.6.0 falls outside
  the explicit refresh list. Seven recovery and cleanup tests failed.
  The evidence archive lists each failure in `failed-tests.txt`.
- `Hexalith.Parties.IntegrationTests.Topology.PrivateAdminUiCompositionTests`
  failed 4/4 at startup with missing `Authentication:JwtBearer:Issuer`.
  `HexalithSourceMappingMode=package bash scripts/prepare-aspire-runtime-hosts.sh --configuration Release --artifacts-path "$RUNNER_TEMP/parties-runtime-artifacts"`
  exited 1 with CS0757 in the separately rebuilt Admin UI logging generator.
- **NOT VERIFIED** — hosted CI, native profiles, source-mode routing or browser
  execution. Review identified the existing source MediatR branch and a
  FrontComposer 6.6.2 catalog outside the browser allowlist. No gate changed.
  Story #13 stays accepted for development only. Installed Level 4, consumer
  Level 5, production activation and automatic erasure each remain separately gated.
