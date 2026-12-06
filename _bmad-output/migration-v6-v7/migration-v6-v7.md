---
type: migration
title: Hexalith.Parties Method v6 to v7 migration
status: done
created: 2026-12-04
---

# Hexalith.Parties Method v6 to v7 migration

## Approved decisions

On 2026-12-04 the Administrator selected the Method v6-to-v7 migration, then
approved this plan and the path-only compatibility follow-up. The store remains
in the Parties repository. No other repository was changed and nothing was pushed.

| Question | Approved answer and reason |
| --- | --- |
| Which sources should move? | Use the configured planning and implementation folders under `_bmad-output`, plus the three related standalone spec folders under `_bmad-output/specs`. No additional source has been identified. |
| Separate repository or multi-repository workspace? | No. Keep the existing Parties store. The ownership references in EXT-PARTIES-1 are links, not permission to move content in those repositories. |
| More than one initiative? | No. Use `initiative-parties`. The top-level Parties UI PRD is the canonical requirements source named by the epic breakdown. The dated PRD directory contains its review materials, not a second PRD. Epic 8 and EXT-PARTIES-1 are related to this project but keep separate scope and approval records. |
| Keep earlier document versions? | Yes. Preserve all versions under their own names. Keep the four already-archived readiness reports archived. |
| Finish work in v6 first? | No story is in progress or in review. Carry all three blocked stories and their outstanding owner conditions into v7. |
| Fold unstarted numbered story records? | Use the default, but no numbered story has a final unstarted status. Keep all 58 numbered plans. An old ready-for-dev slice within a blocked story is history, not a new unstarted ticket. |
| How to place standalone records? | Keep untracked-by-sprint standalone build records as direct build inputs at their current paths. Do not invent 184 backlog tickets or declare them active. Adopt the three existing spec folders as initiative document folders rather than promote them to epics. |
| Existing unstaged changes? | Leave the three modified instruction files and the existing deletion of `_bmad-output/project-context.md` untouched. Do not stage them or any submodule pointer. Use the existing HEAD and verified copy as the pre-migration checkpoint. Any local migration checkpoint must contain only approved migration paths, pass the owning repository's pinned commitlint, and never be pushed. |

## Baseline and inventory

Verified backup: `.v6-v7-migration-backup-20261204-1958/`. A SHA-256 comparison
matched all 123 files or symlinks in `_bmad/` and all 10,705 in
`_bmad-output/`, including Git-ignored files. The backup has a local
`.gitignore` with `*` and must never be staged.

- Planning: 190 files, recursively. `epics.md` defines eight epics and 58
  story headings. The separate Epic List uses level-three headings and is not a
  duplicate breakdown. Also present are the canonical PRD, architecture and UX
  sources, review runs, change proposals, readiness reports and research.
- Implementation: 10,470 files, recursively. The root has 287 files and the
  tests tree has 10,183 files. The sprint tracker has 55 done and three blocked
  story rows, eight done epic rows, and eight done retrospective rows.
- Specs: 30 files in three `SPEC.md` folders. None contains `stories.yaml`
  or the lowercase pre-release spec main. All 30 belong to Parties.
- `story-automator/`: 15 files. It remains at the store root. The automation
  owns these artifacts and the Method migration has no conversion for them.
- There is no active v7 initiative or v7 preview ticket breakdown. The
  architecture folders starting with `epic-` are design runs, not containers
  with a ticket board.

## Target layout

- Create `_bmad-output/initiative-parties/initiative-parties.md` and
  `tickets/tickets.toml`. Keep epic numbers and ordering. The eight epics
  get their own envelopes and nested `tickets/` folders.
- Use `parties-ui-prd/parties-ui-prd.md` as the initiative's primary
  requirements source. Preserve separate `prd-parties-2026-08-18/` review
  files and give them a router. Keep `architecture.md` in its namesake folder.
  Move both dated architecture runs whole and rename their spine mains to match
  their folders. Move the UX run whole and add a same-named router linking DESIGN,
  EXPERIENCE, and the existing index. Move the custody research run whole
  with its original name and a same-named primary document.
- Move the three spec folders into the initiative as documents, renaming each
  `SPEC.md` to match its folder and carrying its memlog and companions. Do not
  add epic rows, change readiness, or alter any cross-repository approval.
- Move the v6 tracker, epic source, generated epic contexts if present, and
  superseded build records into `initiative-parties/archive-v6/` unchanged.
  Move the four already-archived readiness reports unchanged to the store
  `archive/`. Put remaining flat planning documents into stem-named
  directories and preserve unrecognized planning files with their containing
  folders. Create `backlog/` with a marker if empty.
- Move the deferred-work ledger to the initiative root byte-for-byte, as
  required by the Method guide and the v7 Loop reader. Preserve the deferred
  archive there as historical companion. Keep the six open/in-progress sprint
  action items with original owner, status, and epic provenance in the
  initiative Notes. The immutable archived tracker keeps the completed items.
- Move named story/epic research, walkthroughs and evidence to the epic only
  when their owning epic is explicit. Put shared evidence, unmatched receipts
  with evidence provenance, and the test summary in the initiative. Keep
  evidence bytes and nested layout; treat captured manifests, payloads, logs,
  patches, and test outputs as historical, not as live links to edit.
- Keep unclaimed implementation outputs where they are. Preserve standalone
  specs at their current paths for direct-build input. Leave the deleted
  `project-context.md` deleted. Do not modify unowned external artifacts.

## Ticket conversion and verification

- Preserve the original tracker key in each v7 entry. Keep each story ID,
  including Story 2.5 before 2.4, and derive intent, verification and
  acceptance criteria from the original breakdown and build record. Reconcile
  older status spellings against the sprint tracker. Assign each plan a valid
  build type. Preserve only evidenced baselines and list missing ones.
- Copy the epic descriptions, requirements, constraints and done checks from
  the PRD and breakdown. Trace the nine functional requirement buckets through
  the existing FR coverage map and into entries. Keep PRD nonfunctional
  constraints and the maintenance-source requirements. Encode the declared epic
  dependencies and active story dependencies only. The 3.5 → 3.6 and 4.1 →
  4.2 chains are documented as historical, not active gates.
- Keep the eight recorded epic statuses as historical status, including Epic 8
  closed with deferrals. The 8.7/8.8/8.9 plans stay blocked. Completed
  iterations on slices must not promote their parent stories.
- Join multiple 8.6, 8.7 and 8.8 records, using the highest numbered build
  suffix where applicable (8.7 suffix 9 and 8.8 suffix 5), otherwise the
  newest recorded commit (8.6 original story). Preserve the earlier text
  under prior builds and its original files in the archive. Keep the 8.6 AC1
  instructions as a companion, not a competing build record; preserve the
  8.8 EventStore JWT parity slice as completed history, not as a second ticket.
- Keep the eight retrospectives at their epic roots. Set a verdict only when
  the original text records it. Use the six still-active tracker action items
  as Notes, not story entries.
- Verify archived sources and evidence by hash, inventory coverage, every
  ticket and joined plan with the installed ticket CLI, requirement trace,
  dependencies, and link resolution. Record each shipped migration checklist
  result here. Record pre-existing broken links and missing baselines apart.
  Verify only approved paths are staged and the backup is excluded.

## Configuration and compatibility

- Set `[core].active_initiative = "initiative-parties"` in the ignored
  `_bmad/custom/config.user.toml`, preserving existing answers. Override
  `[modules.core-tools].design_system` in the team custom TOML so it refers
  to the moved UX DESIGN.md. Leave installer-owned TOML and legacy source
  keys alone. There is no custom PO file to clean up and no need for a
  separate ticket-store config.
- Rewrite live references inside the artifact store that the migration owns.
  Recompute relative paths from new folders. Preserve historical snapshots
  and byte-for-byte archives. List the outside-store references separately
  instead of silently editing them during the migration.
- Recommended compatibility follow-up: update the Story 7.1, 7.4 and 7.8
  Playwright artifact fixture paths, the Python runtime-observation fixture
  path, and path-specific Git attributes that refer to actually moved files.
  Preserve the tests' substantive assertions. Update live docs links where
  their targets move, without rewriting historical receipts or unrelated
  instruction edits. Run the relevant Python and Playwright artifact checks
  after the retargeting. The migration guide itself does not authorize edits
  outside the store.
- The stale BMad shared scripts are a separate setup operation. Do not refresh
  the installation, change dependencies, start a separate workspace, or push.
  Approval of this plan does not authorize other repositories.

## Numbered stories

The plan path for each row below is
`initiative-parties/tickets/<epic slug>/tickets/<plan file>`.
The sprint key is the value of the v7 entry's `v6_key`.

### Epic 1 · `epic-app-foundation-secure-sign-in`

