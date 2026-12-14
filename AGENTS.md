# AI Assistant Instructions

This is a location-independent baseline. Its normalized text is intentionally
shared by Codex, Claude, Cursor, and GitHub Copilot entry points in the
superproject and its root-declared submodules. It contains shared safeguards
only; repository documentation and configuration remain authoritative for
repository-specific rules.

## Required Hexalith LLM Baseline

Before working in a Hexalith repository, locate, read, and follow
`hexalith-llm-instructions.md`.

- If the current repository contains that file at its root, read that copy.
- Otherwise, use `git rev-parse --show-superproject-working-tree` to locate an
  enclosing superproject. When it returns no path, use the current repository
  root as the workspace. Then read
  `<workspace>/references/Hexalith.AI.Tools/hexalith-llm-instructions.md`.
- Before using that workspace copy, confirm its root `.gitmodules` declares
  `references/Hexalith.AI.Tools` as a root submodule.
- Do not initialize or update a nested submodule to locate this file. If no
  permitted location exists, stop and report the missing baseline as a blocker.

## Working in a Repository

- Work from the repository that owns the change.
- Before changing code, configuration, data, or documentation, inspect the
  relevant tracked repository guidance and configuration, including build files,
  `.editorconfig`, `.gitattributes`, tests, and architecture documentation.
- Preserve user changes. Do not revert, overwrite, clean, stage, commit, push,
  branch, or update dependencies unless the task explicitly requires it.
- Validate changes with the narrowest relevant checks and report any blocker
  with the exact command and result.

## Agent Skills

- A repository-local agent skill is a `SKILL.md` manifest and its supporting
  files.
- Never discover, load, or execute an agent skill located in a repository's
  `references/` directory. This restriction does not prevent reading ordinary
  source files or documentation in that directory when the task requires it.
- If a requested skill is available only from `references/`, explain that it is
  unavailable and use an allowed alternative.

## Git and Submodules

- Before Git work, inspect the current repository's branch, working tree,
  remotes, and recent history.
- Any commit message an assistant creates, suggests, or uses, including Claude,
  Codex, Cursor, GitHub Copilot, and supported Visual Studio Copilot commit-message
  generation, must follow Conventional Commits and satisfy both the owning
  repository's effective commitlint policy and its tracked Git guidance.
- Before presenting or using a message, an assistant capable of running repository tooling must validate the exact full candidate with the owning repository's pinned commitlint CLI and preserve successful validation evidence.
  If validation rejects the candidate, report the rule violations, revise the message, and revalidate it; if the validator cannot run, report the exact command and blocker and do not present or use the candidate until validation succeeds. Never bypass commit validation.
- When repository instructions are enabled, Visual Studio 2026 version 18.6 and later reads `.github/copilot-instructions.md`; older, disabled, or unsupported cases are not controlled by this file.
  These instructions guide generation but cannot execute commitlint or guarantee compliance; the installed commit-message hook and blocking CI commitlint gate remain enforcement layers.
- In an umbrella workspace, initialize or update only dependencies declared by
  the top-level workspace `.gitmodules` file.
- Never initialize or update a submodule's nested submodules unless the user
  explicitly requests that nested work. Never use recursive or remote submodule
  updates by default.
- If nested submodules were initialized accidentally, deinitialize them before
  continuing.

## Commit Message Generation

When generating or suggesting a commit message for Claude, Codex, Cursor, GitHub
Copilot, or Visual Studio:

- Inspect the active repository's commitlint configuration and Git instructions
  before composing a candidate; repository-specific rules override generic
  defaults.
- Use `<type>[optional scope][!]: <description>`. Select the narrowest accurate
  type (`feat`, `fix`, `perf`, `docs`, `refactor`, `test`, `revert`, `build`,
  `ci`, or `style`) by release impact and never use `chore`. A documentation-only
  change uses `docs`, for example `docs: align commit guidance`.
- Start the description lowercase, write it in imperative mood, and omit a
  trailing period. Honor configured header and body limits; under Hexalith
  policy, prefer a subject near 50 characters and body lines near 72 characters.
  Mark breaking changes with `!` or a `BREAKING CHANGE:` footer.
- Reject plain-English or default-shaped subjects such as `Update ...`,
  `Add ...`, `Fix ...`, and `Bump ...`. Reject merge, fixup, squash,
  version-only, and Git-generated revert subjects even when commitlint ignores
  them and exits successfully. Intentional reverts use `revert: ...`.
