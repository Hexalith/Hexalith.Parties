---
id: 14
type: bug
title: "Package build fails with EventStore 8.2.0"
covers: []
invariants: []
context:
  - "docs/ci.md"
  - "_bmad-output/initiative-parties/deferred-work.md"
  - "_bmad-output/backlog/story-verify-eventstore-sdk-selection-in-package-mode.md"
  - "_bmad-output/backlog/story-maintain-current-human-bindings-result.md"
after: []
refined: false
hitl: false
risk: medium
severity: P1
---

# Package build fails with EventStore 8.2.0

## Description

The delivered Builds 6.27.1 catalog selects EventStore 8.2.0. Parties cannot compile the gateway routing tests with that SDK. Restore the package-mode Release build and qualify the exact selection before nominating identity packages.

## Reproduction

On Linux with SDK 11.0.101, run from the Parties root with the recorded direct Builds and EventStore Git objects. Repeat with the candidate revision in place of `7fd6c173`.

```bash
run-with-temp bash -euo pipefail -c '
  d="$TMPDIR/parties"
  mkdir -p "$d"
  git archive 7fd6c173 -- . ":(exclude)references" ":(exclude)_bmad-output" | tar -xf - -C "$d"
  mkdir -p "$d/references"
  for name in Builds EventStore; do
    p="references/Hexalith.$name"
    mkdir -p "$d/$p"
    git -C "$p" archive "$(git rev-parse "7fd6c173:$p")" | tar -xf - -C "$d/$p"
  done
  cd "$d"
  t=Hexalith.Parties.Tests
  dotnet build "tests/$t/$t.csproj" -c Release -m:1 --disable-build-servers -v:q -p:HexalithSourceMappingMode=package -p:MinVerVersionOverride=1.0.0
'
```

On 31 December 2026 this exited 1 with zero warnings and four errors in [EventStoreGatewayRoutingTests](../../tests/Hexalith.Parties.Tests/Gateway/EventStoreGatewayRoutingTests.cs#L1499). Line 1499 reported `CS1503: Argument 1: cannot convert from 'MediatR.IMediator' to 'Hexalith.EventStore.Server.Pipeline.IRequestDispatcher'`. Lines 1506–1507 reported three CS0311 errors for `SubmitCommand` against MediatR handler constraints. Expected exit 0.

## Cause hypothesis

The [request pipeline condition](../../Directory.Build.targets#L15) selects the new dispatcher for package 8.0.0 only. The [gateway fixture](../../tests/Hexalith.Parties.Tests/Gateway/EventStoreGatewayRoutingTests.cs#L63) otherwise selects MediatR. Check the actual SDK and compiler symbols. The [native Admin UI preparation](../../scripts/prepare-native-admin-ui-artifact.py#L13) also requires exact SDK qualification.

## Acceptance criteria

- **BUG-01** WHEN the delivered catalog selects EventStore 8.2.0, Parties shall compile the package-mode Release test project without an SDK override.
- **BUG-02** WHEN the gateway routing tests execute on that build, the suite shall pass all routing cases.
- **BUG-03** WHEN the maintainer runs the selection matrix, the tests shall distinguish catalog selection from explicit overrides for the same version.
- **BUG-04** IF a version lacks exact native qualification, THEN native preparation shall reject it before compilation.
- **BUG-05** WHEN the maintainer prepares the delivered cohort, the native receipt shall identify the verified SDK artifacts used by the standalone Release build.
- **BUG-06** WHEN regression tests exercise the failing selection, they shall demonstrate the failure before correction and success afterwards.
- **BUG-07** IF current main already passes BUG-01 through BUG-05, THEN the maintainer shall record the revision and passing evidence in the result without a product change.

## Verification

Record the effective package version, selected dispatcher, nonzero routing test count and [SDK matrix](story-verify-eventstore-sdk-selection-in-package-mode.md#verification) results. Include the older qualified controls, preview and foreign metadata refusals. Verify managed preparation and the [standalone Release build](../../docs/ci.md#local-verification) on one revision. Report later failures separately. Preserve dependency audits, test coverage, direct gitlinks and CiCd ownership.

## References

- Prior observation — [Story #11 regression runs](story-maintain-current-human-bindings-result.md#regression-runs)
- Follow-up — [EventStore SDK selection](../initiative-parties/deferred-work.md#eventstore-sdk-selection)
- Build boundary — [CI product boundary](../../docs/ci.md#product-boundary)

## Notes

- Proposed P1 because the required package build stops before tests. Medium risk because SDK selection affects multiple hosts.
- The focused reproduction needs no CLI change. For managed preparation, check the [tool manifest](../../.config/dotnet-tools.json) against the delivered producer first. At the reviewed revision it pins 6.25.0 while Builds supplies 6.27.1. Align the Parties tool and guides under the existing mechanical sync decision. No hosted failure is inferred.
- This ticket grants no deployment, identity execution or erasure approval.