| v6 key | Status | v7 entry | Plan file | Source records |
| --- | --- | --- | --- | --- |
| `1-1-stand-up-the-hexalith-parties-ui-blazor-server-host` | done | 1 | `story-stand-up-the-hexalith-parties-ui-blazor-server-host-plan.md` | `1-1-stand-up-the-hexalith-parties-ui-blazor-server-host.md` |
| `1-2-host-owned-oidc-sign-in-server-side-tokens-never-reach-the-browser` | done | 2 | `story-host-owned-oidc-sign-in-server-side-tokens-never-reach-the-browser-plan.md` | `1-2-host-owned-oidc-sign-in-server-side-tokens-never-reach-the-browser.md` |
| `1-3-role-based-landing-and-policy-gated-navigation` | done | 3 | `story-role-based-landing-and-policy-gated-navigation-plan.md` | `1-3-role-based-landing-and-policy-gated-navigation.md` |
| `1-4-fail-closed-party-id-claim-resolution` | done | 4 | `story-fail-closed-party-id-claim-resolution-plan.md` | `1-4-fail-closed-party-id-claim-resolution.md` |
| `1-5-consumer-own-data-self-authorization-defense-in-depth` | done | 5 | `story-consumer-own-data-self-authorization-defense-in-depth-plan.md` | `1-5-consumer-own-data-self-authorization-defense-in-depth.md` |
| `1-6-canonical-statuskind-ui-mapping-with-aria-live-politeness-split` | done | 6 | `story-canonical-statuskind-ui-mapping-with-aria-live-politeness-split-plan.md` | `1-6-canonical-statuskind-ui-mapping-with-aria-live-politeness-split.md` |
| `1-7-live-freshness-via-signalr-shared-optimistic-reconcile-effect` | done | 7 | `story-live-freshness-via-signalr-shared-optimistic-reconcile-effect-plan.md` | `1-7-live-freshness-via-signalr-shared-optimistic-reconcile-effect.md` |
| `1-8-shared-domain-components-party-state-badge-freshness-indicator-gdpr-destructive-button` | done | 8 | `story-shared-domain-components-party-state-badge-freshness-indicator-gdpr-destructive-button-plan.md` | `1-8-shared-domain-components-party-state-badge-freshness-indicator-gdpr-destructive-button.md` |
| `1-9-accessibility-foundation-and-ci-a11y-gate-wcag-2-2-aa` | done | 9 | `story-accessibility-foundation-and-ci-a11y-gate-wcag-2-2-aa-plan.md` | `1-9-accessibility-foundation-and-ci-a11y-gate-wcag-2-2-aa.md` |
| `1-10-deploy-parties-ui-container-k8s-with-production-kms-prerequisite-gate` | done | 10 | `story-deploy-parties-ui-container-k8s-with-production-kms-prerequisite-gate-plan.md` | `1-10-deploy-parties-ui-container-k8s-with-production-kms-prerequisite-gate.md` |

### Epic 2 · `epic-admin-party-records-management`

| v6 key | Status | v7 entry | Plan file | Source records |
| --- | --- | --- | --- | --- |
| `2-1-embed-the-admin-area-behind-the-admin-policy` | done | 1 | `story-embed-the-admin-area-behind-the-admin-policy-plan.md` | `2-1-embed-the-admin-area-behind-the-admin-policy.md` |
| `2-2-parties-list-with-search-filters-and-paging-fr-admin-1` | done | 2 | `story-parties-list-with-search-filters-and-paging-fr-admin-1-plan.md` | `2-2-parties-list-with-search-filters-and-paging-fr-admin-1.md` |
| `2-3-party-detail-fr-admin-2` | done | 3 | `story-party-detail-fr-admin-2-plan.md` | `2-3-party-detail-fr-admin-2.md` |
| `2-5-party-picker-re-skin-full-wai-aria-combobox-d11-ux-dr7` | done | 5 | `story-party-picker-re-skin-full-wai-aria-combobox-d11-ux-dr7-plan.md` | `2-5-party-picker-re-skin-full-wai-aria-combobox-d11-ux-dr7.md` |
| `2-4-create-and-edit-a-party-with-validation-fr-admin-3` | done | 4 | `story-create-and-edit-a-party-with-validation-fr-admin-3-plan.md` | `2-4-create-and-edit-a-party-with-validation-fr-admin-3.md` |

### Epic 3 · `epic-admin-gdpr-dpo-operations`

| v6 key | Status | v7 entry | Plan file | Source records |
| --- | --- | --- | --- | --- |
| `3-1-gdpr-operations-page` | done | 1 | `story-gdpr-operations-page-plan.md` | `3-1-gdpr-operations-page.md` |
| `3-2-erase-a-party-with-typed-name-confirmation` | done | 2 | `story-erase-a-party-with-typed-name-confirmation-plan.md` | `3-2-erase-a-party-with-typed-name-confirmation.md` |
| `3-3-restrict-lift-restriction-and-record-revoke-consent` | done | 3 | `story-restrict-lift-restriction-and-record-revoke-consent-plan.md` | `3-3-restrict-lift-restriction-and-record-revoke-consent.md` |
| `3-4-data-export-art-20-and-processing-records-art-30` | done | 4 | `story-data-export-art-20-and-processing-records-art-30-plan.md` | `3-4-data-export-art-20-and-processing-records-art-30.md` |
| `3-5-eventstore-erasure-verification-contract-backend-cross-submodule-approval-gated` | done | 5 | `story-eventstore-erasure-verification-contract-backend-cross-submodule-approval-gated-plan.md` | `3-5-eventstore-erasure-verification-contract-backend-cross-submodule-approval-gated.md` |
| `3-6-admin-erasure-verification-report-ui-consumes-the-d7-contract` | done | 6 | `story-admin-erasure-verification-report-ui-consumes-the-d7-contract-plan.md` | `3-6-admin-erasure-verification-report-ui-consumes-the-d7-contract.md` |

### Epic 4 · `epic-consumer-identity-binding-my-profile`

| v6 key | Status | v7 entry | Plan file | Source records |
| --- | --- | --- | --- | --- |
| `4-1-decide-the-consumer-identity-party-id-binding-mechanism-completed-discovery-prerequisite` | done | 1 | `story-decide-the-consumer-identity-party-id-binding-mechanism-completed-discovery-prerequisite-plan.md` | `4-1-decide-the-consumer-identity-party-id-binding-mechanism-design-spike-adr.md` |
| `4-2-implement-admin-link-party-id-binding-provisioning` | done | 2 | `story-implement-admin-link-party-id-binding-provisioning-plan.md` | `4-2-implement-admin-link-party-id-binding-provisioning.md` |
| `4-3-stand-up-the-consumerportal-rcl-and-consumer-area` | done | 3 | `story-stand-up-the-consumerportal-rcl-and-consumer-area-plan.md` | `4-3-stand-up-the-consumerportal-rcl-and-consumer-area.md` |
| `4-4-my-profile-fr-consumer-1` | done | 4 | `story-my-profile-fr-consumer-1-plan.md` | `4-4-my-profile-fr-consumer-1.md` |
| `4-5-edit-my-profile-fr-consumer-2` | done | 5 | `story-edit-my-profile-fr-consumer-2-plan.md` | `4-5-edit-my-profile-fr-consumer-2.md` |

### Epic 5 · `epic-consumer-consent-data-export-erasure`

| v6 key | Status | v7 entry | Plan file | Source records |
| --- | --- | --- | --- | --- |
| `5-1-my-consent-grant-withdraw-with-honest-lawful-basis-split-fr-consumer-3` | done | 1 | `story-my-consent-grant-withdraw-with-honest-lawful-basis-split-fr-consumer-3-plan.md` | `5-1-my-consent-grant-withdraw-with-honest-lawful-basis-split-fr-consumer-3.md` |
| `5-2-my-data-privacy-export-my-data-fr-consumer-4` | done | 2 | `story-my-data-privacy-export-my-data-fr-consumer-4-plan.md` | `5-2-my-data-privacy-export-my-data-fr-consumer-4.md` |
| `5-3-my-data-privacy-request-cancel-erasure-fr-consumer-4` | done | 3 | `story-my-data-privacy-request-cancel-erasure-fr-consumer-4-plan.md` | `5-3-my-data-privacy-request-cancel-erasure-fr-consumer-4.md` |
| `5-4-my-data-privacy-see-whats-processed-about-me-fr-consumer-4` | done | 4 | `story-my-data-privacy-see-whats-processed-about-me-fr-consumer-4-plan.md` | `5-4-my-data-privacy-see-whats-processed-about-me-fr-consumer-4.md` |

### Epic 6 · `epic-internal-code-consolidation-class-a`

| v6 key | Status | v7 entry | Plan file | Source records |
| --- | --- | --- | --- | --- |
| `6-1-shared-claim-types-and-extraction-helpers-a1-a5` | done | 1 | `story-shared-claim-types-and-extraction-helpers-a1-a5-plan.md` | `6-1-shared-claim-types-and-extraction-helpers-a1-a5.md` |
| `6-2-canonical-wire-json-serializer-options-a2` | done | 2 | `story-canonical-wire-json-serializer-options-a2-plan.md` | `6-2-canonical-wire-json-serializer-options-a2.md` |
| `6-3-shared-claims-transformation-library-a3` | done | 3 | `story-shared-claims-transformation-library-a3-plan.md` | `6-3-shared-claims-transformation-library-a3.md` |
| `6-4-projection-names-and-actor-id-builders-a4` | done | 4 | `story-projection-names-and-actor-id-builders-a4-plan.md` | `6-4-projection-names-and-actor-id-builders-a4.md` |
| `6-5-gdpr-client-mapping-tenant-heuristic-and-export-filename-a6-a7-a8` | done | 5 | `story-gdpr-client-mapping-tenant-heuristic-and-export-filename-a6-a7-a8-plan.md` | `6-5-gdpr-client-mapping-tenant-heuristic-and-export-filename-a6-a7-a8.md` |
| `6-6-shared-role-arrays-and-policy-names-a9` | done | 6 | `story-shared-role-arrays-and-policy-names-a9-plan.md` | `6-6-shared-role-arrays-and-policy-names-a9.md` |
| `6-7-shared-portal-display-formatters-a10` | done | 7 | `story-shared-portal-display-formatters-a10-plan.md` | `6-7-shared-portal-display-formatters-a10.md` |

### Epic 7 · `epic-platform-alignment-adopt-commons-eventstore-class-b`

