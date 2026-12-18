---
title: Give consumers a usable Article 21 objection contact link
type: feature
ticket: ''
created: '2026-12-17'
status: built
baseline_revision: '853a582e8927dee8ce04929cdec91390b7707e6c'
route: oneshot
route_source: auto
risk: medium
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context:
  - _bmad-output/initiative-parties/parties-ui-prd/parties-ui-prd.md
  - _bmad-output/initiative-parties/ux-parties-2026-06-09/EXPERIENCE.md
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

The Epic 5 follow-up implements FR-Consumer-3 and UX-DR14. On `/me/consent`, a bound Consumer can Tab to the privacy contact in the separate Article 21 objection line and press Enter to reach the configured destination. Use the approved review and one-month reply wording and preserve consent grant and withdrawal. Scope covers the Parties UI, host configuration, tests and rollout documentation. Objection commands, dependency updates and blocked Stories 8.7–8.9 are out of scope.

</frozen-after-approval>

## Implementation Notes

The work fits the direct implementation route. The consent page already identifies the pertinent lawful-basis row and holds its copy in Consumer Portal resources. Render an inline link with the host's `Parties:ConsumerPortal:PrivacyContactUrl`. For missing or invalid values, keep the right visible and report that the contact is unavailable. Use the Test host fixture and retain the existing grant and withdrawal checks. Document the required setting in the deployment guide.

The installed Fluent UI 5.1 link rendered an unnamed inner link in Chromium. A native anchor preserves the inline link's accessible name and keyboard behavior. The Fluent UI reboot styles supply its theme colors and underline.

The local module debug command exited 2 with HXW009. The original baseline declared Builds v6.19.1 in the owned CI configuration while its Builds gitlink recorded d82192863ccc8913f2556cf708a6eaa74626d487, a different source. The checked origin/main revision b4e11826781fced8192387e23324c55199dd2e59 uses a Builds v6.20.1 tag and matching gitlink. The hosted browser fixture uses the Release Parties UI package build.

## Plan Change Log

## Review Triage Log

- Medium, fixed. Plain HTTP is accepted only for loopback fixtures. HTTPS and mailto remain available for rollout.
- Medium, fixed. Preserved the public `ConsentObjectAction` resource accessor for existing package consumers.
- Medium, fixed. The scoped Article 21 axe checks now include WCAG 2.2 AA in both light and dark scheme runs.
- Low, fixed in follow-up. Updated the FR-Consumer-3 and UX-DR14 readiness evidence and closed the traceability follow-up.
- Low, fixed. Documented the fixture contact setting for externally managed Playwright hosts.
- Low, fixed. Verified the final browser checks on Node 26.13.1 and npm 11.20.0 installed into disposable scratch.

## Verification

- Release builds of the Consumer Portal tests and Parties UI with `UseHexalithProjectReferences=false` and `MinVerVersionOverride=1.0.0` succeeded without warnings or errors. The Consumer Portal xUnit assembly passed 148/148.
- `npm test -- specs/consumer-portal-routes.spec.ts --project=chromium --retries=0` passed 38/38. Playwright used an isolated Release Test host with `BASE_URL` and `PLAYWRIGHT_SKIP_WEBSERVER=1`, the contact setting pointed to the Test-only fixture, and asset qualification read metadata from the same build. The bound Consumer opened the fixture with Tab and Enter in both color schemes, with a scoped axe check using the WCAG 2.2 AA tag set. Grant and withdrawal each issued one self-scoped command and reconciled to the expected switch state.
- `npm run typecheck` and `npm run test:config` passed. The configuration suite passed 30/30 under Node 26.13.1 and npm 11.20.0.
- `git -c core.whitespace=cr-at-eol diff --check -- docs src tests _bmad-output/initiative-parties` passed.

### Verification after the delivered Builds update

- Fast-forwarded to `b4e11826781fced8192387e23324c55199dd2e59`. The Builds v6.20.1 tag, gitlink and restored CLI match. Platform v2.24.0 matches its committed gitlink and signoff. Verified every root submodule checkout against the superproject.
- Rebuilt both Release targets without warnings or errors. Consumer Portal passed 148/148, hosted Chromium passed 38/38, and Playwright configuration passed 30/30. TypeScript and whitespace checks passed.
- With checksum-verified Aspire 17.0.1 and Dapr CLI 1.19.1 / runtime 1.19.3, `dotnet tool run hexalith-module -- debug --manifest module/hexalith.module-manifest.v2.json --output json` passed the Builds pin prerequisite and launched the topology in a disposable checkout. Run `43bde7bc7ab98736b711f252668ebaff` exited 3 with HXR021 at the Tenants `create-synthetic-tenant` startup task. Run-specific `down` completed and reported zero remaining resources.
- `bash scripts/gitlink-rc-gate.sh` could not run because the script is absent at this revision. The current Builds checker, `python3 references/Hexalith.Builds/check.py`, rejected the working tree because it requires committed inputs. The direct pin checks above passed.
