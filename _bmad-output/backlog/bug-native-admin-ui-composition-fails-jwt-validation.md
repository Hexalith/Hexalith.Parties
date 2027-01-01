---
id: 17
type: bug
title: "Native Admin UI composition fails JWT validation"
covers: []
invariants: []
context:
  - "_bmad-output/backlog/bug-package-build-fails-with-eventstore-8-2-0-result.md"
  - "_bmad-output/initiative-parties/initiative-parties.md"
  - "docs/ci.md"
  - "docs/development-guide.md"
after: []
refined: true
hitl: false
risk: high
severity: P1
---

# Native Admin UI composition fails JWT validation

## Description

All four private Admin UI composition cases stop at startup. Restore valid Development authentication inputs so both real UI compositions reach their HTTP assertions. Keep production authentication and the owner’s JWT validation intact.

## Reproduction

1. Use the [standalone package build](../initiative-parties/initiative-parties.md#compatibility-verification) with its verified Admin UI artifact. This path does not require the separate native runtime rebuild.
2. Run `dotnet test --project tests/Hexalith.Parties.IntegrationTests/Hexalith.Parties.IntegrationTests.csproj -c Release --no-build --no-restore --filter-class Hexalith.Parties.IntegrationTests.Topology.PrivateAdminUiCompositionTests`.
3. Both discovery rows, the assets/authentication case and Razor rendering fail with `OptionsValidationException : Authentication:JwtBearer:Issuer must be configured.` Expect four passing cases.

## Cause hypothesis

The Development fixture supplies an ephemeral signing key and empty authority. The native owner binds the human bearer scheme to `EventStore:Authentication`. The diagnostic names the validator’s field. Compare the effective inputs with the pinned owner’s `HostBootstrapTests` for issuer, audience, algorithms, subject and scope.

## Acceptance criteria

- **BUG-01** WHEN the native or private composition receives a valid synthetic Development configuration, the real host shall complete JWT startup validation.
- **BUG-02** IF issuer is missing or signing configuration is invalid, THEN the host shall refuse startup through the owner’s validation.
- **BUG-03** WHEN native discovery requests `/dapr/subscribe` over HTTP, the host shall return 200 with `[]` and no redirect.
- **BUG-04** WHEN the private client requests the same path, the host shall return an unmatched 404 without redirect.
- **BUG-05** WHEN the private UI serves its CSS and JavaScript, the bytes shall match the native source and bound output.
- **BUG-06** WHEN the Fluent stylesheet is requested, the UI shall return nonempty CSS with HTTP 200.
- **BUG-07** WHEN an anonymous request reaches `/secured-control`, the UI shall return 401.
- **BUG-08** WHEN the client opens `/settings`, the native Razor app shall render its settings content with the required assets.
- **BUG-09** WHEN the original composition class runs, the candidate shall pass all four cases without skips.
- **BUG-10** IF the current candidate already satisfies these checks, THEN the developer shall record no-change proof in the result.

## Verification

Run the full class before and after the change. Add missing-issuer and invalid-signing controls with explicit configuration isolation. Verify the original page title, preferences text, scripts and absence of the error screen. Recheck `Hexalith.Parties.Tests.Authentication.PartiesAuthenticationCompositionTests` and `Hexalith.Parties.Ci.Tests.NativeAdminUiBuildProfileTests`. Repeat the four cases on the final combined build.

## References

- Evidence — [Bug #14, later failures](bug-package-build-fails-with-eventstore-8-2-0-result.md#later-failures-and-holds)
- Scope and dependencies — [Parties compatibility order](../initiative-parties/initiative-parties.md#package-compatibility-order)
- Verification — [candidate and controls](../initiative-parties/initiative-parties.md#compatibility-verification) · [CI product boundary](../../docs/ci.md#product-boundary)

## Notes

- High risk because bypassing bearer validation would hide a broken authentication boundary. Independently inspect sanitized output for credential or token leakage.
- Keep secrets ephemeral and fixture-local. Preserve JWT inventory, sidecar admission and real authorization. Exclude production defaults, authentication substitutes, owner source changes and the [logging generator conflict](bug-native-admin-ui-rebuild-fails-with-cs0757.md).