| v6 key | Status | v7 entry | Plan file | Source records |
| --- | --- | --- | --- | --- |
| `7-1-platform-target-destination-adr-and-release-rollback-plan` | done | 1 | `story-platform-target-destination-adr-and-release-rollback-plan-plan.md` | `7-1-platform-target-destination-adr-and-release-rollback-plan.md` |
| `7-2-commons-service-defaults-correlation-problemdetails-and-paging` | done | 2 | `story-commons-service-defaults-correlation-problemdetails-and-paging-plan.md` | `7-2-commons-service-defaults-correlation-problemdetails-and-paging.md` |
| `7-3-search-normalization-and-frontcomposer-ui-orchestration-convergence` | done | 3 | `story-search-normalization-and-frontcomposer-ui-orchestration-convergence-plan.md` | `7-3-search-normalization-and-frontcomposer-ui-orchestration-convergence.md` |
| `7-4-projection-platform-compatibility-adapter` | done | 4 | `story-projection-platform-compatibility-adapter-plan.md` | `7-4-projection-platform-compatibility-adapter.md` |
| `7-5-projection-checkpoint-rebuild-migration-and-local-code-removal` | done | 5 | `story-projection-checkpoint-rebuild-migration-and-local-code-removal-plan.md` | `7-5-projection-checkpoint-rebuild-migration-and-local-code-removal.md` |
| `7-6-crypto-key-management-adr-and-compatibility-harness` | done | 6 | `story-crypto-key-management-adr-and-compatibility-harness-plan.md` | `7-6-crypto-key-management-adr-and-compatibility-harness.md` |
| `7-7-crypto-key-management-migration-behind-eventstore-provider-contracts` | done | 7 | `story-crypto-key-management-migration-behind-eventstore-provider-contracts-plan.md` | `7-7-crypto-key-management-migration-behind-eventstore-provider-contracts.md` |
| `7-8-release-rollback-cleanup-and-readiness-gate` | done | 8 | `story-release-rollback-cleanup-and-readiness-gate-plan.md` | `7-8-release-rollback-cleanup-and-readiness-gate.md` |

### Epic 8 · `epic-domain-focus-refactoring-and-platform-extraction-class-c`

| v6 key | Status | v7 entry | Plan file | Source records |
| --- | --- | --- | --- | --- |
| `8-1-baseline-and-release-blocker-stabilization` | done | 1 | `story-baseline-and-release-blocker-stabilization-plan.md` | `spec-8-1-baseline-and-release-blocker-stabilization.md` |
| `8-2-identifier-correctness-and-zero-risk-hygiene` | done | 2 | `story-identifier-correctness-and-zero-risk-hygiene-plan.md` | `spec-8-2-identifier-correctness-and-zero-risk-hygiene.md` |
| `8-3-platform-api-prerequisites` | done | 3 | `story-platform-api-prerequisites-plan.md` | `spec-8-3-platform-api-prerequisites.md` |
| `8-4-leaf-project-retirement` | done | 4 | `story-leaf-project-retirement-plan.md` | `spec-8-4-leaf-project-retirement.md` |
| `8-5-eventstore-domain-service-sdk-host-cutover` | done | 5 | `story-eventstore-domain-service-sdk-host-cutover-plan.md` | `spec-8-5-eventstore-domain-service-sdk-host-cutover.md` |
| `8-6-projection-and-query-sdk-migration` | done | 6 | `story-projection-and-query-sdk-migration-plan.md` | `8-6-ac1-llm-instructions.md`, `8-6-projection-and-query-sdk-migration.md`, `spec-8-6-projection-and-query-sdk-migration.md` |
| `8-7-data-protection-extraction` | blocked | 7 | `story-data-protection-extraction-plan.md` | `8-7-data-protection-extraction.md`, `spec-8-7-data-protection-extraction-2.md`, `spec-8-7-data-protection-extraction-3.md`, `spec-8-7-data-protection-extraction-4.md`, `spec-8-7-data-protection-extraction-5.md`, `spec-8-7-data-protection-extraction-6.md`, `spec-8-7-data-protection-extraction-7.md`, `spec-8-7-data-protection-extraction-8.md`, `spec-8-7-data-protection-extraction-9.md`, `spec-8-7-data-protection-extraction.md` |
| `8-8-client-mcp-apphost-build-and-deploy-cleanup` | blocked | 8 | `story-client-mcp-apphost-build-and-deploy-cleanup-plan.md` | `8-8-client-mcp-apphost-build-and-deploy-cleanup.md`, `spec-8-8-client-mcp-apphost-build-and-deploy-cleanup-2.md`, `spec-8-8-client-mcp-apphost-build-and-deploy-cleanup-3.md`, `spec-8-8-client-mcp-apphost-build-and-deploy-cleanup-4.md`, `spec-8-8-client-mcp-apphost-build-and-deploy-cleanup-5.md`, `spec-8-8-client-mcp-apphost-build-and-deploy-cleanup.md`, `spec-8-8-eventstore-aspire-audience-aware-jwt-parity.md` |
| `8-9-ui-frontcomposer-and-fluent-consolidation` | blocked | 9 | `story-ui-frontcomposer-and-fluent-consolidation-plan.md` | `spec-8-9-ui-frontcomposer-and-fluent-consolidation.md` |
| `8-10-final-readiness-documentation-and-retirement-gate` | done | 10 | `story-final-readiness-documentation-and-retirement-gate-plan.md` | `spec-8-10-final-readiness-documentation-and-retirement-gate.md` |
| `8-11-validation-fallback-ladder-runner-and-guidance` | done | 11 | `story-validation-fallback-ladder-runner-and-guidance-plan.md` | `spec-8-11-validation-fallback-ladder-runner-and-guidance.md` |
| `8-12-parties-only-zot-container-publish-ci` | done | 12 | `story-parties-only-zot-container-publish-ci-plan.md` | `spec-8-12-parties-only-zot-container-publish-ci.md` |
| `8-13-retire-legacy-deployment-artifacts` | done | 13 | `story-retire-legacy-deployment-artifacts-plan.md` | `spec-8-13-retire-legacy-deployment-artifacts.md` |

## Document moves