- Validate the exact candidate, including any body and footers, with the
  repository-pinned commitlint when tooling is available. Revise it until both
  commitlint and the stricter Hexalith policy pass. If tooling is unavailable,
  explicitly report that commitlint validation was not run; never claim
  tool-verified compliance.

## Shared Entry Points

- Keep `AGENTS.md`, `CLAUDE.md`, and `.github/copilot-instructions.md`
  synchronized as normalized text when intentionally updating this shared
  baseline.
- Keep repository-specific instructions in repository documentation,
  configuration, or the managed `<!-- bmad:context -->` block in `AGENTS.md`,
  not in the shared baseline text.

<!-- bmad:context -->
<!-- Verified 2026-12-04 against 0a69c9c6. Managed by bmad-project-context; edits inside this block are replaced on refresh. Keep anything you want preserved outside the markers. -->

## Hexalith.Parties

Event-sourced party management domain module built on .NET 11, C# 14, DAPR, Aspire, Blazor Fluent UI V5, and Hexalith.EventStore. Exposes the `parties` domain host behind the EventStore gateway, adopter NuGet packages (`Contracts`, `Client`, and `AdminPortal`/`ConsumerPortal`/`Picker` RCLs), and the `Hexalith.Parties.UI` host. Architecture and operations live in `docs/index.md`; planning and sprint artifacts live in `_bmad-output/`. Official platform references: https://docs.dapr.io/ and https://learn.microsoft.com/.

## Policy

- Stay infrastructure-agnostic through DAPR abstractions; never couple domain or host code to a specific database, broker, or secret-store vendor.
- Keep implementations simple and pragmatic; reuse existing capabilities from `Hexalith.EventStore`, `Hexalith.Memories`, `Hexalith.FrontComposer`, `Hexalith.Tenants`, `Hexalith.Commons`, and `Hexalith.McpCli` instead of re-implementing them in Parties.
- Never modify `src/Hexalith.Parties.Mcp/` beyond safety or continuity fixes — it is a frozen legacy compatibility host; new agent/CLI operations belong in `Hexalith.Parties.Contracts` enrolled in `Hexalith.McpCli`.
- Never treat `src/Hexalith.Parties.AppHost/` as the primary dev target — it is a frozen legacy rollback host pending FrontComposer parity; run local topologies through `hexalith-module`.
- Never store regulated EU personal data against the bundled `LocalDevKeyStorageBackend` (in-memory, dev-only); production requires an external KMS (`docs/getting-started.md`).
- Never commit a bumped `references/*` submodule pointer without a matching `validated-advance` row in `.gitlink-signoff.tsv` — `rc-gate.yml` blocks unsigned gitlink drift.
- Never add public HTTP/REST/MCP endpoints to `src/Hexalith.Parties/` or commit a `deploy/` directory; traffic enters via the EventStore gateway over the 13 DAPR ACL POST routes, and runtime K8s/Dapr deployment is externally owned (`docs/deployment-guide.md`).

## Where things are

- Docs map and discrepancy notes: `docs/index.md`; architecture: `docs/architecture.md`; CI & build gate: `docs/ci.md`, `docs/build-gate.md`.
- Domain write model and validators: `src/Hexalith.Parties/Domain/PartyAggregate.cs`, `src/Hexalith.Parties/Validation/`; contracts and shared anchors: `src/Hexalith.Parties.Contracts/`.
- Read-side SDK handlers and queries: `src/Hexalith.Parties.Projections/Handlers/`, `src/Hexalith.Parties/Queries/PartySdkQueryService.cs`.
- Blazor portals and host: `src/Hexalith.Parties.AdminPortal/` (`/admin/parties*`), `src/Hexalith.Parties.ConsumerPortal/` (`/me/*`), `src/Hexalith.Parties.Picker/` (`<hexalith-party-picker>`), wired by `src/Hexalith.Parties.UI/`.
- Editing DAPR ACLs or platform manifest? Read `docs/ci.md` and check both `src/Hexalith.Parties.AppHost/DaprComponents/accesscontrol.parties.yaml` and `module/hexalith.module-manifest.v2.json`.
- Editing GDPR erasure, encryption, or event subscribers? Read `docs/event-handler-patterns.md` and `docs/gdpr-key-rotation-and-shredding.md` first.
- Editing Playwright E2E/a11y tests in `tests/e2e/`? Read `tests/README.md` first — `npm run test:ui` is the blocking CI browser gate and `npm run test:config` validates config without a browser.