- `planning-artifacts/architecture/epic-7-platform-alignment-2026-06-29/` → `initiative-parties/architecture/epic-7-platform-alignment-2026-06-29/`
- `planning-artifacts/architecture/epic-8-domain-focus-2026-07-06/` → `initiative-parties/architecture/epic-8-domain-focus-2026-07-06/`
- `planning-artifacts/prds/prd-parties-2026-08-18/` → `initiative-parties/prd-parties-2026-08-18/`
- `planning-artifacts/research/technical-custody-backend-feasibility-2026-10-25/` → `initiative-parties/technical-custody-backend-feasibility-2026-10-25/`
- `planning-artifacts/ux-designs/ux-parties-2026-06-09/` → `initiative-parties/ux-parties-2026-06-09/`
- `specs/spec-epic-8-domain-focus/` → `initiative-parties/spec-epic-8-domain-focus/`
- `specs/spec-ext-parties-1-continuation/` → `initiative-parties/spec-ext-parties-1-continuation/`
- `specs/spec-ext-parties-1-contract-amendment/` → `initiative-parties/spec-ext-parties-1-contract-amendment/`
- Already archived readiness material remains archived under `archive/`.
- Flat planning documents move as follows.

  - `planning-artifacts/actor-history-retention-policy-v1.md` → `initiative-parties/actor-history-retention-policy-v1/actor-history-retention-policy-v1.md`
  - `planning-artifacts/adr-consumer-party-id-binding.md` → `initiative-parties/adr-consumer-party-id-binding/adr-consumer-party-id-binding.md`
  - `planning-artifacts/adr-epic-7-crypto-key-management-split-2026-06-29.md` → `initiative-parties/adr-epic-7-crypto-key-management-split-2026-06-29/adr-epic-7-crypto-key-management-split-2026-06-29.md`
  - `planning-artifacts/adr-epic-7-platform-target-destinations.md` → `initiative-parties/adr-epic-7-platform-target-destinations/adr-epic-7-platform-target-destinations.md`
  - `planning-artifacts/architecture.md` → `initiative-parties/architecture/architecture.md`
  - `planning-artifacts/epic-7-final-readiness-2026-06-29.md` → `initiative-parties/planning-records/epic-7-final-readiness-2026-06-29/epic-7-final-readiness-2026-06-29.md`
  - `planning-artifacts/epic-7-implementation-plan-2026-06-29.md` → `initiative-parties/planning-records/epic-7-implementation-plan-2026-06-29/epic-7-implementation-plan-2026-06-29.md`
  - `planning-artifacts/epic-7-planning-approval-2026-06-29.md` → `initiative-parties/planning-records/epic-7-planning-approval-2026-06-29/epic-7-planning-approval-2026-06-29.md`
  - `planning-artifacts/epic-7-release-rollback-plan-2026-06-29.md` → `initiative-parties/planning-records/epic-7-release-rollback-plan-2026-06-29/epic-7-release-rollback-plan-2026-06-29.md`
  - `planning-artifacts/epics.md` → `initiative-parties/archive-v6/epics.md`
  - `planning-artifacts/implementation-readiness-report-2026-06-21.md` → `initiative-parties/implementation-readiness-report-2026-06-21/implementation-readiness-report-2026-06-21.md`
  - `planning-artifacts/implementation-readiness-report-2026-06-27.md` → `initiative-parties/implementation-readiness-report-2026-06-27/implementation-readiness-report-2026-06-27.md`
  - `planning-artifacts/implementation-readiness-report-2026-06-28.md` → `initiative-parties/implementation-readiness-report-2026-06-28/implementation-readiness-report-2026-06-28.md`
  - `planning-artifacts/implementation-readiness-report-2026-06-29.md` → `initiative-parties/implementation-readiness-report-2026-06-29/implementation-readiness-report-2026-06-29.md`
  - `planning-artifacts/implementation-readiness-report-2026-07-07.md` → `initiative-parties/implementation-readiness-report-2026-07-07/implementation-readiness-report-2026-07-07.md`
  - `planning-artifacts/implementation-readiness-report-2026-07-17.md` → `initiative-parties/implementation-readiness-report-2026-07-17/implementation-readiness-report-2026-07-17.md`
  - `planning-artifacts/implementation-readiness-scope-addendum-2026-10-09.md` → `initiative-parties/implementation-readiness-scope-addendum-2026-10-09/implementation-readiness-scope-addendum-2026-10-09.md`
  - `planning-artifacts/parties-ui-prd.md` → `initiative-parties/parties-ui-prd/parties-ui-prd.md`
  - `planning-artifacts/sprint-change-proposal-2026-06-09.md` → `initiative-parties/sprint-change-proposal-2026-06-09/sprint-change-proposal-2026-06-09.md`
  - `planning-artifacts/sprint-change-proposal-2026-06-12-eventstore-admin-ui-keycloak-https.md` → `initiative-parties/sprint-change-proposal-2026-06-12-eventstore-admin-ui-keycloak-https/sprint-change-proposal-2026-06-12-eventstore-admin-ui-keycloak-https.md`
  - `planning-artifacts/sprint-change-proposal-2026-06-16-kubernetes-nginx-deploy-path.md` → `initiative-parties/sprint-change-proposal-2026-06-16-kubernetes-nginx-deploy-path/sprint-change-proposal-2026-06-16-kubernetes-nginx-deploy-path.md`
  - `planning-artifacts/sprint-change-proposal-2026-06-16-letsencrypt-certificate-deployment-alignment.md` → `initiative-parties/sprint-change-proposal-2026-06-16-letsencrypt-certificate-deployment-alignment/sprint-change-proposal-2026-06-16-letsencrypt-certificate-deployment-alignment.md`
  - `planning-artifacts/sprint-change-proposal-2026-06-21-aspire-sdk-alignment-and-proposal-status-hygiene.md` → `initiative-parties/sprint-change-proposal-2026-06-21-aspire-sdk-alignment-and-proposal-status-hygiene/sprint-change-proposal-2026-06-21-aspire-sdk-alignment-and-proposal-status-hygiene.md`
  - `planning-artifacts/sprint-change-proposal-2026-06-21-deferred-work-reconciliation.md` → `initiative-parties/sprint-change-proposal-2026-06-21-deferred-work-reconciliation/sprint-change-proposal-2026-06-21-deferred-work-reconciliation.md`
  - `planning-artifacts/sprint-change-proposal-2026-06-21-planning-artifact-deploy-alignment.md` → `initiative-parties/sprint-change-proposal-2026-06-21-planning-artifact-deploy-alignment/sprint-change-proposal-2026-06-21-planning-artifact-deploy-alignment.md`
  - `planning-artifacts/sprint-change-proposal-2026-06-26.md` → `initiative-parties/sprint-change-proposal-2026-06-26/sprint-change-proposal-2026-06-26.md`
  - `planning-artifacts/sprint-change-proposal-2026-06-27-epic2-sequencing-and-readiness-followup.md` → `initiative-parties/sprint-change-proposal-2026-06-27-epic2-sequencing-and-readiness-followup/sprint-change-proposal-2026-06-27-epic2-sequencing-and-readiness-followup.md`
  - `planning-artifacts/sprint-change-proposal-2026-06-27-readiness-reconciliation.md` → `initiative-parties/sprint-change-proposal-2026-06-27-readiness-reconciliation/sprint-change-proposal-2026-06-27-readiness-reconciliation.md`
  - `planning-artifacts/sprint-change-proposal-2026-06-27.md` → `initiative-parties/sprint-change-proposal-2026-06-27/sprint-change-proposal-2026-06-27.md`
  - `planning-artifacts/sprint-change-proposal-2026-06-28.md` → `initiative-parties/sprint-change-proposal-2026-06-28/sprint-change-proposal-2026-06-28.md`
  - `planning-artifacts/sprint-change-proposal-2026-06-29-epic7-story-file-readiness.md` → `initiative-parties/sprint-change-proposal-2026-06-29-epic7-story-file-readiness/sprint-change-proposal-2026-06-29-epic7-story-file-readiness.md`
  - `planning-artifacts/sprint-change-proposal-2026-06-29.md` → `initiative-parties/sprint-change-proposal-2026-06-29/sprint-change-proposal-2026-06-29.md`
  - `planning-artifacts/sprint-change-proposal-2026-07-06.md` → `initiative-parties/sprint-change-proposal-2026-07-06/sprint-change-proposal-2026-07-06.md`
  - `planning-artifacts/sprint-change-proposal-2026-07-07-crypto-key-management-retention.md` → `initiative-parties/sprint-change-proposal-2026-07-07-crypto-key-management-retention/sprint-change-proposal-2026-07-07-crypto-key-management-retention.md`
  - `planning-artifacts/sprint-change-proposal-2026-07-07-file-list-pre-review-gate.md` → `initiative-parties/sprint-change-proposal-2026-07-07-file-list-pre-review-gate/sprint-change-proposal-2026-07-07-file-list-pre-review-gate.md`
  - `planning-artifacts/sprint-change-proposal-2026-07-07-gitlink-rc-gate.md` → `initiative-parties/sprint-change-proposal-2026-07-07-gitlink-rc-gate/sprint-change-proposal-2026-07-07-gitlink-rc-gate.md`
  - `planning-artifacts/sprint-change-proposal-2026-07-07-platform-prerequisite-routing.md` → `initiative-parties/sprint-change-proposal-2026-07-07-platform-prerequisite-routing/sprint-change-proposal-2026-07-07-platform-prerequisite-routing.md`
  - `planning-artifacts/sprint-change-proposal-2026-07-07-projection-rollback-retention.md` → `initiative-parties/sprint-change-proposal-2026-07-07-projection-rollback-retention/sprint-change-proposal-2026-07-07-projection-rollback-retention.md`
  - `planning-artifacts/sprint-change-proposal-2026-07-07-validation-ladder-runner.md` → `initiative-parties/sprint-change-proposal-2026-07-07-validation-ladder-runner/sprint-change-proposal-2026-07-07-validation-ladder-runner.md`
  - `planning-artifacts/sprint-change-proposal-2026-07-07.md` → `initiative-parties/sprint-change-proposal-2026-07-07/sprint-change-proposal-2026-07-07.md`
  - `planning-artifacts/sprint-change-proposal-2026-07-08-agent-facing-validation-ladder.md` → `initiative-parties/sprint-change-proposal-2026-07-08-agent-facing-validation-ladder/sprint-change-proposal-2026-07-08-agent-facing-validation-ladder.md`
  - `planning-artifacts/sprint-change-proposal-2026-07-08-parties-only-zot-ci-container-publish.md` → `initiative-parties/sprint-change-proposal-2026-07-08-parties-only-zot-ci-container-publish/sprint-change-proposal-2026-07-08-parties-only-zot-ci-container-publish.md`
  - `planning-artifacts/sprint-change-proposal-2026-07-08-retire-legacy-deployment-artifacts.md` → `initiative-parties/sprint-change-proposal-2026-07-08-retire-legacy-deployment-artifacts/sprint-change-proposal-2026-07-08-retire-legacy-deployment-artifacts.md`
  - `planning-artifacts/sprint-change-proposal-2026-07-09-g12-package-publishing-source-mode-ci.md` → `initiative-parties/sprint-change-proposal-2026-07-09-g12-package-publishing-source-mode-ci/sprint-change-proposal-2026-07-09-g12-package-publishing-source-mode-ci.md`
  - `planning-artifacts/sprint-change-proposal-2026-07-09-tenants-ci-cd-parity.md` → `initiative-parties/sprint-change-proposal-2026-07-09-tenants-ci-cd-parity/sprint-change-proposal-2026-07-09-tenants-ci-cd-parity.md`
  - `planning-artifacts/sprint-change-proposal-2026-07-11-eventstore-additive-api-prerequisite-routing.md` → `initiative-parties/sprint-change-proposal-2026-07-11-eventstore-additive-api-prerequisite-routing/sprint-change-proposal-2026-07-11-eventstore-additive-api-prerequisite-routing.md`
  - `planning-artifacts/sprint-change-proposal-2026-07-11-eventstore-owner-sdk-parity-evidence-gate.md` → `initiative-parties/sprint-change-proposal-2026-07-11-eventstore-owner-sdk-parity-evidence-gate/sprint-change-proposal-2026-07-11-eventstore-owner-sdk-parity-evidence-gate.md`
  - `planning-artifacts/sprint-change-proposal-2026-07-11.md` → `initiative-parties/sprint-change-proposal-2026-07-11/sprint-change-proposal-2026-07-11.md`
  - `planning-artifacts/sprint-change-proposal-2026-07-16-available-row-consumption-identities.md` → `initiative-parties/sprint-change-proposal-2026-07-16-available-row-consumption-identities/sprint-change-proposal-2026-07-16-available-row-consumption-identities.md`
  - `planning-artifacts/sprint-change-proposal-2026-07-16-ci-invalid-package-version.md` → `initiative-parties/sprint-change-proposal-2026-07-16-ci-invalid-package-version/sprint-change-proposal-2026-07-16-ci-invalid-package-version.md`
  - `planning-artifacts/sprint-change-proposal-2026-07-16-crypto-key-management-retention-revalidation.md` → `initiative-parties/sprint-change-proposal-2026-07-16-crypto-key-management-retention-revalidation/sprint-change-proposal-2026-07-16-crypto-key-management-retention-revalidation.md`
  - `planning-artifacts/sprint-change-proposal-2026-07-16-epics-7-8-maintenance-scope.md` → `initiative-parties/sprint-change-proposal-2026-07-16-epics-7-8-maintenance-scope/sprint-change-proposal-2026-07-16-epics-7-8-maintenance-scope.md`
  - `planning-artifacts/sprint-change-proposal-2026-07-16-frontcomposer-navigation-accessibility.md` → `initiative-parties/sprint-change-proposal-2026-07-16-frontcomposer-navigation-accessibility/sprint-change-proposal-2026-07-16-frontcomposer-navigation-accessibility.md`
  - `planning-artifacts/sprint-change-proposal-2026-07-16-g4-g11-frontcomposer-shared-primitives-routing.md` → `initiative-parties/sprint-change-proposal-2026-07-16-g4-g11-frontcomposer-shared-primitives-routing/sprint-change-proposal-2026-07-16-g4-g11-frontcomposer-shared-primitives-routing.md`
  - `planning-artifacts/sprint-change-proposal-2026-07-16-g7-g9-tenant-claims-ownership.md` → `initiative-parties/sprint-change-proposal-2026-07-16-g7-g9-tenant-claims-ownership/sprint-change-proposal-2026-07-16-g7-g9-tenant-claims-ownership.md`
  - `planning-artifacts/sprint-change-proposal-2026-07-16-g8-aspire-publish-helper-routing.md` → `initiative-parties/sprint-change-proposal-2026-07-16-g8-aspire-publish-helper-routing/sprint-change-proposal-2026-07-16-g8-aspire-publish-helper-routing.md`
  - `planning-artifacts/sprint-change-proposal-2026-07-16.md` → `initiative-parties/sprint-change-proposal-2026-07-16/sprint-change-proposal-2026-07-16.md`
  - `planning-artifacts/sprint-change-proposal-2026-07-31-crypto-key-management-retention-revalidation.md` → `initiative-parties/sprint-change-proposal-2026-07-31-crypto-key-management-retention-revalidation/sprint-change-proposal-2026-07-31-crypto-key-management-retention-revalidation.md`
  - `planning-artifacts/sprint-change-proposal-2026-07-31-epics-7-8-maintenance-scope-revalidation.md` → `initiative-parties/sprint-change-proposal-2026-07-31-epics-7-8-maintenance-scope-revalidation/sprint-change-proposal-2026-07-31-epics-7-8-maintenance-scope-revalidation.md`
  - `planning-artifacts/sprint-change-proposal-2026-07-31-g7-g9-owner-api-delivery.md` → `initiative-parties/sprint-change-proposal-2026-07-31-g7-g9-owner-api-delivery/sprint-change-proposal-2026-07-31-g7-g9-owner-api-delivery.md`
  - `planning-artifacts/sprint-change-proposal-2026-07-31.md` → `initiative-parties/sprint-change-proposal-2026-07-31/sprint-change-proposal-2026-07-31.md`
  - `planning-artifacts/sprint-change-proposal-2026-08-01-projection-rollback-retention-revalidation.md` → `initiative-parties/sprint-change-proposal-2026-08-01-projection-rollback-retention-revalidation/sprint-change-proposal-2026-08-01-projection-rollback-retention-revalidation.md`
  - `planning-artifacts/sprint-change-proposal-2026-08-01.md` → `initiative-parties/sprint-change-proposal-2026-08-01/sprint-change-proposal-2026-08-01.md`
  - `planning-artifacts/sprint-change-proposal-2026-08-02-story-8-6-eventstore-identity-authorization-backfill.md` → `initiative-parties/sprint-change-proposal-2026-08-02-story-8-6-eventstore-identity-authorization-backfill/sprint-change-proposal-2026-08-02-story-8-6-eventstore-identity-authorization-backfill.md`
  - `planning-artifacts/sprint-change-proposal-2026-08-04.md` → `initiative-parties/sprint-change-proposal-2026-08-04/sprint-change-proposal-2026-08-04.md`
  - `planning-artifacts/sprint-change-proposal-2026-08-19-story-8-10-frontcomposer-shell-slice-backfill.md` → `initiative-parties/sprint-change-proposal-2026-08-19-story-8-10-frontcomposer-shell-slice-backfill/sprint-change-proposal-2026-08-19-story-8-10-frontcomposer-shell-slice-backfill.md`
  - `planning-artifacts/sprint-change-proposal-2026-09-06-sprint-status-key-freeze-and-blocked-status.md` → `initiative-parties/sprint-change-proposal-2026-09-06-sprint-status-key-freeze-and-blocked-status/sprint-change-proposal-2026-09-06-sprint-status-key-freeze-and-blocked-status.md`
  - `planning-artifacts/sprint-change-proposal-2026-10-09.md` → `initiative-parties/sprint-change-proposal-2026-10-09/sprint-change-proposal-2026-10-09.md`
  - `planning-artifacts/sprint-change-proposal-2026-11-20.md` → `initiative-parties/sprint-change-proposal-2026-11-20/sprint-change-proposal-2026-11-20.md`
  - `planning-artifacts/sprint-change-proposal-readiness-2026-06-09.md` → `initiative-parties/sprint-change-proposal-readiness-2026-06-09/sprint-change-proposal-readiness-2026-06-09.md`

## Outside-store reference inventory

Candidate tracked files and line numbers. Some occurrences are historical, remote references, path-match settings, or refer to files that stay in place. Only live consumers of actually moved files are compatibility changes. The Method migration leaves these files unchanged.

- `.agent/skills/bmad-loop-resolve/SKILL.md` — 36
- `.agent/skills/bmad-workflow-builder/assets/sample-customize-product-brief.toml` — 27
- `.agents/skills/bmad-loop-resolve/SKILL.md` — 36
- `.agents/skills/bmad-workflow-builder/assets/sample-customize-product-brief.toml` — 27
- `.claude/skills/bmad-workflow-builder/assets/sample-customize-product-brief.toml` — 27
- `.gitattributes` — 2, 5, 6, 99, 148
- `AGENTS.md` — 153
- `README.md` — 114, 168
- `docs/accessibility.md` — 9
- `docs/architecture.md` — 17, 111, 113, 125, 214, 238, 284, 290, 301, 305, 357
- `docs/build-gate.md` — 65, 89, 90, 91, 92
- `docs/ci-legacy-reference.md` — 274, 397, 451, 493, 495, 505, 554
- `docs/ci-lifecycle-qualification.md` — 287
- `docs/development-guide.md` — 323, 331, 395, 438, 459, 495
- `docs/event-handler-patterns.md` — 421
- `docs/gdpr-key-rotation-and-shredding.md` — 31
- `docs/gdpr-processing-activity-records.md` — 82, 154
- `docs/implementation/ext-parties-1-applied-direction-2026-10-29.md` — 27, 33, 61
- `docs/implementation/ext-parties-1-feasibility-verdict-2026-10-29.md` — 15, 21, 27, 29, 33, 45, 55, 71, 83
- `docs/implementation/ext-parties-1-operational-continuation-2026-10-30.md` — 5, 15, 64, 69, 71, 82, 92, 95, 100, 102, 104, 106, 116, 121, 127, 132, 136, 146, 148, 152, 157, 161, 167, 169, 172, 177, 179, 181, 183, 188, 190, 192, 194, 200, 205, 215
- `docs/implementation/ext-parties-1-owner-prerequisite-handoff-2026-10-29.md` — 9, 12, 17, 29, 57, 67
- `docs/implementation/ext-parties-1-pragmatic-direction-2026-10-29.md` — 24, 58
- `docs/implementation/ext-parties-1-readiness-2026-11-08/README.md` — 60
- `docs/implementation/ext-parties-1-readiness-2026-11-08/evidence.json` — 44, 55, 64
- `docs/implementation/ext-parties-1-readiness-2026-11-08/validation-applied.json` — 126
- `docs/implementation/ext-parties-1-readiness-2026-11-08/validation.json` — 96
- `docs/implementation/ext-parties-1-readiness-2026-12-01.md` — 3, 36, 37, 58, 60, 67, 68
- `docs/implementation/ext-parties-1-v2-continuation-2026-11-02/README.md` — 17
- `docs/implementation/sync-release-2026-11-13/PAUSED.md` — 19
- `docs/memories-backed-party-search.md` — 364, 376, 416, 420
- `eng/verify-ext-parties-1.ps1` — 10
- `scripts/test_runtime_observation_contract.py` — 402
- `src/Hexalith.Parties.UI/Hexalith.Parties.UI.csproj` — 81
- `tests/Hexalith.Parties.Runtime.IntegrationTests/Hexalith.Parties.Runtime.IntegrationTests.csproj` — 11
- `tests/Hexalith.Parties.Tests/Hexalith.Parties.Tests.csproj` — 10
- `tests/README.md` — 148, 173, 247, 279, 586, 591, 637, 691, 709, 726, 749, 785, 840, 927, 1060, 1157, 1164, 1295, 1296, 1346, 1448, 1518
- `tests/e2e/specs/story-7-1-platform-planning-artifacts.spec.ts` — 8, 9, 10, 33, 34, 35, 36
- `tests/e2e/specs/story-7-4-projection-platform-compatibility.spec.ts` — 8, 9
- `tests/e2e/specs/story-7-8-release-readiness.spec.ts` — 8, 9, 10, 14, 21, 177


## Migration results and checklist

The [active Parties initiative](../initiative-parties/initiative-parties.md)
contains eight epic folders and 58 v7 story entries with one plan per entry.
The raw plan statuses are 55 done and three blocked. The status dashboard
groups blocked stories under its in-progress display bucket. The blocked
stories are 8.7, 8.8 and 8.9, with original owner gates carried into their
plans. The epic closure and the retrospective verdict remain separate.