## Running and verifying

- Use .NET SDK `11.0.100` (`net11.0`, `global.json`), Node `26.13.1` / npm `11.20.0` (`package.json`), and pinned `dotnet tool restore` (`hexalith-module` `6.16.2`, `aspirate` `9.1.0` in `.config/dotnet-tools.json`).
- Build Release/CI parity against `Hexalith.Parties.Standalone.slnx` (owned projects only, package mode); use `Hexalith.Parties.slnx` only for local source diagnostics across `references/`.
- Run the local distributed topology via `dotnet tool run hexalith-module -- debug --manifest module/hexalith.module-manifest.v2.json`, not bare `aspire run`; use `bash scripts/aspire-start-mtls.sh` only when debugging the legacy mTLS AppHost.
- Run test lanes via `pwsh scripts/test.ps1 -Lane <inventory|unit|integration|topology|ci|all>` (never solution-level `dotnet test`; `-Lane coverage` throws under MTP; Platform suites run via `hexalith-module test`).
- Filter single tests with `dotnet test --project <path.csproj> --no-build --no-restore --configuration Release --filter-class <FQN>` (or invoke the built test binary with `-class`/`-method`); classic `dotnet test --filter` silently runs zero tests under Microsoft.Testing.Platform.
- Run `bash scripts/gitlink-rc-gate.sh` after any submodule change, `python3 scripts/render-platform-declaration.py --check` after ACL/manifest changes, and `bash scripts/check-no-warning-override.sh` before pushing (not wired in CI).
- Run Python lifecycle tests with stdlib `python3 -B -m unittest discover -s tests/ci-lifecycle -v`, not `pytest`.
- In `tests/e2e/`: set both `PLAYWRIGHT_SKIP_WEBSERVER=1` and `BASE_URL` when targeting a running UI — `reuseExistingServer` is `false`, so any listener on `127.0.0.1:5072` fails managed runs.

## Conventions that differ from defaults

- Keep `PartyState.Apply` no-op overloads for every `IRejectionEvent` declared before `Apply(PartyCreated)` in `src/Hexalith.Parties.Contracts/State/PartyState.cs` — suffix-match rehydration misroutes otherwise.
- Define cross-project literals and options once in `src/Hexalith.Parties.Contracts/` (`PartiesClaimTypes`, `PartiesRoles`, `PartiesJsonOptions`, `PartyProjectionNames`, `PartyActorIds`, `PartyDisplayFormat`); never duplicate them in consumer or UI projects.
- Keep `PartyAggregate` single-type discriminated by `PartyType` (`Person | Organization`), never a subtype hierarchy, and preserve Art.18(3): allow `RecordConsent`/`RevokeConsent` while `IsRestricted` is true, but reject them while erasure is in progress.
- Fail closed on canonical store outages in `PartySdkQueryService`: evict active cached party details and nonempty unverified indexes instead of serving stale cache, so erased parties cannot leak across replicas.
- Keep `IPartySearchService` working without `Hexalith.Memories` via `LocalPartySearchService`; only activate `MemoriesPartySearchService` when `Parties:MemoriesSearch:Enabled=true` with a valid absolute `Endpoint`, while keeping cleanup services registered unconditionally.
- Keep `ITenantAccessService` and `IDataSubjectAccessService` off the gateway request path (projection/domain-side only), and resolve consumer identity fail-closed via `PartyIdClaimResolver` (`party_id` + `eventstore:tenant`) — never trust a client-supplied party ID on `/me/*`.
- Add or change package versions in `references/Hexalith.Builds/Props/Directory.Packages.props` (never inline `Version=` in `.csproj`); keep root `Directory.Packages.props` fallbacks gated out of package mode (`HexalithSourceMappingMode=package`).
- Match surrounding XML doc density in Parties code rather than bulk-adding `///` — only `Hexalith.Parties.Contracts` generates a doc file and it suppresses `CS1591`.

## Known pitfalls