| Shipped checklist item | Result |
| --- | --- |
| Source coverage | Passed. All 10,705 source files accounted for: 10,493 moved and 212 in place. Checked unchanged bytes for 10,450 captures, archives, and untouched source files. |
| Document layout and roots | Passed. Main files or routers exist under every adopted document folder. Grouped two architecture runs under `architecture/` and four legacy planning records under `planning-records/` because the installed CLI treats top-level epic-prefixed directories as ticket containers. All original folder names remain. Initiative, archive and backlog exist. |
| Dated and numbered versions | Passed. All originals accounted for; four already archived readiness reports remain in the store archive. |
| Tracker parity | Passed. `uv run _bmad/method/scripts/tickets.py --project-root "$PWD" status _bmad-output/initiative-parties` recognizes all eight epics and 58 entries. The archived sprint YAML and breakdown were hash-verified. |
| Story and plan joins | Passed. The CLI `find` loaded every story by epic and entry ID. There are no pulled epic story files; prior records were joined and archived. No loose file was relabeled as active work. |
| Types, statuses, baselines, retrospectives | Passed with two disclosed baseline omissions. All plans have valid types and preserved statuses. 56 plans carry verified baseline commits. 8.12 and 8.13 do not have a supported baseline. All eight retrospectives are directly under their epic and retain evidenced verdicts only. |
| Requirement coverage | Passed. The CLI `trace` is clean overall and for all eight epics. All nine PRD functional groups are covered with no dangling IDs. |
| Preview-spec fold | Not applicable. No lowercase pre-release spec folders or `stories.yaml` found. The three uppercase SPEC documents moved under the initiative without renumbering their capability contracts. The v7 preview migration does not match the final layout. |
| Live references | Passed with pre-existing exceptions. Checked 706 in-scope Markdown and structured references and found no new unresolved paths. The pre-existing local removal of project-context.md leaves three documented references. One pre-existing Epic 8 rubric path was repaired, and all generated source and companion references resolve. Captured receipts and old historical file lists preserve original path citations. |
| Active initiative and output store | Passed. The merged configuration resolves initiative-parties and the original repository store. |
| Module path overrides | Passed. The team design-system override points to the relocated DESIGN.md. Installer-owned v6 settings were left alone. |
| Git layout | Passed. One existing Git store and no nested ticket repository. The pure-move checkpoint preserved every one of the 9,840 moved tracked blob identities. Only approved paths entered the migration commits. |
| Backup | Passed. SHA-256 verified 123 BMad files and 10,705 output files before moving, and rechecked source coverage and backup ignore state after. The backup remains available locally and can be removed once the Administrator no longer needs it. |
| Plan and decisions | Passed. Approved scope, per-story mapping, external path inventory, backup and verification results are recorded here. |

### Compatibility validation

- All 16 tests in the three Story 7.1, 7.4 and 7.8 Playwright artifact specs
  passed after the final path changes. Their historical assertions and the
  archived tracker remained intact.
- All 30 runtime-observation Python tests and 23 Playwright configuration
  tests passed.
- `git diff --cached --check` passed. The pinned commitlint 21.2.4
  was used for every local checkpoint.
- The pre-existing edits to AGENTS.md, CLAUDE.md and the Copilot instructions,
  plus the already removed project-context.md, were not changed or committed.
  Their existing legacy workflow references remain outside this migration.
  Historical cross-repository receipts were not rewritten.

### Archived and retained files

The archived tracker, epic source and superseded recorded builds are under
[archive-v6](../initiative-parties/archive-v6/). The deferred-work ledger
was moved byte-for-byte to the initiative. The separately owned
story-automator files, standalone v6 build inputs and unclassified documents
listed below have not moved. Unclassified files are retained for their owner
to disposition; the Method migration does not claim them.

<details>
<summary>All 212 files retained at their original paths</summary>

- `_bmad-output/implementation-artifacts/bmad-build-auto-result-8-7-data-protection-extraction.md`
- `_bmad-output/implementation-artifacts/bmad-build-auto-result-epic8-independent-reviews-20260908-142105.md`
- `_bmad-output/implementation-artifacts/bmad-build-auto-result-epic8-independent-reviews.md`
- `_bmad-output/implementation-artifacts/bmad-build-auto-result-identifier-consent-hardening.md`
- `_bmad-output/implementation-artifacts/dw-182-i16-approval-comparison-2026-11-02.md`
- `_bmad-output/implementation-artifacts/ext-parties-1-http-and-source-qualification-2026-10-07.md`
- `_bmad-output/implementation-artifacts/ext-parties-1-implementation-notes.md`
- `_bmad-output/implementation-artifacts/ext-parties-1-owner-prerequisites-2026-10-06.md`
- `_bmad-output/implementation-artifacts/ext-parties-1-query-deadline-2026-10-07.md`
- `_bmad-output/implementation-artifacts/ext-parties-1-replay-and-lifecycle-2026-10-07.md`
- `_bmad-output/implementation-artifacts/ext-parties-1-retention-application-2026-10-06.md`
- `_bmad-output/implementation-artifacts/spec-align-assistant-commit-message-generation.md`
- `_bmad-output/implementation-artifacts/spec-align-parties-ci-cd-with-eventstore-tenants.md`
- `_bmad-output/implementation-artifacts/spec-catalog-selector-source-build.md`
- `_bmad-output/implementation-artifacts/spec-ci-cold-app-channel-readiness.md`
- `_bmad-output/implementation-artifacts/spec-ci-published-dependency-solution.md`
- `_bmad-output/implementation-artifacts/spec-ci-shard-failure-aggregation.md`
- `_bmad-output/implementation-artifacts/spec-ci-sidecar-endpoint-and-worker-exit.md`
- `_bmad-output/implementation-artifacts/spec-default-apphost-startup-after-b9c19657.md`
- `_bmad-output/implementation-artifacts/spec-disposable-verification-workspaces.md`
- `_bmad-output/implementation-artifacts/spec-dw-119-consent-validation.md`
- `_bmad-output/implementation-artifacts/spec-dw-120-channel-id-collisions.md`
- `_bmad-output/implementation-artifacts/spec-dw-121-consumer-consent-validation.md`
- `_bmad-output/implementation-artifacts/spec-dw-122-production-validation.md`
- `_bmad-output/implementation-artifacts/spec-dw-123-bounded-not-found-diagnostics.md`
- `_bmad-output/implementation-artifacts/spec-dw-127-ineligible-identity-round-trip.md`
- `_bmad-output/implementation-artifacts/spec-dw-128-binding-command-acknowledgments.md`
- `_bmad-output/implementation-artifacts/spec-dw-129-identity-history-snapshot-protection.md`
- `_bmad-output/implementation-artifacts/spec-dw-163-coordinated-unresolved-projection.md`
- `_bmad-output/implementation-artifacts/spec-dw-166-versioned-memories-cleanup.md`
- `_bmad-output/implementation-artifacts/spec-dw-168-100-58-99-98-verification.md`
- `_bmad-output/implementation-artifacts/spec-dw-171-bounded-cache-read-tracking.md`
- `_bmad-output/implementation-artifacts/spec-dw-172-cross-instance-cache-erasure.md`
- `_bmad-output/implementation-artifacts/spec-dw-173-erasure-search-notification-fence.md`
- `_bmad-output/implementation-artifacts/spec-dw-182-i16-committed-selection-reconciliation.md`
- `_bmad-output/implementation-artifacts/spec-dw-19-hoist-search-candidates.md`
- `_bmad-output/implementation-artifacts/spec-dw-194-destroyed-key-marker-fault.md`
- `_bmad-output/implementation-artifacts/spec-dw-195-command-enum-compatibility.md`
- `_bmad-output/implementation-artifacts/spec-dw-20-normalize-relevance-coverage.md`
- `_bmad-output/implementation-artifacts/spec-dw-24-bounded-missing-case-warning.md`
- `_bmad-output/implementation-artifacts/spec-dw-25-index-projection-version.md`
- `_bmad-output/implementation-artifacts/spec-dw-26-stable-processing-categories.md`
- `_bmad-output/implementation-artifacts/spec-dw-27-invalid-page-failure.md`
- `_bmad-output/implementation-artifacts/spec-dw-27-invalid-page-sizes-versus-cursors.md`
- `_bmad-output/implementation-artifacts/spec-dw-27-prerequisite-observations.md`
- `_bmad-output/implementation-artifacts/spec-dw-35-redacted-checkpoints.md`
- `_bmad-output/implementation-artifacts/spec-dw-36-canonical-search-notification.md`
- `_bmad-output/implementation-artifacts/spec-dw-37-blocked-memories-cleanup.md`
- `_bmad-output/implementation-artifacts/spec-dw-46-generated-projection-fold-logging.md`
- `_bmad-output/implementation-artifacts/spec-dw-47-stable-fold-logger-categories.md`
- `_bmad-output/implementation-artifacts/spec-dw-48-bounded-rebuild-diagnostics.md`
- `_bmad-output/implementation-artifacts/spec-dw-49-converter-failures.md`
- `_bmad-output/implementation-artifacts/spec-dw-50-58-82-100-168-continuity-and-verification.md`
- `_bmad-output/implementation-artifacts/spec-dw-50-58-82-100-168-recovery-evidence.md`
- `_bmad-output/implementation-artifacts/spec-dw-58-97-99-100-168-hardening.md`
- `_bmad-output/implementation-artifacts/spec-dw-59-preserve-colliding-memory-mappings.md`
- `_bmad-output/implementation-artifacts/spec-dw-60-bounded-detail-query-identifiers.md`
- `_bmad-output/implementation-artifacts/spec-dw-62-erasure-cleanup-clock.md`
- `_bmad-output/implementation-artifacts/spec-dw-63-concurrent-memories-cleanup.md`
- `_bmad-output/implementation-artifacts/spec-dw-64-cancelled-cleanup-progress.md`
- `_bmad-output/implementation-artifacts/spec-dw-65-cancelled-indexing-compensation.md`
- `_bmad-output/implementation-artifacts/spec-dw-67-central-consumer-support-versions.md`
- `_bmad-output/implementation-artifacts/spec-dw-69-consumer-nuget-source-isolation.md`
- `_bmad-output/implementation-artifacts/spec-dw-70-case-insensitive-forbidden-packages.md`
- `_bmad-output/implementation-artifacts/spec-dw-71-immutable-ci-workflows.md`
- `_bmad-output/implementation-artifacts/spec-dw-72-production-publish-environments.md`
- `_bmad-output/implementation-artifacts/spec-dw-73-publish-oidc-secret.md`
- `_bmad-output/implementation-artifacts/spec-dw-74-duplicate-bmad-identifiers.md`
- `_bmad-output/implementation-artifacts/spec-dw-75-deleted-historical-release-tags.md`
- `_bmad-output/implementation-artifacts/spec-dw-76-required-accessibility-ci.md`
- `_bmad-output/implementation-artifacts/spec-dw-77-all-sidecar-mtls.md`
- `_bmad-output/implementation-artifacts/spec-dw-78-erasure-timestamp.md`
- `_bmad-output/implementation-artifacts/spec-dw-79-parallel-rebuild-reads.md`
- `_bmad-output/implementation-artifacts/spec-dw-85-disabled-indexing-cleanup-health.md`
- `_bmad-output/implementation-artifacts/spec-dw-86-erasure-certificate-validation.md`
- `_bmad-output/implementation-artifacts/spec-dw-87-null-index-dictionaries.md`
- `_bmad-output/implementation-artifacts/spec-dw-88-bounded-search-inputs.md`
- `_bmad-output/implementation-artifacts/spec-dw-90-bounded-test-processes.md`
- `_bmad-output/implementation-artifacts/spec-dw-91-forward-skip-links.md`
- `_bmad-output/implementation-artifacts/spec-dw-97-g5-prerequisite-recheck.md`
- `_bmad-output/implementation-artifacts/spec-epic-8-followup-review.md`
- `_bmad-output/implementation-artifacts/spec-ext-parties-1-branch-b-authoritative-identity.md`
- `_bmad-output/implementation-artifacts/spec-ext-parties-1-contract-amendment.md`
- `_bmad-output/implementation-artifacts/spec-ext-parties-1-custody-prerequisite-hardening.md`
- `_bmad-output/implementation-artifacts/spec-ext-parties-1-live-qualification.md`
- `_bmad-output/implementation-artifacts/spec-ext-parties-1-owner-delivery.md`
- `_bmad-output/implementation-artifacts/spec-five-accessibility-proof-deferred-items.md`
- `_bmad-output/implementation-artifacts/spec-five-admin-deferred-items.md`
- `_bmad-output/implementation-artifacts/spec-five-admission-interactivity-and-process-containment-deferred-items.md`
- `_bmad-output/implementation-artifacts/spec-five-backfill-and-released-memories-deferrals.md`
- `_bmad-output/implementation-artifacts/spec-five-browser-deferred-items.md`
- `_bmad-output/implementation-artifacts/spec-five-build-and-governance-deferred-items.md`
- `_bmad-output/implementation-artifacts/spec-five-causal-reconciliation-deferred-items.md`
- `_bmad-output/implementation-artifacts/spec-five-ci-entrypoint-deferrals.md`
- `_bmad-output/implementation-artifacts/spec-five-cleanup-readiness-and-processing-paging-deferred-items.md`
- `_bmad-output/implementation-artifacts/spec-five-closure-guidance-deferred-items.md`
- `_bmad-output/implementation-artifacts/spec-five-current-package-capability-deferrals.md`
- `_bmad-output/implementation-artifacts/spec-five-data-lifecycle-qualification-deferred-items.md`
- `_bmad-output/implementation-artifacts/spec-five-deferred-authority-and-recovery-fixes.md`
- `_bmad-output/implementation-artifacts/spec-five-deferred-recovery-boundaries.md`
- `_bmad-output/implementation-artifacts/spec-five-deferred-recovery-evidence-followups.md`
- `_bmad-output/implementation-artifacts/spec-five-deferred-recovery-followthrough.md`
- `_bmad-output/implementation-artifacts/spec-five-deferred-recovery-integrity-checks.md`
- `_bmad-output/implementation-artifacts/spec-five-evidence-and-process-safety-deferred-items.md`
- `_bmad-output/implementation-artifacts/spec-five-frontcomposer-ui-deferred-items.md`
- `_bmad-output/implementation-artifacts/spec-five-harness-and-identity-deferred-items.md`
- `_bmad-output/implementation-artifacts/spec-five-identity-callback-deferred-items.md`
- `_bmad-output/implementation-artifacts/spec-five-identity-routing-deferred-items.md`
- `_bmad-output/implementation-artifacts/spec-five-integration-evidence-deferred-items.md`
- `_bmad-output/implementation-artifacts/spec-five-interactivity-gates-dcp-stop-timing-and-lifecycle-admission-deferred-items.md`
- `_bmad-output/implementation-artifacts/spec-five-interrupted-runtime-and-browser-deferrals.md`
- `_bmad-output/implementation-artifacts/spec-five-legacy-recovery-and-evidence-deferred-items.md`
- `_bmad-output/implementation-artifacts/spec-five-lifecycle-and-qualification-deferred-items.md`
- `_bmad-output/implementation-artifacts/spec-five-membership-and-admission-deferrals.md`
- `_bmad-output/implementation-artifacts/spec-five-memories-inventory-and-publication-deferred-items.md`
- `_bmad-output/implementation-artifacts/spec-five-memories-proof-and-process-observation-deferred-items.md`
- `_bmad-output/implementation-artifacts/spec-five-memories-recovery-deferred-items.md`
- `_bmad-output/implementation-artifacts/spec-five-nl-retry-safety-deferred-items.md`
- `_bmad-output/implementation-artifacts/spec-five-ordinary-topology-admin-actions-and-state-checks-deferred-items.md`
- `_bmad-output/implementation-artifacts/spec-five-owner-config-and-recovery-deferred-items.md`
- `_bmad-output/implementation-artifacts/spec-five-package-validation-deferred-items.md`
- `_bmad-output/implementation-artifacts/spec-five-paging-readiness-and-evidence-reader-deferred-items.md`
- `_bmad-output/implementation-artifacts/spec-five-preflight-and-migration-qualification-deferred-items.md`
- `_bmad-output/implementation-artifacts/spec-five-process-erasure-boundary-deferrals.md`
- `_bmad-output/implementation-artifacts/spec-five-processing-and-memories-erasure-deferred-items.md`
- `_bmad-output/implementation-artifacts/spec-five-producer-restart-deferred-items.md`
- `_bmad-output/implementation-artifacts/spec-five-projection-migration-deferred-items.md`
- `_bmad-output/implementation-artifacts/spec-five-publish-and-process-safety-deferred-items.md`
- `_bmad-output/implementation-artifacts/spec-five-published-frontcomposer-adoption-deferred-items.md`
- `_bmad-output/implementation-artifacts/spec-five-published-sdk-and-runtime-closure-deferred-items.md`
- `_bmad-output/implementation-artifacts/spec-five-publisher-catalog-and-history-authority-deferred-items.md`
- `_bmad-output/implementation-artifacts/spec-five-query-release-deferred-items.md`
- `_bmad-output/implementation-artifacts/spec-five-reconciliation-and-migration-deferred-items.md`
- `_bmad-output/implementation-artifacts/spec-five-recovery-and-ui-conformance-deferred-items.md`
- `_bmad-output/implementation-artifacts/spec-five-recovery-integration-deferred-items.md`
- `_bmad-output/implementation-artifacts/spec-five-release-proof-deferred-items.md`
- `_bmad-output/implementation-artifacts/spec-five-released-catalog-deferrals.md`
- `_bmad-output/implementation-artifacts/spec-five-review-runtime-convergence-deferred-items.md`
- `_bmad-output/implementation-artifacts/spec-five-runner-interruption-deferred-items.md`
- `_bmad-output/implementation-artifacts/spec-five-runtime-build-verification-deferrals.md`
- `_bmad-output/implementation-artifacts/spec-five-runtime-config-deferred-items.md`
- `_bmad-output/implementation-artifacts/spec-five-runtime-isolation-and-form-authorization-deferred-items.md`
- `_bmad-output/implementation-artifacts/spec-five-runtime-release-deferred-items.md`
- `_bmad-output/implementation-artifacts/spec-five-sdk-runtime-deferred-items.md`
- `_bmad-output/implementation-artifacts/spec-five-snapshot-history-and-publish-deferrals.md`
- `_bmad-output/implementation-artifacts/spec-five-subscription-and-package-adoption-deferred-items.md`
- `_bmad-output/implementation-artifacts/spec-five-test-harness-deferred-items.md`
- `_bmad-output/implementation-artifacts/spec-five-validation-boundary-deferred-items.md`
- `_bmad-output/implementation-artifacts/spec-five-verification-maintenance-deferred-items.md`
- `_bmad-output/implementation-artifacts/spec-fix-ci-and-publish-release.md`
- `_bmad-output/implementation-artifacts/spec-fix-memories-npm-vulnerabilities.md`
- `_bmad-output/implementation-artifacts/spec-fix-ui-container-globalization.md`
- `_bmad-output/implementation-artifacts/spec-gh-29455885335-fix-ci-queryrequest.md`
- `_bmad-output/implementation-artifacts/spec-gh-29457973512-fix-package-version-expansion.md`
- `_bmad-output/implementation-artifacts/spec-gh-29467970597-fix-invalid-builds-package-version.md`
- `_bmad-output/implementation-artifacts/spec-gh-30703092444-fix-ci-prerequisite-matrix.md`
- `_bmad-output/implementation-artifacts/spec-gh-30708560778-fix-ci-failures.md`
- `_bmad-output/implementation-artifacts/spec-gh-38399980224-fix-ci-and-publish-release.md`
- `_bmad-output/implementation-artifacts/spec-gh-86088119701-fix-ci-restore.md`
- `_bmad-output/implementation-artifacts/spec-gh-87517913711-fix-ci-commons-http-release-output.md`
- `_bmad-output/implementation-artifacts/spec-hxw006-admin-ui-source-mapping.md`
- `_bmad-output/implementation-artifacts/spec-mcpcli-producer-contract-gate.md`
- `_bmad-output/implementation-artifacts/spec-native-ui-catalog-boundary-2026-11-13.md`
- `_bmad-output/implementation-artifacts/spec-nuget-trusted-publishing.md`
- `_bmad-output/implementation-artifacts/spec-package-gateway-topology-compatibility.md`
- `_bmad-output/implementation-artifacts/spec-platform-api-auth-2026-11-13.md`
- `_bmad-output/implementation-artifacts/spec-platform-builds521-2026-11-13.md`
- `_bmad-output/implementation-artifacts/spec-platform-consumer-catalog-2026-11-13.md`
- `_bmad-output/implementation-artifacts/spec-published-catalog-sdk-adoption.md`
- `_bmad-output/implementation-artifacts/spec-qualify-eventstore-4.0.4-for-mcpcli.md`
- `_bmad-output/implementation-artifacts/spec-read-model-and-memories-recovery-qualification.md`
- `_bmad-output/implementation-artifacts/spec-repeat-backfill-and-memories-deferrals.md`
- `_bmad-output/implementation-artifacts/spec-reproduce-five-released-catalog-deferrals.md`
- `_bmad-output/implementation-artifacts/spec-resolve-eventstore-package-api-mismatch.md`
- `_bmad-output/implementation-artifacts/spec-run-all-tests-and-fix-issues-2.md`
- `_bmad-output/implementation-artifacts/spec-run-all-tests-and-fix-issues.md`
- `_bmad-output/implementation-artifacts/spec-safe-consent-identifiers.md`
- `_bmad-output/implementation-artifacts/spec-same-channel-consent-renewal.md`
- `_bmad-output/implementation-artifacts/spec-scp-2026-08-04-story-8-6-g5-receipt-recovery.md`
- `_bmad-output/implementation-artifacts/spec-set-commitlint-line-length-to-200.md`
- `_bmad-output/implementation-artifacts/spec-six-fitness-failures.md`
- `_bmad-output/implementation-artifacts/spec-sync-dependencies-and-publish-release-2026-11-01.md`
- `_bmad-output/implementation-artifacts/spec-sync-dependencies-and-publish-verified-release.md`
- `_bmad-output/implementation-artifacts/spec-sync-latest-toolchain-release-2026-11-11.md`
- `_bmad-output/implementation-artifacts/spec-sync-release-2026-11-13.md`
- `_bmad-output/implementation-artifacts/spec-sync-upgrade-and-release-2026-11-05.md`
- `_bmad-output/implementation-artifacts/spec-sync-upgrade-and-release-2026-11-06.md`
- `_bmad-output/implementation-artifacts/spec-ten-deferred-recovery-and-runtime-checks.md`
- `_bmad-output/implementation-artifacts/spec-test-memories-transition-state.md`
- `_bmad-output/implementation-artifacts/spec-unblock-eventstore-api-publication.md`
- `_bmad-output/implementation-artifacts/spec-update-all-packages-and-submodules.md`
- `_bmad-output/implementation-artifacts/spec-update-all-packages-dotnet-10-0-401-and-submodules.md`
- `_bmad-output/implementation-artifacts/spec-update-latest-hexalith-packages.md`
- `_bmad-output/implementation-artifacts/spec-use-eventstore-version-3-90-0.md`
- `_bmad-output/implementation-artifacts/spec-verify-five-deferred-behaviors.md`
- `_bmad-output/implementation-artifacts/tech-debt-register.md`
- `_bmad-output/implementation-artifacts/test-summary.md`
- `_bmad-output/story-automator/agents/agents-orchestration-1-20260609-205725.md`
- `_bmad-output/story-automator/agents/agents-orchestration-6-20260629-064725.md`
- `_bmad-output/story-automator/complexity-orchestration-1-20260609-205725.json`
- `_bmad-output/story-automator/complexity-orchestration-6-20260629-064725.json`
- `_bmad-output/story-automator/init-log-20260609-204843.md`
- `_bmad-output/story-automator/init-log-20260628-124927.md`
- `_bmad-output/story-automator/init-log-20260629T054028Z.md`
- `_bmad-output/story-automator/learnings.md`
- `_bmad-output/story-automator/orchestration-1-20260609-205725.md`
- `_bmad-output/story-automator/orchestration-6-20260629-064725.md`
- `_bmad-output/story-automator/policy-snapshots/20260609-205617-17192e12.json`
- `_bmad-output/story-automator/policy-snapshots/20260609-205725-17192e12.json`
- `_bmad-output/story-automator/policy-snapshots/20260629-064725-76c325e9.json`
- `_bmad-output/story-automator/preflight-1-20260609-205157.md`
- `_bmad-output/story-automator/preflight-6-20260629T064130Z.md`