- Do not conflate `Parties:CryptoShredding:IsEnabled` (defaults `true`, encryption/erasure feature) with `Parties:Compliance:GdprFeaturesActive` (defaults `false`, suppresses the MVP compliance header/warning only).
- Do not log event payloads, raw exception messages, or party/tenant/actor IDs in projection or erasure logs — log only event types, sequence numbers, and coarse counts, and tag personal-data fields with `[PersonalData]`.
- Do not run `.agents/skills/bmad-sprint-planning/scripts/sprint_plan.py generate` against `_bmad-output/implementation-artifacts/sprint-status.yaml` — it rejects `blocked` and re-slugs frozen story keys; edit the YAML in place (preserving CRLF).
- Do not reference retired projection actors (`PartyDetailProjectionActor`, `PartyIndexProjectionActor`) or `Hexalith.Parties.Server`/`ServiceDefaults` — all were replaced by EventStore SDK handlers (`PartyDetailSdkProjectionHandler`, `PartyIndexSdkProjectionHandler`) and `Hexalith.Commons.ServiceDefaults`.
- Do not bump `Hexalith.FrontComposer` without updating the qualified version allowlist in `tests/e2e/helpers/frontcomposer-assets.ts` and re-running `tests/Hexalith.Parties.UI.Tests/verify-restored-assets.py` — `ui-a11y` fails on unmatched asset hashes.
- Do not use `git add -A` when `references/*` has local submodule drift — stage explicit paths so unintended gitlink changes do not enter commits or trip `rc-gate.yml`.
- Do not assume `Hexalith.Parties` has adopted `Hexalith.CiCd` yet (`.github/hexalith-ci.json` is absent) — use the repo's active `.github/workflows/ci.yml` and `rc-gate.yml` gates until adoption completes.

<!-- /bmad:context -->
<!-- hexalith-cicd:begin -->
CI/CD is owned by Hexalith.CiCd.

Hexalith.CiCd owns `.github/workflows/**`, `.github/hexalith-ci.json`,
`.github/dependabot.yml`, the `references/Hexalith.Builds` gitlink and its
`.gitmodules` section, the delivered CI/CD instruction blocks in `AGENTS.md`,
`CLAUDE.md` and `.github/copilot-instructions.md`, and the required
`permissions.deny` entries in `.claude/settings.json`. Do not edit those owned
files or portions from a module. Propose policy changes in Hexalith.CiCd.
Preserve instructions, settings and submodule sections outside those portions.

At the repository root, the guard forbids release configuration
(`.releaserc*`, `release.config.*`) and commitlint configuration
(`commitlint.config.*`, `.commitlintrc*`). In the root `package.json` it forbids the
top-level `release` and `commitlint` keys and dependency entries for
`semantic-release`, `@semantic-release/*` and `@commitlint/*` under
`dependencies`, `devDependencies`, `optionalDependencies` and
`peerDependencies`. It also forbids commitlint lines in `.husky/commit-msg`
and files matching `**/Directory.Build.rsp` or `**/bmad-testarch-ci/**`
throughout the repository.

When CI fails, fix the product code, tests or dependencies. If the pipeline is
defective, report the failure and run link to Hexalith.CiCd without working
around it. Before every push, run `python3 references/Hexalith.Builds/check.py`
from the module root and require success. Do not disable or suppress dependency
audits, skip or filter out test projects, weaken checks, or add CI skip markers
(including `[skip ci]` variants) or `skip-checks` commit trailers. Do not write
tests that assert workflow YAML text.

Keep product gates: compilation, tests, security and dependency scans, commit
format and package publishing. Module-specific product checks belong in custom
actions enabled through Hexalith.CiCd. Checks of CI itself, agent tooling, story
evidence or workflow YAML do not belong in module CI. Releases follow the
centrally scheduled nightly process.

Start each product branch from current `main`: fetch `origin main` immediately
before creating the branch from `origin/main`. Do not reuse an older base that
predates delivered CI/CD changes. Use the restricted module credential. Report
permission refusals without switching credentials or broadening access.
GitHub permits PR Update branch with the restricted module credential even
when it imports changed workflows. Do not use it to import owned CI/CD changes.
Fetch current `main`, create a new product branch, and reapply only product
changes instead.

Launch Claude Code from the module root. The project-local `Edit` deny rules
protect the whole-owned workflow/config files and Builds subtree while keeping
reads available. File rules cannot target JSON keys or instruction marker
ranges: these instructions and the shared guard protect the owned portions of
settings, instruction files and `.gitmodules`. Never install these denies in
machine-wide settings or work around them through another tool.
<!-- hexalith-cicd:end -->