</details>

Next: Sofia (bmad-agent-po) operates the v7 tree. Build from the next ready
entry with bmad-build when there is one. A blocked status is not a request to
bypass its owner gates.

## Follow-up for pre-release specs (completed, 2026-12-04)

Approved by the Administrator on 2026-12-04. This addendum does not change the completed migration or its
prior decisions. The new backup `.v6-v7-migration-backup-20261204-2323/` was
verified against the working tree by matching paths, SHA-256 file hashes and
symlink targets for `_bmad/` (118 files or symlinks) and `_bmad-output/`
(10,728 files or symlinks). It is locally ignored and must not be staged.

### Detection and rehearsal

Method 7.2.0 is installed. `initiative-parties` is active in the existing
repo store. The ticket CLI reports eight epics and 58 stories (55 done, three
blocked). No v7 preview tickets sit beside their `tickets/` folders. The
full v6-to-v7 move therefore does not apply. Three live folders do match the
6.13 pre-release spec shape: each has a same-named Markdown file and a
`.memlog.md`. They are the three previously adopted initiative documents.

The shipped `migrate_v6.py --fold-specs` helper ran against a disposable copy
and folded zero specs. It reported three conflicts: the siblings reuse `CAP-*`
IDs and the Epic 8 architecture cites `CAP-1`. Applying one global map would
conflate different requirements. Both EXT-PARTIES-1 bundles also record
separate evidence and approval scopes; the amendment bundle contains pinned
file hashes and has direct inbound links from the owner handoff and operational
readiness notes in `docs/implementation/`.

### Approved scope

| Source under `initiative-parties/` | Treatment |
| --- | --- |
| `spec-epic-8-domain-focus/` | Fold the six capability statements into Epic 8, `tickets/epic-domain-focus-refactoring-and-platform-extraction-class-c/`, as R14–R19, with each original ID in parentheses and a crosswalk to existing story/deferral evidence. Keep the existing R1–R13 and status unchanged. Preserve constraints, non-goals, assumptions, decision questions, success signals and owner gates. Append the source memory to the epic memory and record the fold. Move the original spec and memory to `archive-v6/spec-epic-8-domain-focus/` unchanged. |
| `spec-ext-parties-1-continuation/` | Leave intact at its current path as the separate evidence-only continuation. Preserve its blocked implementation state, all pinned inputs and existing links. |
| `spec-ext-parties-1-contract-amendment/` | Leave intact at its current path as the separate proposal and text-approval packet. Preserve approval-only scope, blocked implementation state, exact bytes and existing links. |

Use a scoped fold and review the resulting diff in a disposable copy first.
Rewrite live internal Epic 8 links to the epic or original archive as appropriate.
Rebase live relative links and keep historical evidence unchanged. Rewrite an
Epic 8 capability citation only when its scope is unambiguous. Do not edit
references outside the store. No tracked references to the Epic 8 source path
were found in `docs/`, `scripts/`, `tests/` or `README.md`. Keep the current repo
store and configuration. Do not add tickets, reopen the epic, change the
three blocked stories, edit product code, commit or push.

### Verification after approval

- Compare tracker status and story/plan joins to the baseline. Verify existing
  requirement references, the six new requirement mappings and the epic status.
- Verify original Epic 8 files are byte-identical in the archive and that the
  live Epic 8 spec folder is gone. Check the folded notes, memory and owner gates.
- Verify new and updated live paths, with pre-existing historical exceptions
  reported separately. Confirm the EXT-PARTIES-1 bundles and their inbound paths
  are unchanged. Record the two retained live spec folders as explicit exceptions
  to the shipped all-folded checklist item.
- Verify the working-tree diff stays in scope and the backup remains ignored.

### Verification results

- Ticket CLI status and all 58 plan joins match the baseline: eight epics, 55
  done plans and three blocked plans (8.7–8.9). Epic 8 remains done and its
  retrospective is unchanged.
- Requirement trace is clean for Epic 8 and for the initiative. R14–R18 link to
  the existing 8.10 and 8.6–8.9 stories and their evidence without changing
  status or acceptance. R19 is recorded as externally owned rather than assigned
  to a Parties ticket.
- The [archived Epic 8 source](../initiative-parties/archive-v6/spec-epic-8-domain-focus/spec-epic-8-domain-focus.md) and its
  memory are byte-identical to their originals. The live epic retains all six
  requirements, constraints, non-goals, decisions and open questions.
  The source folder no longer exists in the live initiative.
- Verified 27 distinct targets for new and changed live links, including
  anchors. Left the 9 dated review files with working-copy links at
  the former spec path byte-identical. Their old local links no longer resolve
  as written. Consult the archive link above for their original target.
  Relative links inside the verbatim archived source describe its original location.
- Both EXT-PARTIES-1 bundles match the backup byte for byte and still occupy
  their original paths. They are the approved exceptions to the all-folded
  checklist item. No changes were made to the tool installation or app code.
