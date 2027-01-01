# Deferred Work

### DW-1: Follow-up review still recommended for 8-2-identifier-correctness-and-zero-risk-hygiene after the review budget was exhausted

status: done 2026-10-22
origin: review-budget-followup
source_spec: `spec-8-2-identifier-correctness-and-zero-risk-hygiene.md`
severity: low
archived: 2026-10-25

### DW-2: Follow-up review still recommended for 8-3-platform-api-prerequisites after the review budget was exhausted

status: done 2026-10-22
origin: review-budget-followup
source_spec: `spec-8-3-platform-api-prerequisites.md`
severity: low
archived: 2026-10-25

### DW-3: Add a fail-continuing lane runner

status: done 2026-09-07
origin: migrated from legacy ledger (flat source_spec "_bmad-output/implementation-artifacts/spec-8-1-baseline-and-release-blocker-stabilization.md"), 2026-09-06
source_spec: `_bmad-output/implementation-artifacts/spec-8-1-baseline-and-release-blocker-stabilization.md`
archived: 2026-10-13

### DW-4: Add inspectable local test output and property forwarding

status: done 2026-09-06
origin: migrated from legacy ledger (flat source_spec "_bmad-output/implementation-artifacts/spec-8-1-baseline-and-release-blocker-stabilization.md"), 2026-09-06
source_spec: `_bmad-output/implementation-artifacts/spec-8-1-baseline-and-release-blocker-stabilization.md`
archived: 2026-10-13

### DW-5: Define a safe consent and channel identifier contract

status: done 2026-09-07
resolution: resolved by sweep bundle dw-safe-consent-identifiers
resolution-undo: 7adbf51424c125b77bca8b3b97165cbe979cd88a46e456ab347a6b829727a629 2026-09-07 7374617475733a206f70656e
origin: migrated from legacy ledger (flat source_spec "_bmad-output/implementation-artifacts/spec-8-2-identifier-correctness-and-zero-risk-hygiene.md"), 2026-09-06
source_spec: `_bmad-output/implementation-artifacts/spec-8-2-identifier-correctness-and-zero-risk-hygiene.md`
archived: 2026-10-13

### DW-6: Correct and validate the advanced Hexalith.Builds checkout

status: done 2026-09-06
origin: migrated from legacy ledger (flat source_spec "_bmad-output/implementation-artifacts/spec-gh-87517913711-fix-ci-commons-http-release-output.md"), 2026-09-06
source_spec: `_bmad-output/implementation-artifacts/spec-gh-87517913711-fix-ci-commons-http-release-output.md`
archived: 2026-10-13

### DW-7: Test persisted LRU eviction after restore

status: done 2026-09-07
origin: migrated from legacy ledger (flat source_spec "_bmad-output/implementation-artifacts/spec-gh-87517913711-fix-ci-commons-http-release-output.md"), 2026-09-06
source_spec: `_bmad-output/implementation-artifacts/spec-gh-87517913711-fix-ci-commons-http-release-output.md`
archived: 2026-10-13

### DW-8: Test intermediate Memories state migration

status: done 2026-09-07
origin: migrated from legacy ledger (flat source_spec "_bmad-output/implementation-artifacts/spec-gh-87517913711-fix-ci-commons-http-release-output.md"), 2026-09-06
source_spec: `_bmad-output/implementation-artifacts/spec-gh-87517913711-fix-ci-commons-http-release-output.md`
archived: 2026-10-13

### DW-9: Deliver granular EventStore.Client registration and coexistence proof

status: done 2026-09-07
origin: migrated from legacy ledger (flat source_spec "none"), 2026-09-06
source_spec: none
archived: 2026-10-13

### DW-10: Deliver integrated AppHost topology parity proof

status: done 2026-09-08
origin: migrated from legacy ledger (flat source_spec "none"), 2026-09-06
source_spec: none
archived: 2026-10-13

### DW-11: Deliver the external runtime deployment handoff

origin: migrated from legacy ledger (flat source_spec "none"), 2026-09-06
location: external platform-operations owner repository
source_spec: none
reason: This independently governed operational handoff was split from the G8 owner-proof action because it requires platform-owner coordination after local run and publish parity are established. Also recorded in "Story 8.10 accepted Epic 8 closure deferrals — 2026-08-18": deferral_id: `external-runtime-deployment` authored_by_spec: `_bmad-output/implementation-artifacts/spec-8-10-final-readiness-documentation-and-retirement-gate.md` owner: `External platform-operations and deployment owners` exit_proof: `Consume immutable Parties image tags and provide environment-specific DAPR components, subscriptions, resiliency, deny-default access control, ingress, secrets, registry credentials, signing/scanning, and promotion evidence in the owner repository; prove rollback to the prior immutable image set.` rollback: `This repository keeps workload source, CI, immutable image publication, and the local Parties AppHost migration rollback topology. Runtime rollback remains an external orchestrator operation that redeploys the prior immutable image set and platform configuration.` evidence: `docs/deployment-guide.md and the Epic 8 architecture spine assign runtime deployment outside this repository; Story 8.13 retired the historical in-repo deploy assets, which must not be restored.`
status: open

### DW-12: Enforce multi-audience JWT validation at runtime

status: done 2026-09-07
origin: migrated from legacy ledger (flat source_spec "_bmad-output/implementation-artifacts/spec-8-8-eventstore-aspire-audience-aware-jwt-parity.md"), 2026-09-06
source_spec: `_bmad-output/implementation-artifacts/spec-8-8-eventstore-aspire-audience-aware-jwt-parity.md`
archived: 2026-10-13

### DW-13: Harden EventStore AppHost publish and credential scanning

status: done 2026-10-22
origin: migrated from legacy ledger (flat source_spec "_bmad-output/implementation-artifacts/spec-8-8-eventstore-aspire-audience-aware-jwt-parity.md"), 2026-09-06
source_spec: `_bmad-output/implementation-artifacts/spec-8-8-eventstore-aspire-audience-aware-jwt-parity.md`
archived: 2026-10-25

### DW-14: Validate G8-A delivery receipt integrity

status: done 2026-10-21
origin: migrated from legacy ledger (flat source_spec "_bmad-output/implementation-artifacts/spec-8-8-eventstore-aspire-audience-aware-jwt-parity.md"), 2026-09-06
source_spec: `_bmad-output/implementation-artifacts/spec-8-8-eventstore-aspire-audience-aware-jwt-parity.md`
archived: 2026-10-25

### DW-15: Bind the operational-index ACL route, verb, policy, and action

status: done 2026-09-06
origin: migrated from legacy ledger (flat source_spec "_bmad-output/implementation-artifacts/spec-align-assistant-commit-message-generation.md"), 2026-09-06
source_spec: `_bmad-output/implementation-artifacts/spec-align-assistant-commit-message-generation.md`
archived: 2026-10-13

### DW-16: Reconcile BMAD branching guidance with default-main policy

status: done 2026-10-21
origin: migrated from legacy ledger (flat source_spec "_bmad-output/implementation-artifacts/spec-align-assistant-commit-message-generation.md"), 2026-09-06
source_spec: `_bmad-output/implementation-artifacts/spec-align-assistant-commit-message-generation.md`
archived: 2026-10-25

### DW-17: Pin the Node and npm runtime in release workflows

status: done 2026-10-22
origin: migrated from legacy ledger (flat source_spec "/home/administrator/projects/hexalith/parties/_bmad-output/implementation-artifacts/spec-fix-memories-npm-vulnerabilities.md"), 2026-09-06
source_spec: `/home/administrator/projects/hexalith/parties/_bmad-output/implementation-artifacts/spec-fix-memories-npm-vulnerabilities.md`
archived: 2026-10-25

### DW-18: Fail semantic-release closed to the local binary

status: done 2026-09-07
origin: migrated from legacy ledger (flat source_spec "/home/administrator/projects/hexalith/parties/_bmad-output/implementation-artifacts/spec-fix-memories-npm-vulnerabilities.md"), 2026-09-06
source_spec: `/home/administrator/projects/hexalith/parties/_bmad-output/implementation-artifacts/spec-fix-memories-npm-vulnerabilities.md`
archived: 2026-10-13

### DW-19: Hoist multi-token search candidate normalization

status: done 2026-10-17
origin: migrated from legacy ledger (flat source_spec "_bmad-output/implementation-artifacts/spec-gh-30708560778-fix-ci-failures.md"), 2026-09-06
source_spec: `_bmad-output/implementation-artifacts/spec-gh-30708560778-fix-ci-failures.md`
archived: 2026-10-21

### DW-20: Normalize full-phrase multi-token relevance coverage

status: done 2026-10-17
origin: migrated from legacy ledger (flat source_spec "_bmad-output/implementation-artifacts/spec-gh-30708560778-fix-ci-failures.md"), 2026-09-06
source_spec: `_bmad-output/implementation-artifacts/spec-gh-30708560778-fix-ci-failures.md`
archived: 2026-10-21

### DW-21: Make Party SDK erasure writes atomic

status: done 2026-09-06
origin: migrated from legacy ledger ("Deferred from: code review of 8-6-projection-and-query-sdk-migration.md (2026-08-03)"), 2026-09-06
archived: 2026-10-13

### DW-22: Define idempotent ErasedAt semantics for retries

status: done 2026-09-06
origin: migrated from legacy ledger ("Deferred from: code review of 8-6-projection-and-query-sdk-migration.md (2026-08-03)"), 2026-09-06
archived: 2026-10-13

### DW-23: Define erasure freshness metadata semantics

status: done 2026-09-06
origin: migrated from legacy ledger ("Deferred from: code review of 8-6-projection-and-query-sdk-migration.md (2026-08-03)"), 2026-09-06
archived: 2026-10-13

### DW-24: Bound missing-CaseId warning deduplication

status: done 2026-10-17
origin: migrated from legacy ledger ("Deferred from: code review of 8-6-projection-and-query-sdk-migration.md (2026-08-03 Group 2)"), 2026-09-06
archived: 2026-10-21

### DW-25: Document Party index ProjectionVersion semantics

status: done 2026-10-18
origin: migrated from legacy ledger ("Deferred from: code review of 8-6-projection-and-query-sdk-migration.md (2026-08-03 Group 2)"), 2026-09-06
archived: 2026-10-21

### DW-26: Define stable Article 30 operation categories

status: done 2026-10-17
origin: migrated from legacy ledger ("Deferred from: code review of 8-6-projection-and-query-sdk-migration.md (2026-08-03 Group 2)"), 2026-09-06
archived: 2026-10-21

### DW-27: Report invalid PageSize separately from InvalidCursor

status: done 2026-10-22
origin: migrated from legacy ledger ("Deferred from: code review of 8-6-projection-and-query-sdk-migration.md (2026-08-03 Group 3)"), 2026-09-06
archived: 2026-10-25

### DW-28: Harden query compatibility shim lifecycle and state handling

status: done 2026-09-06
origin: migrated from legacy ledger ("Deferred from: code review of 8-6-projection-and-query-sdk-migration.md (2026-08-03 Group 3)"), 2026-09-06
archived: 2026-10-13

### DW-29: Preserve the cursor codec failure reason

status: done 2026-08-03
origin: migrated from legacy ledger ("Deferred from: code review of 8-6-projection-and-query-sdk-migration.md (2026-08-03 Group 3)"), 2026-09-06
archived: 2026-10-13

### DW-30: Add authenticated projected-query end-to-end proof

status: done 2026-10-22
origin: migrated from legacy ledger ("Deferred from: code review of 8-6-projection-and-query-sdk-migration.md (2026-08-03 Group 4)"), 2026-09-06
archived: 2026-10-25

### DW-31: Add runtime DAPR ACL enforcement proof

status: done 2026-10-22
origin: migrated from legacy ledger ("Deferred from: code review of 8-6-projection-and-query-sdk-migration.md (2026-08-03 Group 4)"), 2026-09-06
archived: 2026-10-25

### DW-32: Clean up query shim and configuration naming

status: done 2026-10-21
origin: migrated from legacy ledger ("Deferred from: code review of 8-6-projection-and-query-sdk-migration.md (2026-08-03 Group 4)"), 2026-09-06
archived: 2026-10-25

### DW-33: Clean up Group 5 DI, health, naming, and status-key polish

status: done 2026-10-21
origin: migrated from legacy ledger ("Deferred from: code review of 8-6-projection-and-query-sdk-migration.md (2026-08-03 Group 5)"), 2026-09-06
archived: 2026-10-25

### DW-34: Strengthen cursor, payload, and hosted-service test fidelity

status: done 2026-10-21
origin: migrated from legacy ledger ("Deferred from: code review of 8-6-projection-and-query-sdk-migration.md (2026-08-03 Group 5)"), 2026-09-06
archived: 2026-10-25

### DW-35: Define whole-payload json-redacted event handling

status: done 2026-10-18
origin: migrated from legacy ledger ("Deferred from: code review of 8-6-projection-and-query-sdk-migration.md (2026-08-04)"), 2026-09-06
source_spec: `_bmad-output/implementation-artifacts/8-6-projection-and-query-sdk-migration.md`
archived: 2026-10-21

### DW-36: Align reconciliation LastIndexedEvent with the canonical fold

status: done 2026-10-18
origin: migrated from legacy ledger ("Deferred from: code review of 8-6-projection-and-query-sdk-migration.md (2026-08-04, fresh full-diff pass)"), 2026-09-06
archived: 2026-10-21

### DW-37: Test blocked Memories cleanup without a CaseId

status: done 2026-10-18
origin: migrated from legacy ledger ("Deferred from: code review of 8-6-projection-and-query-sdk-migration.md (2026-08-04, fresh full-diff pass)"), 2026-09-06
archived: 2026-10-21

### DW-38: Harden rebuild completion against null manifest collections

status: done 2026-09-06
origin: migrated from legacy ledger ("Deferred from: code review of 8-6-projection-and-query-sdk-migration.md (2026-08-04, fresh full-diff pass)"), 2026-09-06
archived: 2026-10-13

### DW-39: Refresh the G5 matrix validation-evidence identity

status: done 2026-09-06
origin: migrated from legacy ledger ("Deferred from: code review of 8-6-projection-and-query-sdk-migration.md (2026-08-04, fresh full-diff pass)"), 2026-09-06
archived: 2026-10-13

### DW-40: Pin the reusable commitlint workflow revision

status: done 2026-10-21
origin: migrated from legacy ledger ("Deferred from: code review of 8-6-projection-and-query-sdk-migration.md (2026-08-04, fresh full-diff pass)"), 2026-09-06
source_spec: `/home/administrator/projects/hexalith/parties/_bmad-output/implementation-artifacts/spec-8-6-projection-and-query-sdk-migration.md`
archived: 2026-10-25

### DW-41: Verify all release package and container artifacts

status: done 2026-10-22
origin: migrated from legacy ledger ("Deferred from: code review of 8-6-projection-and-query-sdk-migration.md (2026-08-04, fresh full-diff pass)"), 2026-09-06
source_spec: `/home/administrator/projects/hexalith/parties/_bmad-output/implementation-artifacts/spec-8-6-projection-and-query-sdk-migration.md`
archived: 2026-10-25

### DW-42: Pin Story 8.7 G5 validation evidence to an exact commit

status: done 2026-10-21
origin: migrated from legacy ledger ("Deferred from: code review of 8-6-projection-and-query-sdk-migration.md (2026-08-04, fresh full-diff pass)"), 2026-09-06
source_spec: `_bmad-output/implementation-artifacts/spec-scp-2026-08-04-story-8-6-g5-receipt-recovery.md`
archived: 2026-10-25

### DW-43: Restore dropped G8 and cross-story guidance in Epic 8 context

status: done 2026-10-21
origin: migrated from legacy ledger ("Deferred from: code review of 8-6-projection-and-query-sdk-migration.md (2026-08-04, fresh full-diff pass)"), 2026-09-06
source_spec: `_bmad-output/implementation-artifacts/spec-scp-2026-08-04-story-8-6-g5-receipt-recovery.md`
archived: 2026-10-25

### DW-44: Prevent rebuild finalization from overwriting concurrent live projection writes

status: done 2026-09-06
origin: migrated from legacy ledger ("Deferred from: code review of 8-6-projection-and-query-sdk-migration.md (2026-08-04, fresh full-diff pass)"), 2026-09-06
source_spec: `_bmad-output/implementation-artifacts/spec-scp-2026-08-04-story-8-6-g5-receipt-recovery.md`
archived: 2026-10-13

### DW-45: Document and attribute the sprint-plan --fresh rebuild fix

status: done 2026-10-21
origin: migrated from legacy ledger ("Deferred from: code review of 8-6-projection-and-query-sdk-migration.md (2026-08-04, fresh full-diff pass)"), 2026-09-06
source_spec: `_bmad-output/implementation-artifacts/spec-scp-2026-08-04-story-8-6-g5-receipt-recovery.md`
archived: 2026-10-25

### DW-46: Align PartySdkProjectionFold logging with house style

status: done 2026-10-18
origin: migrated from legacy ledger ("Deferred from: code review of 8-6-projection-and-query-sdk-migration.md (2026-08-04, fresh full-diff pass)"), 2026-09-06
source_spec: `_bmad-output/implementation-artifacts/8-6-projection-and-query-sdk-migration.md`
archived: 2026-10-21

### DW-47: Give projection-fold drop diagnostics stable logger categories

status: done 2026-10-18
origin: migrated from legacy ledger ("Deferred from: code review of 8-6-projection-and-query-sdk-migration.md (2026-08-04, fresh full-diff pass)"), 2026-09-06
source_spec: `_bmad-output/implementation-artifacts/8-6-projection-and-query-sdk-migration.md`
archived: 2026-10-21

### DW-48: Bound dropped-event diagnostic volume during full rebuilds

status: done 2026-10-18
origin: migrated from legacy ledger ("Deferred from: code review of 8-6-projection-and-query-sdk-migration.md (2026-08-04, fresh full-diff pass)"), 2026-09-06
source_spec: `_bmad-output/implementation-artifacts/8-6-projection-and-query-sdk-migration.md`
archived: 2026-10-21

### DW-49: Handle converter format and overflow failures during event deserialization

status: done 2026-10-17
origin: migrated from legacy ledger ("Deferred from: code review of 8-6-projection-and-query-sdk-migration.md (2026-08-04, fresh full-diff pass)"), 2026-09-06
source_spec: `_bmad-output/implementation-artifacts/8-6-projection-and-query-sdk-migration.md`
archived: 2026-10-21

### DW-50: Bound and page the per-party Article 30 processing-activity read model

origin: migrated from legacy ledger ("Deferred from: code review of 8-6-projection-and-query-sdk-migration.md (2026-08-05)"), 2026-09-06
location: PartyProcessingActivityFold and PartyProcessingSdkReadModel.Records
source_spec: `_bmad-output/implementation-artifacts/8-6-projection-and-query-sdk-migration.md`
reason: `PartyProcessingSdkReadModel.Records` grows unbounded — one ever-growing JSON blob per party, re-serialized on every processing-activity projection write. A real scalability concern but needs a pagination/archival design, not a quick patch. Also recorded in "Deferred from: bmad-build Story 8.6 review (2026-08-16)": `PartyProcessingActivityFold` retains one ever-growing list and performs a linear `FindIndex` for every event, producing unbounded state values and quadratic rebuild work.
status: open
decision: 2026-09-06 Paged bucketed model — Partition records into bounded state buckets and add cursor-paged reads with an explicit compatibility and migration path.

implementation_2026_10_25: Fixed-capacity inline/bucket storage, pure rebuild generation plans, bounded SDK staging, revision-scoped cursor reads and complete compatibility exports are implemented. Source projection/query controls pass. Matching SDK package publication/adoption and deployed writer drain remain separate gates; owner review/publication is pending.
verification_2026_10_25: `tests/five-processing-and-memories-erasure-2026-10-25/`; source receipt remains separate from package/deployment qualification.


review1_2026_10_25: Review-1 corrections add SDK-recoverable bounded audit manifests, no-op repeated unresolved delivery, coordinated checkpoint repair, bounded chunk IDs, retained sequence coverage and final revision revalidation. Parties query/recovery source lane passes 879 controls; full source client restore retains the FrontComposer HXW006 blocker. Matching generation SDK publication/adoption remains separate. Final executed evidence: `tests/five-processing-and-memories-erasure-2026-10-25/review1-verification.json`.

resolution_2026_10_25_final: Source bucket/paging/recovery implementation is reviewed and published in EventStore 694e37bad3e667931fbafc6a1ed9f85e4a0b4912 and Memories 7b0c8b5692600e293346eea7a84652eb87e4c346; matching SDK package publication/adoption and writer drain remain required. Status stays open; source proof does not close this gate.
verification_final: `tests/five-processing-and-memories-erasure-2026-10-25/`; spec `spec-five-processing-and-memories-erasure-deferred-items.md`.


qualification_2026_10_28: Restored EventStore 3.128.4 supplies the generation/recovery APIs. Current package controls execute large legacy conversion, bounded staging, interrupted restart, retained audit facts, concurrent-write refusal, scoped/stale/corrupt cursor rejection and complete authorized history/export reads. This supersedes the earlier package-publication blocker for the selected identity only; source diagnostics are recorded separately.
remaining_gate_2026_10_28: Drain all deployed older processing writers, independently reconcile historical private recovery material, authorize migration/cutover and qualify deployed state plus rollback. The default-false historical reconciliation attestation remains required. No production conversion or writer-drain proof is supplied; status remains open.
verification_2026_10_28: `tests/five-data-lifecycle-qualification-2026-10-28/` binds current nupkg provenance and executed assemblies to commands and per-test XML.


qualification_2026_11_15: Explicit EventStore 5.1.0 package controls pass 39 processing-generation recovery, 218 current projection-handler and 941 query controls, including bounded buckets/staging, interrupted recovery, scoped/stale/corrupt cursors and complete authorized exports. The default SDK 4.2 catalog view is unchanged; this is an independently selected exact package cohort.
remaining_gate_2026_11_15: Deployed older-writer drain, independent historical private-material reconciliation, owner-approved migration/cutover, deployed state and rollback remain open. No production completeness attestation is supplied.
verification_2026_11_15: `tests/five-current-package-capability-deferrals-2026-11-15/` retains exact commands, package provenance, assembly hashes and per-test results.

qualification_interrupted_runtime_2026_11_15: The exact 5.1.0 owned Redis/Dapr lane interrupts a 4,097-record legacy generation before canonical cutover and resumes the immutable history/operation in another workload process. All 64 persisted early bucket byte values and group identities survive; all 129 bounded buckets, 4,097 ordered records, erasure fences and nine actor/foreign-tenant survivors verify.
remaining_gate_interrupted_runtime_2026_11_15: Status stays open for deployed older-writer drain, historical private-material reconciliation, owner-approved migration/cutover and deployed rollback. Aggregate one-shot recovery is not guarded aggregate staged resume.
verification_interrupted_runtime_2026_11_15: `tests/five-interrupted-runtime-and-browser-deferrals-2026-11-15/`


review_interrupted_runtime_2026_11_15: Final reviewed provider11/11 includes distinguishable pre-cutover detail, all64 early buckets,12 workload children and evidence-failure cleanup. Consumer/custody controls pass42/42. Evidence: `tests/five-interrupted-runtime-and-browser-deferrals-2026-11-15/review-final/`. External gates remain open.

qualification_released_catalog_2026_11_21: The released EventStore 5.4.0 cohort passes 39 generation recovery, 941 query and 466 current projection controls. The disposable provider also resumes a 4,097-record history across workload processes. Writer drain, historical private-material reconciliation, migration approval and deployed rollback remain open. See `spec-five-released-catalog-deferrals.md`.

followup_released_catalog_2026_11_21: The maintained released-catalog runner passes 39 processing generation recovery, 941 query and 466 projection controls. Deployed older-writer drain, historical private-material reconciliation, owner-approved migration and rollback remain open. See `spec-reproduce-five-released-catalog-deferrals.md`.

qualification_2026_11_22: EventStore 5.4.0 complete reads and exports now reject invalid inline sequence coverage and bucket metadata with a missing generation. The three public read paths return the same ordered values across bucket boundaries. The released-package query and generation recovery tests passed. See `spec-read-model-and-memories-recovery-qualification.md`.

qualification_2026_11_23: The catalog check now requires all seven paging and cursor scenarios, both interrupted-rebuild paths, and the bounded projection rebuild. See `spec-verify-five-deferred-behaviors.md` for the released-package run and remaining gates.
recovery_batch_2026_11_23: An unresolved delivery rechecks the selected processing representation on each conditional write. A competing bucket rebuild preserves its generation and records. The released-package query and projection tests cover subsequent reads. Deployed paging and cutover remain open. See `spec-ten-deferred-recovery-and-runtime-checks.md`.

authority_recovery_2026_11_23: Complete processing reads and exports reject cached bucket metadata without an authoritative revision before fetching buckets. See `spec-five-deferred-authority-and-recovery-fixes.md`.
recovery_evidence_followup_2026_11_23: Complete inline processing history and portability exports recheck the selected revision before returning records. The cache evicts a rejected snapshot while preserving an independently installed replacement. See `spec-five-deferred-recovery-evidence-followups.md`.

recovery_integrity_2026_11_23: Processing history and portability export reject every cached copy of a superseded ETag. A delayed read cannot reinsert it after rejection, and a separately cached revision can still serve degraded reads. See `spec-five-deferred-recovery-integrity-checks.md`.

recovery_boundaries_2026_11_23: Inline history and export cache a revision only after authoritative readback. Unavailable verification serves the verified fallback or the empty degraded result. Cancellation and revisionless reads leave the verified cache intact. Bucket fallback during migration and ordering across overlapping successful revision reads remain unqualified. Deployed older-writer drain, historical reconciliation, migration approval and rollback qualification remain open. See `spec-five-deferred-recovery-boundaries.md`.

recovery_followthrough_2026_11_23: A missing bucket or unavailable revision verification leaves the last verified inline history available for degraded history and portability export. Complete bucket validation with a current revision, or an authoritative missing canonical model, retires the older fallback. A later registered verified inline observation prevents an earlier overlapping read from replacing it. The erasure fence still invalidates pending reads and cached values. Deployed older-writer drain, historical reconciliation, migration approval and rollback qualification remain open. See `spec-five-deferred-recovery-followthrough.md`.

recovery_evidence_2026_11_26: EventStore 5.4.0 package checks verify a revision-confirmed first page covering the whole generation retires older inline fallback. A partial first page, the final continuation and unavailable revision readback retain it. Ordered history, compatibility export and the erasure cache fence remain covered. Deployed older-writer drain, historical private-material reconciliation, migration approval and rollback qualification remain open. See `spec-dw-50-58-82-100-168-recovery-evidence.md`.

continuity_verification_2026_11_27: Complete bucket retirement (`invalidateEarlier: false`) now sets a separate `FallbackRetired` flag on all overlapping active reads for the key and removes cached fallback even when the bucket read registered before an overlapping inline read, without suppressing a later overlapping read's `invalidateEarlier: true` absence fence. EventStore 5.5.2 package checks cover unpaged and paged inline reads across inline-first, bucket-first and inline-completes-before-bucket schedules against complete history, portability export and complete first bucket page reads, confirming a subsequent store outage leaves both degraded history and portability export empty while preserving `invalidateEarlier: true` absence ordering and erasure fences. Deployed older-writer drain, historical private-material reconciliation, migration approval and rollback qualification remain open. See `spec-dw-50-58-82-100-168-continuity-and-verification.md`.

### DW-51: Resolve projection-handler performance and validation-coupling debt

status: done 2026-10-21
origin: migrated from legacy ledger ("Deferred from: code review of 8-6-projection-and-query-sdk-migration.md (2026-08-05)"), 2026-09-06
archived: 2026-10-25

### DW-52: Clean up rollback-shim naming, configuration, and test debt

status: done 2026-10-21
origin: migrated from legacy ledger ("Deferred from: code review of 8-6-projection-and-query-sdk-migration.md (2026-08-05)"), 2026-09-06
archived: 2026-10-25

### DW-53: Correct the Epic 7 rollback-retention approval chronology

status: done 2026-09-06
origin: migrated from legacy ledger ("Deferred from: code review of 8-6-projection-and-query-sdk-migration.md (2026-08-05)"), 2026-09-06
archived: 2026-10-13

### DW-54: Refresh etags before retrying incomplete erasure batches

status: done 2026-09-07
origin: migrated from legacy ledger ("Deferred from: code review of 8-6-projection-and-query-sdk-migration.md (2026-08-05)"), 2026-09-06
source_spec: `_bmad-output/implementation-artifacts/8-6-projection-and-query-sdk-migration.md`
archived: 2026-10-13

### DW-55: Test Memories erasure cleanup with disabled indexing and durable mappings

status: done 2026-09-06
origin: migrated from legacy ledger ("Deferred from: code review of 8-6-projection-and-query-sdk-migration.md (2026-08-05)"), 2026-09-06
source_spec: `_bmad-output/implementation-artifacts/8-6-projection-and-query-sdk-migration.md`
archived: 2026-10-13

### DW-56: Replace actor-era query failure vocabulary on the SDK path

status: done 2026-10-26
origin: migrated from legacy ledger ("Deferred from: code review of 8-6-projection-and-query-sdk-migration.md (2026-08-05)"), 2026-09-06
source_spec: `_bmad-output/implementation-artifacts/8-6-projection-and-query-sdk-migration.md`
archived: 2026-11-15

### DW-57: Move PartyEventTypeResolver out of the retired Actors folder

status: done 2026-10-21
origin: migrated from legacy ledger ("Deferred from: code review of 8-6-projection-and-query-sdk-migration.md (2026-08-05)"), 2026-09-06
source_spec: `_bmad-output/implementation-artifacts/8-6-projection-and-query-sdk-migration.md`
archived: 2026-10-25

### DW-58: Provide Dapr-actor to SDK read-model key backfill

origin: migrated from legacy ledger ("Deferred from: code review of 8-6-projection-and-query-sdk-migration.md (2026-08-05)"), 2026-09-06
location: Dapr-actor to SDK read-model deployment migration
source_spec: `_bmad-output/implementation-artifacts/8-6-projection-and-query-sdk-migration.md`
reason: Story File List deletes actor projection paths without an AppHost/deploy cutover that migrates existing actor state into SDK keys.
status: open
activated_by_spec: `_bmad-output/implementation-artifacts/spec-five-preflight-and-migration-qualification-deferred-items.md`

implementation_2026_10_28: Six synthetic actor-to-SDK rehearsal controls now execute the actual SDK detail/shared rebuild protocols, recreate stores/workloads, inspect persisted detail/processing/index and preserve actor/foreign-tenant bytes. Incomplete/unreadable history and competing canonical writes refuse publication. A discovered shared-index Commit/Verify identity conflict is fixed by retaining the admitted conditional write policy. The migration handoff documents source-head/key completeness, writer drain, erasure, verification and rollback.
remaining_gate_2026_10_28: DW-58 remains open. In-memory persistence/source protocol evidence does not qualify a deployed provider, production capture, writer drain, runtime authorization or cutover.
verification_2026_10_28: `tests/five-reconciliation-and-migration-2026-10-28/`; `docs/read-model-migration.md`.

qualification_2026_11_03: Eight opt-in controls executed actual EventStore 4.0.4 DaprReadModelStore against owned disposable Redis/Dapr. Supported aggregate one-shot rebuilds and shared staged lifecycle preserve persisted detail/processing/index, erasure and nine actor/foreign-tenant survivors across fresh SDK clients/handler graphs. Absent/existing ETags and isolated detail/processing/index competing writes are covered with exact refusal outcomes; both transports and the raw Redis backend are bound before seeding. Owned resources were removed.
remaining_gate_2026_11_03: DW-58 stays open. This synthetic disposable-provider run does not qualify process restart, aggregate staged resume, a deployed provider/workload, writer drain, production history/key completeness, cutover or rollback acceptance. Preserve all earlier deployment gates.
verification_2026_11_03: `tests/five-preflight-and-migration-qualification-2026-11-03/` (26/26 focused tests, including 8/8 provider controls; zero skips).

activated_by_snapshot_spec_2026_11_11: `_bmad-output/implementation-artifacts/spec-five-snapshot-history-and-publish-deferrals.md`
qualification_2026_11_11: The owned Release/package provider lane passes9/9 with no skips. Five separate workload processes per absent/existing variant retain immutable synthetic history, tenant and operation identity through seed/rebuild/stage/commit/verify; durable detail/processing/index, erasure and all nine survivor bytes match. Redis/Dapr remain running.
remaining_gate_2026_11_11: Workload process restart is now qualified only for the supported aggregate one-shot/shared staged protocols in the disposable provider. DW-58 stays open for deployed provider/workload qualification, aggregate guarded staged resume, production history/key completeness, writer drain, authorization, cutover and rollback acceptance.
verification_2026_11_11: `tests/five-snapshot-history-and-publish-2026-11-11/`
qualification_interrupted_runtime_2026_11_15: Six separately exiting workloads per small-canonical-state variant now include interruption and resume of a 4,097-record generation on the actual owned provider. Original canonical bytes survive interruption, every early bucket byte survives resume, complete SDK detail/processing/index and erasure outcomes match, and all nine rollback/unrelated survivors retain their bytes in every workload. The provider lane passes9/9 without skips and owned cleanup succeeds.
remaining_gate_interrupted_runtime_2026_11_15: DW-58 remains open. This local aggregate one-shot/shared staged proof does not authorize aggregate guarded staged resume, production capture/key completeness, writer drain, migration/cutover, deployed provider qualification or rollback acceptance.
verification_interrupted_runtime_2026_11_15: `tests/five-interrupted-runtime-and-browser-deferrals-2026-11-15/`


review_interrupted_runtime_2026_11_15: Final reviewed provider11/11 includes distinguishable pre-cutover detail, all64 early buckets,12 workload children and evidence-failure cleanup. Consumer/custody controls pass42/42. Evidence: `tests/five-interrupted-runtime-and-browser-deferrals-2026-11-15/review-final/`. External gates remain open.

qualification_released_catalog_2026_11_21: The runtime integration assembly passes nine owned Redis/Dapr controls and two local evidence-cleanup controls with zero skips. The restart control launches 12 separately exiting child workloads across both starting states. They verify SDK state, erasure and rollback survivors. Owned provider cleanup succeeds. The migration guide now selects the runtime assembly. Production capture, cutover and rollback acceptance remain open. See `spec-five-released-catalog-deferrals.md`.

followup_released_catalog_2026_11_21: The maintained runner passes six in-memory actor-to-SDK backfill controls. The owned provider rehearsal remains available through the migration runbook. Deployed writer drain, production capture completeness, authorization, cutover and rollback acceptance remain open. See `spec-reproduce-five-released-catalog-deferrals.md`.

qualification_2026_11_22: Eight Redis/Dapr provider cases passed, including rollback reads of typed actor detail and index followed by full SDK value and ETag comparisons for both empty and existing targets. The standard workload parent encountered a missing Linux procfs children file. An external driver launched the same six child phases against each target and verified all twelve receipts, including the interrupted 4,097-record rebuild. Deployed writer drain and route switch-back still require operator evidence. See `spec-read-model-and-memories-recovery-qualification.md`.

qualification_supervisor_2026_11_22: The original parent now runs on Linux without a task children file. The EventStore 5.4.0 rehearsal passed all 11 selected cases on Redis 7.4.7 and Dapr 1.19.2. The parent verified all 12 workload reports for empty and existing canonical targets. Deployed writer drain, migration approval and rollback evidence remain open. See `spec-five-backfill-and-released-memories-deferrals.md`.
followup_repeatable_2026_11_22: The maintained runner reproduces the 11 EventStore 5.4.0 backfill cases and validates all 12 workload reports against their input and phase receipts. Deployed writer drain, cutover and rollback still require operator evidence. See `spec-repeat-backfill-and-memories-deferrals.md`.

qualification_2026_11_23: The catalog check now requires all six in-memory migration cases covering restart and rollback, incomplete history, and competing canonical writers. See `spec-verify-five-deferred-behaviors.md` for the released-package run and remaining gates.
recovery_batch_2026_11_23: An audit retry now re-reads both slots, preserves a missing canonical slot, and returns rebuild-required on observing the loss. The released processing-only conditional write cannot detect an independent detail deletion after its last companion read. Deployed writer coordination is still required. The disposable Redis/Dapr migration passed for empty and existing targets, including six separately verified workload phases per target. Deployed writer drain, cutover and rollback remain open. See `spec-ten-deferred-recovery-and-runtime-checks.md`.

authority_recovery_2026_11_23: Each backfill workload receipt records the digest of the input it verified. The parent and retained report reader check it. The owned Redis/Dapr rehearsal verified all 12 receipts across both canonical starting states. See `spec-five-deferred-authority-and-recovery-fixes.md`.
recovery_evidence_followup_2026_11_23: Each passing xUnit workload result carries the exact phase receipt bytes. The parent and evidence reader reject a successful XML report copied from a different phase or target. See `spec-five-deferred-recovery-evidence-followups.md`.

recovery_integrity_2026_11_23: The maintained backfill runner now requires all five workload report integrity cases. Omission of any one case prevents qualification. See `spec-five-deferred-recovery-integrity-checks.md`.

recovery_boundaries_2026_11_23: Disposable Redis/Dapr checks cover a competing canonical index erasure fence after successful staging from absent and existing index states. Commit and a fresh commit retry report a delivery identity conflict and preserve the competing bytes, ETag and unrelated keys. Deployed provider and workload qualification, production capture and key completeness, writer drain, authorization, cutover and rollback acceptance remain open. See `spec-five-deferred-recovery-boundaries.md`.

recovery_evidence_2026_11_26: For empty and existing canonical starting states, the owned EventStore 5.4.0 rehearsal passed 18 cases with 12 distinct workload processes on Redis 7.4.7 and Dapr 1.19.1. Phase receipts bind the immutable history and retained survivor, canonical and early-generation bytes. The Python verifier checks independent phase observations against the retained snapshots, binds the generation to the interruption receipt process, and refuses missing, changed or conflicting evidence. Owned runtime cleanup succeeded. Deployed provider and workload qualification, aggregate guarded staged resume, production history and key completeness, writer drain, authorization, cutover and rollback acceptance remain open. See `spec-dw-50-58-82-100-168-recovery-evidence.md`.

continuity_verification_2026_11_27: Every backfill phase receipt (`seed`, `interrupt`, `rebuild`, `stage`, `commit`, `verify`) now binds shared-index presence, byte SHA-256 and ETag across both empty and existing canonical starting states. The owned EventStore 5.5.2 rehearsal on Redis 7.4.7 and Dapr 1.19.1 passed 40/40 required cases in `BACKFILL_METHODS` with owned cleanup; preexisting index bytes (or absence) survived through `stage` (with blank visible ETag under the staging envelope), `commit` published updated bytes and ETag, and `verify` matched `commit` verbatim. Both the C# parent (22 negative controls, gated in `BACKFILL_METHODS`) and independent Python verifier (27 negative controls) reject missing, malformed, drifted, leaked, untrimmed, unchanged or mismatched index receipts even when JSON and XML layers agree. Deployed provider and workload qualification, aggregate guarded staged resume, production history and key completeness, writer drain, authorization, cutover and rollback acceptance remain open. See `spec-dw-50-58-82-100-168-continuity-and-verification.md`.

staging_envelope_binding_2026_11_27: `stage.json` now records physical `"stagingEnvelope": { present: true, sha256, etag }` alongside SDK-visible `"index"` while all non-stage phases omit `"stagingEnvelope"`. Both the C# parent (`StagingEnvelopeReceiptRefusesMissingMalformedUnchangedOrLeakedState`, 25 negative controls gated in `BACKFILL_METHODS`) and independent Python verifier (`verify-backfill-and-memories-deferrals.py`, 26 negative subtests + 25 gating subtests) require `"stagingEnvelope"` on `stage`, reject any leak on non-stage phases, and require distinct bytes and ETags from both preexisting `seed` (when `existing=true`) and `commit` (both starting states). The owned EventStore 5.6.0 rehearsal on Redis 7.4.7 and Dapr 1.19.1 passed 65/65 required cases in `BACKFILL_METHODS` with `verify_workloads` passing for `empty` and `existing` and `cleanupSucceeded: true`. Deployed provider and workload qualification, aggregate guarded staged resume, production history and key completeness, writer drain, authorization, cutover and rollback acceptance remain open. See `spec-dw-58-97-99-100-168-hardening.md`.

verification_followthrough_2026_11_27: Both parent readers enforce the exact phase-specific receipt keys. The owned Redis 7.4.7 and Dapr 1.19.1 run passed all 81 required cases, verified empty and existing workloads with the independent Python reader, and confirmed owned cleanup. Deployment, historical completeness, writer drain and cutover gates remain open.

### DW-59: Preserve mappings when unit ID and source URI match different rows

status: done 2026-10-18
origin: migrated from legacy ledger ("Deferred from: code review of 8-6-projection-and-query-sdk-migration.md (2026-08-05)"), 2026-09-06
source_spec: `_bmad-output/implementation-artifacts/8-6-projection-and-query-sdk-migration.md`
archived: 2026-10-21

### DW-60: Restore bounded allowlisted party IDs on SDK detail queries

status: done 2026-10-19
origin: migrated from legacy ledger ("Deferred from: code review of 8-6-projection-and-query-sdk-migration.md (2026-08-05)"), 2026-09-06
source_spec: `_bmad-output/implementation-artifacts/8-6-projection-and-query-sdk-migration.md`
archived: 2026-10-21

### DW-61: Update the Story 7.4 projection compatibility E2E spec

status: done 2026-10-21
origin: migrated from legacy ledger ("Deferred from: code review of 8-6-projection-and-query-sdk-migration.md (2026-08-09)"), 2026-09-06
archived: 2026-10-25

### DW-62: Use TimeProvider for erasure cleanup timestamps

status: done 2026-10-19
origin: migrated from legacy ledger ("Deferred from: code review of 8-6-projection-and-query-sdk-migration.md (2026-08-09)"), 2026-09-06
archived: 2026-10-21

### DW-63: Protect Memories mapping replacement and clearing with concurrency-safe retries

status: done 2026-10-18
origin: migrated from legacy ledger ("Deferred from: code review of 8-6-projection-and-query-sdk-migration.md (2026-08-09)"), 2026-09-06
source_spec: `_bmad-output/implementation-artifacts/8-6-projection-and-query-sdk-migration.md`
archived: 2026-10-21

### DW-64: Persist partial Memories cleanup progress after caller cancellation

status: done 2026-10-20
origin: migrated from legacy ledger ("Deferred from: code review of 8-6-projection-and-query-sdk-migration.md (2026-08-09)"), 2026-09-06
source_spec: `_bmad-output/implementation-artifacts/8-6-projection-and-query-sdk-migration.md`
archived: 2026-10-21

### DW-65: Compensate after cancellation between Memories ingestion and mapping persistence

status: done 2026-10-20
origin: migrated from legacy ledger ("Deferred from: code review of 8-6-projection-and-query-sdk-migration.md (2026-08-09)"), 2026-09-06
source_spec: `_bmad-output/implementation-artifacts/8-6-projection-and-query-sdk-migration.md`
archived: 2026-10-21

### DW-66: Use ingestion-time identity for Memories compensating deletion

status: done 2026-09-07
origin: migrated from legacy ledger ("Deferred from: code review of 8-6-projection-and-query-sdk-migration.md (2026-08-09)"), 2026-09-06
source_spec: `_bmad-output/implementation-artifacts/8-6-projection-and-query-sdk-migration.md`
archived: 2026-10-13

### DW-67: Resolve consumer validation artifacts from central package versions

status: done 2026-10-20
origin: migrated from legacy ledger ("Deferred from: code review of 8-6-projection-and-query-sdk-migration.md (2026-08-09)"), 2026-09-06
source_spec: `_bmad-output/implementation-artifacts/8-6-projection-and-query-sdk-migration.md`
archived: 2026-10-21

### DW-68: Contain consumer-validation package caches in the disposable workspace

status: done 2026-09-07
origin: migrated from legacy ledger ("Deferred from: code review of 8-6-projection-and-query-sdk-migration.md (2026-08-09)"), 2026-09-06
source_spec: `_bmad-output/implementation-artifacts/8-6-projection-and-query-sdk-migration.md`
archived: 2026-10-13

### DW-69: Restrict consumer validation to configured NuGet sources

status: done 2026-10-20
origin: migrated from legacy ledger ("Deferred from: code review of 8-6-projection-and-query-sdk-migration.md (2026-08-09)"), 2026-09-06
source_spec: `_bmad-output/implementation-artifacts/8-6-projection-and-query-sdk-migration.md`
archived: 2026-10-21

### DW-70: Compare forbidden NuGet package IDs case-insensitively

status: done 2026-10-20
origin: migrated from legacy ledger ("Deferred from: code review of 8-6-projection-and-query-sdk-migration.md (2026-08-09)"), 2026-09-06
source_spec: `_bmad-output/implementation-artifacts/8-6-projection-and-query-sdk-migration.md`
archived: 2026-10-21

### DW-71: Pin reusable CI and CodeQL workflows to immutable revisions

status: done 2026-10-20
origin: migrated from legacy ledger ("Deferred from: code review of 8-6-projection-and-query-sdk-migration.md (2026-08-09)"), 2026-09-06
source_spec: `_bmad-output/implementation-artifacts/8-6-projection-and-query-sdk-migration.md`
archived: 2026-10-21

### DW-72: Publish Aspire-hosted services with Production defaults

status: done 2026-10-20
origin: migrated from legacy ledger ("Deferred from: code review of 8-6-projection-and-query-sdk-migration.md (2026-08-09)"), 2026-09-06
source_spec: `_bmad-output/implementation-artifacts/8-6-projection-and-query-sdk-migration.md`
archived: 2026-10-21

### DW-73: Fail publish preflight when the OIDC client secret is missing

status: done 2026-10-20
origin: migrated from legacy ledger ("Deferred from: code review of 8-6-projection-and-query-sdk-migration.md (2026-08-09)"), 2026-09-06
source_spec: `_bmad-output/implementation-artifacts/8-6-projection-and-query-sdk-migration.md`
archived: 2026-10-21

### DW-74: Reject duplicate keys in merged BMAD configuration arrays

status: done 2026-10-20
origin: migrated from legacy ledger ("Deferred from: code review of 8-6-projection-and-query-sdk-migration.md (2026-08-09)"), 2026-09-06
source_spec: `_bmad-output/implementation-artifacts/8-6-projection-and-query-sdk-migration.md`
archived: 2026-10-21

### DW-75: Tolerate deleted historical tags during release verification

status: done 2026-10-20
origin: migrated from legacy ledger ("Deferred from: code review of 8-6-projection-and-query-sdk-migration.md (2026-08-09)"), 2026-09-06
source_spec: `_bmad-output/implementation-artifacts/8-6-projection-and-query-sdk-migration.md`
archived: 2026-10-21

### DW-76: Restore the Playwright accessibility lane as a required CI gate

status: done 2026-10-20
origin: migrated from legacy ledger ("Deferred from: code review of 8-6-projection-and-query-sdk-migration.md (2026-08-09)"), 2026-09-06
source_spec: `_bmad-output/implementation-artifacts/8-6-projection-and-query-sdk-migration.md`
archived: 2026-10-21

### DW-77: Exercise mTLS across every configured Dapr sidecar

status: done 2026-10-20
origin: migrated from legacy ledger ("Deferred from: code review of 8-6-projection-and-query-sdk-migration.md (2026-08-09)"), 2026-09-06
source_spec: `_bmad-output/implementation-artifacts/8-6-projection-and-query-sdk-migration.md`
archived: 2026-10-21

### DW-78: Align PartyErased timestamp resolution across projection folds

status: done 2026-10-19
origin: migrated from legacy ledger ("Deferred from: code review of spec-8-6-projection-and-query-sdk-migration.md (2026-08-16)"), 2026-09-06
source_spec: `_bmad-output/implementation-artifacts/8-6-projection-and-query-sdk-migration.md`
archived: 2026-10-21

### DW-79: Parallelize state-store reads in PartyDetailSdkProjectionHandler.PrepareRebuildAsync

status: done 2026-10-20
origin: migrated from legacy ledger ("Deferred from: code review of spec-8-6-projection-and-query-sdk-migration.md (2026-08-16)"), 2026-09-06
source_spec: `_bmad-output/implementation-artifacts/8-6-projection-and-query-sdk-migration.md`
archived: 2026-10-21

### DW-80: Make Memories rebuild reconciliation atomic with concurrent erase and re-add

status: done 2026-09-06
origin: migrated from legacy ledger ("Deferred from: bmad-build Story 8.6 review (2026-08-16)"), 2026-09-06
source_spec: `_bmad-output/implementation-artifacts/8-6-projection-and-query-sdk-migration.md`
archived: 2026-10-21

### DW-81: Move the Memories mapping ledger behind EventStore persistence

status: done 2026-10-23
origin: migrated from legacy ledger ("Deferred from: bmad-build Story 8.6 review (2026-08-16)"), 2026-09-06
source_spec: `_bmad-output/implementation-artifacts/8-6-projection-and-query-sdk-migration.md`
archived: 2026-10-25

### DW-82: Verify empty Memories mappings against an authoritative inventory

origin: migrated from legacy ledger ("Deferred from: bmad-build Story 8.6 review (2026-08-16)"), 2026-09-06
location: PartyMemoryCleanupService.DeleteByPartyAsync
source_spec: `_bmad-output/implementation-artifacts/8-6-projection-and-query-sdk-migration.md`
reason: `PartyMemoryCleanupService.DeleteByPartyAsync` treats zero local mappings as cleaned even when state loss, legacy indexing, or configuration drift could leave remote units behind.
status: open
decision: 2026-09-07 Query Memories — Add or adopt a bounded Memories API that inventories units by canonical Parties source identity, reconcile local mappings from it, and require zero remote units before reporting cleanup complete.

implementation_2026_10_24: Memories now durably inventories bounded tenant/source admissions, historical canonical units, aliases, output-known state, independently observed workflow terminality and physical deletion. Parties fences and reconciles that inventory even with empty local state, retains partial discoveries and requires complete terminal source closure. SDK-protected version-bound cursors invalidate after admission/mutation; incomplete legacy coverage never becomes complete through dedup/search or maintenance registry cleanup.
remaining_gate_2026_10_24: Source capability and consumer controls are implemented; unchanged catalog packages still require owner publication/adoption. Legacy coverage requires explicit qualified owner reconciliation after older writers drain. No production migration or inferred historical completeness is supplied.
verification_2026_10_24: `spec-five-memories-inventory-and-publication-deferred-items.md`; `tests/five-memories-inventory-and-publication-2026-10-24/` separates actual Redis/FalkorDB adapters, consumer state/HTTP controls and live prerequisites.

review_loop_1_2026_10_24: Source inventory now retains independently verifiable scheduling, candidate/claim-check and terminal provenance. Proven unscheduled and independently failed work is physically reconciled; missing/terminated workflows and ambiguous payload writes remain fenced. Durable payload write tokens prevent deletion from certifying absence while a save can still materialize. The final real-backend lane passes 21/21; parent review/publication and legacy reconciliation remain open. Evidence: `tests/five-memories-inventory-and-publication-2026-10-24/review1-verification.json`; prior same-day counts above remain historical.
  review_loop_2_2026_10_24: Source inventory now batches exact deletion receipts and withholds terminal proof until every retained discarded candidate, failed-unit record and claim-checked payload is reconciled. Unknown legacy completeness stays open; final loop2 receipt is separate from earlier evidence.

qualification_2026_10_28: Restored Memories Client.Rest/Contracts 3.0.3 supplies explicit revision-aware refresh and bounded authoritative source inventory. Parties enables its existing protocol for this exact package selection; actual REST/serialized-state controls cover empty/partial mappings, bounded reconciliation, tenant/source/producer authority, incomplete coverage and pending/foreign terminal evidence. The current package publication/adoption prerequisite is superseded for these consumer controls.
remaining_gate_2026_10_28: Independently reconcile unknown legacy inventory after older writers drain, provide owner completeness attestation, and qualify the installed selected producer/workload configuration and deployed cleanup. Empty stores, dedup/search and synthetic fixture ownership cannot establish historical completeness; status remains open.
verification_2026_10_28: `tests/five-data-lifecycle-qualification-2026-10-28/`; prior source/live receipts remain historical and do not transfer qualification to a deployment.


qualification_2026_11_15: Explicit Memories 4.0.0 consumer controls pass all 18 bounded source-inventory and 27 actual REST/recovery cases. Empty/partial local mappings retain scoped discoveries and refuse incomplete coverage, foreign authority and uncertain terminal evidence. Selected-package runtime evidence is recorded separately in the dated receipt.
remaining_gate_2026_11_15: Unknown historical inventory, older-writer exclusion, owner completeness attestation, production configuration and deployed cleanup remain open. Memories 4.0.0 predates the newer source per-unit authority fix; this package evidence does not qualify that contract or certify historical coverage.
verification_2026_11_15: `tests/five-current-package-capability-deferrals-2026-11-15/`; initial mixed-current-source refusal is retained independently.


runtime_2026_11_15: The full owned package-matched runtime passes 1 wrapper and 1 actual child control with zero skips. It verifies same-URI revisions, lost acknowledgement and recreated adapters, admitted pre-materialization/output-known cleanup refusal, failed-producer cleanup, delayed physical deletion, persisted empty mappings/intents and unrelated survivors. Six native stream/domain-replay observations bind actual persisted bytes. The nonpackable Memories host uses exact 4.0.0 nuspec source revision c4ee997702ede948ada5f99eeae7b3782e92003b with unchanged published libraries; the current-source-host authority refusal remains separate. Owned topology disposal succeeds, its session directory is absent and cleanup records no failure.

qualification_interrupted_runtime_2026_11_15: A distinct current-source Memories host profile binds its private session generation and writer-exclusion custody to three new nonpersistent backing resources. Actual exact-unit issued-v2 authority, tenant/unit/producer bindings, generation reservation and matching key provenance survive client/SDK recreation. Missing/foreign authority refuses real refresh admission with current unit bytes and consumer obligations retained. Complete source inventory and unrelated survivors are independently inspected.
remaining_gate_interrupted_runtime_2026_11_15: Status remains open for unknown historical coverage, production writer exclusion/custody, publication/adoption, deployment and owner acceptance. Current-source host evidence is separate from the older package-matched profile and does not certify the published4.0.0 implementation.
verification_interrupted_runtime_2026_11_15: `tests/five-interrupted-runtime-and-browser-deferrals-2026-11-15/`


review_interrupted_runtime_2026_11_15: Final current-source wrapper/child each pass with13 authority observations; four invalid variants refuse refresh and actual cleanup, preserve obligations/bytes, and recover after exact restoration. Cleanup and unrelated survivors verify. Consumer/custody controls pass42/42. Evidence: `tests/five-interrupted-runtime-and-browser-deferrals-2026-11-15/review-final/`. External gates remain open.

qualification_producer_restart_2026_11_16: The owned current-source lane replaces the actual Memories process after independently observing admitted work with no output or local mapping. While the exact process is stopped, persisted inventory/workflow/authority prove the phase; a raced transition fails. Scoped absence retains unknown-terminal obligations across replacement. Later terminal evidence, physical absence, SDK state and unrelated survivors pass. This supplies no historical completeness.
remaining_gate_producer_restart_2026_11_16: Status remains open for unknown history, older-writer exclusion, owner completeness/acceptance, current-source publication/adoption, production configuration/custody and deployed qualification. The earlier producer-restart evidence alone does not qualify global runner SIGINT; see the runner-interruption mapping below. The private coordination-cancellation control keeps Aspire live.
verification_producer_restart_2026_11_16: `tests/five-producer-restart-deferred-items-2026-11-15/review-final/` binds six distinct observed replacements across all five rows, one passing wrapper/child each, 58 focused consumer and 10 signal/cleanup controls, one passing controlled cancellation and zero targeted skips. Both API teardowns and owned backing disposal complete.
runner_interruption_goal_2026_11_16: `_bmad-output/implementation-artifacts/spec-five-runner-interruption-deferred-items.md`.
implementation_runner_interruption_2026_11_16: Admitted-empty-mappings runner SIGINT retains unknown-terminal obligations; its final case additionally binds original exit and a distinct marker-bound replacement before healthy startup. Fixture worker custody includes direct consumer/bootstrap launches and teardown-discovered marked orphans; cleanup permanently closes late SDK startup admission. External recovery authority is issued before creation; inherited runner/consumer lineage and exact labels retain incremental and failure custody. After live backing/attachment and byte audits, final held-pidfd authorization requires the current owned stopped producer, fresh persisted state and phase expiry. Independent closure includes anonymous volumes while preserving named/unrelated volumes and a foreign sentinel. Emergency reconciliation cannot qualify success.
remaining_gate_runner_interruption_2026_11_16: Status remains open for publication/adoption, real historical inventory, older-writer exclusion, deployment and owner acceptance. Disposable backing removal supplies no physical business-erasure claim.
verification_runner_interruption_2026_11_16: Historical review-loop 2/source 39: `tests/five-runner-interruption-2026-11-16/review-2/` binds one unchanged isolated current-layout Release wrapper/prepared/actual Runtime.IntegrationTests child cohort. Six actual SIGINT cases, 32 process, 88 cleanup, 38+ 22 exact consumer, 5 startup, 7 configuration and 5 queue controls, real persisted-state refusal/restoration, ordinary six-restart wrapper/actual child, coordination cancellation and all four live modes pass with zero targeted skips or main emergency recoveries. Independent exact readback confirms 325 captured lifetimes, 36 containers, 6 networks and 12 anonymous volumes absent. All final jobs were awaited/their scratch removed; semantic false-closure/wrong-session controls pass. Prior v1/review-1/source 27/nativeDebug/intermediate failures remain historical; original 47/49/51 authenticated SDK custody remains unestablished. Observed native MSB4018/readiness refusal justifies the retained explicit Release fallback; old NU1109 is historical. Interrupted business work and all existing production/publication/historical-inventory/writer-exclusion/deployment/owner-acceptance gates remain OPEN. Superseded by final qualification below.
verification_runner_interruption_final_2026_11_17: Final qualification: `tests/five-runner-interruption-2026-11-16/review-final/` binds isolated d0/source 39 and one unchanged explicit Release wrapper/prepared/Runtime.IntegrationTests child cohort. All six actual SIGINT cases, 32 process, 101 cleanup, 38+22 consumer, 5 startup, 7 configuration and 5 queue controls, real state refusal/restoration, ordinary six-replacement wrapper/actual child, controlled cancellation and four live modes pass. Independent closure finds 320 lifetimes, 36 containers, 6 networks and 12 anonymous volumes absent; full input/helper pre/post readback is unchanged, final jobs are awaited and scratch removed. Native d0 writer-lease/disposal failure and 41/105880 drifts, both earlier100/101 suites and all prior outcomes remain unqualified or historical. Explicit invocation pins do not adopt current defaults. Original47/49/51 authenticated SDK custody stays unestablished. Interrupted business work and every existing publication/adoption, historical-inventory, older-writer-exclusion, deployment/workload/key/trust-custody and owner-acceptance gate remain OPEN.

qualification_released_catalog_2026_11_21: The Parties consumer, built with released Memories 4.1.0 client and contracts packages, passes 18 inventory and 27 REST recovery controls for missing or incomplete local inventory, scoped progress and stable refresh identity. The owned current-source producer run passes the unit-authority refusals and restored-authority controls. The published 4.1.0 producer was outside that run. Historical producer inventory, writer exclusion and owner acceptance remain open. See `spec-five-released-catalog-deferrals.md`.

followup_released_catalog_2026_11_21: The maintained runner passes 18 source inventory and 27 REST recovery controls. The producer built from the Memories 4.1.0 package source passes the owned generation-scoped inventory and refresh controls. The run without generation settings refused refresh pending legacy-owner reconciliation. Historical producer inventory, deployed writer exclusion and owner acceptance remain open. See `spec-reproduce-five-released-catalog-deferrals.md`.

qualification_2026_11_22: The owned Memories 4.1.0 producer rehearsal began with two remote sources and no local mappings or intents. Interrupting the first deletion left a durable obligation for a fresh client. After deletion, scoped absence was verified in both cases. The incomplete-history source remained open on retry and the complete-history source closed. Production writer exclusion and historical owner reconciliation remain open. See `spec-read-model-and-memories-recovery-qualification.md`.

qualification_2026_11_23: The catalog check now requires empty-local-state results for both complete and incomplete inventory, wrong-tenant refusal, and full-capacity REST paging. See `spec-verify-five-deferred-behaviors.md` for the released-package run and remaining gates.
recovery_batch_2026_11_23: Discovery binds an unbound legacy intent to the producer that supplied the matched inventory. After restart, another producer cannot settle that obligation from its own inventory. Historical inventory reconciliation and deployed writer exclusion remain open. See `spec-ten-deferred-recovery-and-runtime-checks.md`.

authority_recovery_2026_11_23: Validated terminal status now binds the active legacy workflow to its producer in the same conditional write as its canonical output. Cleanup checks producer authority again before using older unbound records. See `spec-five-deferred-authority-and-recovery-fixes.md`.
recovery_evidence_followup_2026_11_23: A contradictory Admitted row retains its workflow and requires terminal evidence. Cleanup protects that case and restores the requirement on older active intents. See `spec-five-deferred-recovery-evidence-followups.md`.

recovery_integrity_2026_11_23: An unacknowledged legacy reservation retains possible outputs and mappings in its case until inventory identifies the attempt. Other cases can continue cleanup. See `spec-five-deferred-recovery-integrity-checks.md`.

recovery_boundaries_2026_11_23: Cleanup requires an exact typed refresh protocol, source revision and identity digest before binding an unacknowledged retry. Incomplete coverage, missing evidence, conflicting claims and canceled pagination retain the affected case and allow a later exact observation. Older typed records with a unit ID still require workflow admission. Historical inventory reconciliation, deployed writer exclusion, production configuration and owner acceptance remain open. See `spec-five-deferred-recovery-boundaries.md`.

recovery_evidence_2026_11_26: With the Memories 4.1.0 REST client, a current completed unit-only inventory row creates or reopens a producer-scoped obligation when mappings are empty. A previous cleanup snapshot cannot settle a newly observed or reopened obligation. Reopening preserves an adopted workflow alias and can reuse its exact scoped receipt at capacity. Scoped absence settles the current obligation, preserving unrelated remote units. Historical owner reconciliation, production configuration, writer exclusion, deployed qualification and owner acceptance remain open. See `spec-dw-50-58-82-100-168-recovery-evidence.md`.

continuity_verification_2026_11_27: Extended the owned Memories 4.1.1 runtime fixture (`ActualCurrentSourceMemoriesRunsAuthorityAndPhysicalErasureControl`) to serve a real completed unit-only inventory row (`SourceInventoryStore.ReconcileAsync`) against empty local mappings and a seeded `permanent: false` settled receipt. Passed against the live Memories server, Aspire, Dapr, Redis and FalkorDB topology: interrupting the first DELETE persisted the reopened pending obligation across recreated Dapr/store/cleanup clients, rejected stale-revision settlement, kept the obligation pending while the unit returned 200 OK, settled only after fresh scoped `404 MEMORY_UNIT_NOT_FOUND` with incremented `CleanupRevision`, and preserved the unrelated same-case and cross-case survivor units. Historical owner reconciliation, production configuration, writer exclusion, deployed qualification and owner acceptance remain open. See `spec-dw-50-58-82-100-168-continuity-and-verification.md`.

### DW-83: Persist recovery when mapping and compensating deletion both fail

status: done 2026-10-23
origin: migrated from legacy ledger ("Deferred from: bmad-build Story 8.6 review (2026-08-16)"), 2026-09-06
source_spec: `_bmad-output/implementation-artifacts/8-6-projection-and-query-sdk-migration.md`
archived: 2026-10-25

### DW-84: Schedule retry or backfill when Memories indexing lacks a CaseId

status: done 2026-10-22
origin: migrated from legacy ledger ("Deferred from: bmad-build Story 8.6 review (2026-08-16)"), 2026-09-06
source_spec: `_bmad-output/implementation-artifacts/8-6-projection-and-query-sdk-migration.md`
archived: 2026-10-25

### DW-85: Keep Memories cleanup health observable when indexing is disabled

status: done 2026-10-20
origin: migrated from legacy ledger ("Deferred from: bmad-build Story 8.6 review (2026-08-16)"), 2026-09-06
source_spec: `_bmad-output/implementation-artifacts/8-6-projection-and-query-sdk-migration.md`
archived: 2026-10-21

### DW-86: Validate erasure certificates before certifying store cleanup

status: done 2026-10-20
origin: migrated from legacy ledger ("Deferred from: bmad-build Story 8.6 review (2026-08-16)"), 2026-09-06
source_spec: `_bmad-output/implementation-artifacts/8-6-projection-and-query-sdk-migration.md`
archived: 2026-10-21

### DW-87: Handle null Party index dictionaries with bounded recovery

status: done 2026-10-20
origin: migrated from legacy ledger ("Deferred from: bmad-build Story 8.6 review (2026-08-16)"), 2026-09-06
source_spec: `_bmad-output/implementation-artifacts/8-6-projection-and-query-sdk-migration.md`
archived: 2026-10-21

### DW-88: Bound Party search inputs before cursor and index evaluation

status: done 2026-10-21
origin: migrated from legacy ledger ("Deferred from: bmad-build Story 8.6 review (2026-08-16)"), 2026-09-06
source_spec: `_bmad-output/implementation-artifacts/8-6-projection-and-query-sdk-migration.md`
archived: 2026-10-21

### DW-89: Verify EventStore-only deny ACL across all Dapr sidecars

status: done 2026-09-06
origin: migrated from legacy ledger ("Deferred from: code review of spec-8-10-final-readiness-documentation-and-retirement-gate.md (2026-08-19)"), 2026-09-06
archived: 2026-10-13

### DW-90: Consolidate timeout-safe git and process test helpers

status: done 2026-10-21
origin: migrated from legacy ledger ("Deferred from: code review of spec-8-10-final-readiness-documentation-and-retirement-gate.md (2026-08-19)"), 2026-09-06
archived: 2026-10-25

### DW-91: Restore forward skip-link reachability after route focus

status: done 2026-10-28
origin: migrated from legacy ledger ("Deferred from: code review of spec-8-10-final-readiness-documentation-and-retirement-gate.md (2026-08-19)"), 2026-09-06
archived: 2026-11-15

### DW-92: Read the EventStore version from the Builds catalog

status: done 2026-10-21
origin: migrated from legacy ledger ("Deferred from: code review of spec-8-10-final-readiness-documentation-and-retirement-gate.md (2026-08-19)"), 2026-09-06
archived: 2026-10-25

### DW-93: Define authored_by_spec as non-activating deferral metadata

status: done 2026-09-06
origin: migrated from legacy ledger ("Story 8.10 accepted Epic 8 closure deferrals — 2026-08-18"), 2026-09-06
archived: 2026-10-13

### DW-94: Define activated_by_spec as deferral-activation metadata

status: done 2026-09-06
origin: migrated from legacy ledger ("Story 8.10 accepted Epic 8 closure deferrals — 2026-08-18"), 2026-09-06
archived: 2026-10-13

### DW-95: Define delivered_slices as partial-delivery metadata

status: done 2026-09-06
origin: migrated from legacy ledger ("Story 8.10 accepted Epic 8 closure deferrals — 2026-08-18"), 2026-09-06
archived: 2026-10-13

### DW-96: Resolve or supersede Story 8.6 residual review debt

status: done 2026-10-26
origin: migrated from legacy ledger ("Story 8.10 accepted Epic 8 closure deferrals — 2026-08-18"), 2026-09-06
archived: 2026-11-15

### DW-97: Complete Story 8.7 data-protection extraction

origin: migrated from legacy ledger ("Story 8.10 accepted Epic 8 closure deferrals — 2026-08-18"), 2026-09-06
location: Hexalith.Parties.Security and the Story 8.3 payload-protection row
reason: deferral_id: `8.7-data-protection-extraction` authored_by_spec: `_bmad-output/implementation-artifacts/spec-8-10-final-readiness-documentation-and-retirement-gate.md` owner: `Hexalith.EventStore payload-protection owners + Amelia (Parties Developer) + Murat (Test Architect)` exit_proof: `Deliver the G5 runtime engine and Story 8.11 closure packet at an exact approved package or root-gitlink identity; pass protected, redacted, legacy, typed-unreadable, no-leak, Art.20, Art.30, erasure certificate/report, and exercised switch-back parity before changing Story 8.7 from blocked.` rollback: `Keep Hexalith.Parties.Security, all 18 MOVE files, all 5 KEEP files, EventStorePartyPayloadProtectionAdapter, local DI selection, and the compatibility harness. If shared-provider adoption later regresses, switch back to the retained local provider and rerun the compatibility harness before forward restoration.` evidence: `_bmad-output/implementation-artifacts/story-8-3-platform-api-prerequisite-matrix.md — Payload protection engine package row; sprint-status.yaml keeps 8.7 blocked and the crypto-retention action open.`
status: open
qualification_2026_11_26: The selected EventStore revision still has Story 8.11 G5 approval in backlog. At the evaluated EventStore 5.4.0 package default, Parties Story 8.7 stays blocked. See [the prerequisite recheck](spec-dw-97-g5-prerequisite-recheck.md) for the checked identities and retained rollback inventory.
qualification_2026_11_27: Re-qualified on cohort adoption commit `2d52234a` (`Platform v2.9.0` / `Builds v6.9.1`, which bumped `HexalithEventStoreVersion` from `5.5.2` to `5.6.0`; `references/Hexalith.EventStore` `5484fae6c284cd8fe70b51bf921c5b31509b6c27`, `v5.6.0-67-g5484fae6c`; Parties baseline `869bd043`). Neither EventStore `5.5.2` nor `5.6.0` packs or publishes `Hexalith.EventStore.PayloadProtection*`, `ServiceCollectionExtensions.cs` still defaults to `NoOpEventPayloadProtectionService`, `PayloadProtectionServiceCollectionExtensions.cs` still refuses `Enabled == true`, and EventStore `8-6`/`8-7` remain `in-progress` with `8-8`–`8-11` in `backlog` (I2/I19a approval still `Pending`). All 32/32 Story 8.3 G5 structural checks matched, all 24 local security files remain intact, and Release `Hexalith.Parties.Security.Tests` passed 334/334 on EventStore `5.6.0` (including 19/19 `CryptoKeyManagementCompatibilityHarnessTests` covering `EventStorePartyPayloadProtectionAdapter`). Matrix G5 remains `needs-additive-api`, Story 8.7 remains `blocked`, and DW-97 remains `open`. See `story-8-3-platform-api-prerequisite-matrix.md#story-87-g5-prerequisite-recheck--2026-11-27`, `8-7-data-protection-extraction.md`, and `spec-dw-58-97-99-100-168-hardening.md`.
qualification_2026_12_01: Re-qualified at Parties `89323c5181fdd11fb1a490c22e4f492cc84bf501`. Committed EventStore gitlink `40bd77cb897df63c0d5ef635d762162e9e20a941` (`v5.8.0-25-g40bd77cb8`) now diverges from default Release package `HexalithEventStoreVersion=5.6.0`. Neither identity packs or publishes `Hexalith.EventStore.PayloadProtection*`; Server still registers `NoOpEventPayloadProtectionService`; `Enabled == true` still refuses admission; EventStore `8-6`/`8-7` remain `in-progress` with `8-8`–`8-11` in `backlog` (I2/I19a still `Pending`). All 32/32 G5 structural checks matched, all 24 local security files plus harness and DI remain byte-identical to `869bd043`, and Release `Hexalith.Parties.Security.Tests` passed 334/334 on package `5.6.0` (19/19 harness). Matrix G5 remains `needs-additive-api`, Story 8.7 remains `blocked`, and DW-97 remains `open`. See `story-8-3-platform-api-prerequisite-matrix.md#story-87-g5-prerequisite-recheck--2026-12-01`, `8-7-data-protection-extraction.md`, and `tests/story-8-7-g5-2026-12-01/README.md`.
qualification_2026_12_01_72f56708: Re-qualified at Parties `b4e70e8103907af867eecbceba385030e798ba85` after fast-forwarding and staging `references/Hexalith.EventStore` (clean checkout, no nested submodules initialized) to `origin/main` `72f56708a3e5697456453e0a2a8324e30b0cdbb2` (`v5.8.0-29-g72f56708a`) and updating `HexalithEventStoreVersion` to the latest published `5.8.0` (matching Builds default catalog `5.8.0`). Neither package `5.8.0` nor checkout `72f56708a` packs or publishes `Hexalith.EventStore.PayloadProtection*`; Server still registers `NoOpEventPayloadProtectionService`; `Enabled == true` still refuses admission; EventStore `8-6`/`8-7` remain `in-progress` with `8-8`–`8-11` in `backlog` (no `8-11-g5-evidence-and-approval-closure.md`; I2/I19a still `Pending`). All 32/32 G5 structural checks matched, all 24 local security files plus harness and DI remain byte-identical to `869bd043`, and Release `Hexalith.Parties.Security.Tests` passed 334/334 (19/19 harness) credited strictly to package `5.8.0` (source selectors empty in Release and Debug; executable tests not credited to gitlink `72f56708a`). Matrix G5 remains `needs-additive-api`, Story 8.7 remains `blocked`, and DW-97 remains `open`. See `story-8-3-platform-api-prerequisite-matrix.md#story-87-g5-prerequisite-recheck--2026-12-01-eventstore-72f56708a`, `8-7-data-protection-extraction.md`, and `tests/story-8-7-g5-2026-12-01-72f56708/README.md`.
qualification_2026_12_01_d118c1f86: The committed EventStore selection `d118c1f86b53b1bc723fcecb7107335b993f5951` still lacks an approved G5 provider. EventStore 8.11 remains in backlog. Parties 8.7 stays blocked and DW-97 stays open. [Current revalidation](8-7-data-protection-extraction.md#current-gate-revalidation--2026-12-01-eventstore-d118c1f86).

### DW-98: Complete Story 8.8 runtime-boundary cleanup

origin: migrated from legacy ledger ("Story 8.10 accepted Epic 8 closure deferrals — 2026-08-18"), 2026-09-06
location: Parties runtime boundaries, AppHost, and Story 8.3 prerequisite matrix
reason: deferral_id: `8.8-runtime-boundary-cleanup` authored_by_spec: `_bmad-output/implementation-artifacts/spec-8-10-final-readiness-documentation-and-retirement-gate.md` owner: `Hexalith.EventStore, Hexalith.Commons, Hexalith.FrontComposer, Builds, platform-AppHost owners + Amelia (Parties Developer) + Murat (Test Architect)` exit_proof: `Deliver and approve exact identities plus producer/consumer parity for G1/G2 degraded response and DAPR health, G6 envelopes/freshness, G7/G9 claims and identifiers, G8 security/typed-client/integrated topology, and G11 MCP/deep-link/capability helpers; exercise switch-back before deleting Parties-local paths or retiring the AppHost.` rollback: `Keep the Parties degraded middleware and health checks, Authentication project, typed clients, MCP context forwarding and five tools, AdminPortal links/probes, build selectors, and Parties AppHost. Revert each future adoption slice independently to these retained paths.` evidence: `_bmad-output/implementation-artifacts/story-8-3-platform-api-prerequisite-matrix.md — EventStore degraded response, client envelopes, tenant claims, Aspire publish helpers, MCP/deep-link/search, Commons HTTP, and Builds rows; sprint-status.yaml keeps 8.8 blocked.`
status: open
recovery_batch_2026_11_23: The retained degraded-response middleware preserves a downstream response that has already sent its headers. Its wire-level checks cover started 5xx responses and the degraded headers on successful reads. This qualifies the retained runtime behavior. Shared-runtime adoption and switch-back require separate evidence. See `spec-ten-deferred-recovery-and-runtime-checks.md`.

qualification_2026_11_27: Story 8.8 remains blocked on Story 8.7, shared runtime replacement parity and switch-back, integrated topology/publish acceptance, and the McpCli retirement gates. At Parties `37f23c6e52dc2f3b730b639f3487acd4b59108a6`, cohort adoption `2d52234ae52f64266ea257baf9e66030841df942` selects EventStore `5.6.0` / root `5484fae6c284cd8fe70b51bf921c5b31509b6c27`, Tenants `8.1.1` / root `d58f24d8d6909d7498ecec34955e7f17720c1ba0`, Platform `v2.9.0` / `a670a4c51d76f63f3142e38f02542a246e1926fb`, Builds `v6.9.1` / `91cb7cba990ffdf82930f9bf8cb68aef41baba76`, and McpCli Abstractions `3.0.0` / root `bb11083c084b926e80aebb09ba42366284e4a405`. The [Story 8.3 recheck](story-8-3-platform-api-prerequisite-matrix.md#story-88-runtime-boundary-recheck--2026-11-27) records package provenance and the G1/G2, G7/G9, G8, Builds and MCP dispositions. The [Story 8.8 retained-suite receipt](8-8-client-mcp-apphost-build-and-deploy-cleanup.md#runtime-boundary-requalification--2026-11-27) records current verification. DW-98 remains open.
qualification_2026_12_01: Revalidated at Parties `761655e80c89334f97defccf92e5a9ea40c63d9b` (Option A: zero edits to production code, package pins, build config, or submodule gitlinks). All 11 root `.gitmodules` submodules match `HEAD` with clean checkouts and zero nested submodules (`EventStore 72f56708a`, `Builds 6d560cb3`, `Commons 15c616ed`, `FrontComposer b75bcdf5`, `McpCli 4dea2534`, `Memories 85b44f31`, `Platform e1be7961`, `PolymorphicSerializations 225b7ddf`, `Tenants a8a1c272`, `AI.Tools cf31b84d`, `CiCd 1a324ddd`). Release package-mode evaluation selects `EventStore 5.8.0`, `Commons 3.0.4`, `Tenants 8.1.1`, `FrontComposer 6.2.0`, `Memories 4.1.4`, `McpCli 5.0.1`, `Aspire 17.0.0`, and `hexalith-module 6.9.1` with empty `*FromSource` selectors. Upstream gates remain closed: G5/Story 8.7 `blocked`, G1/G2/G6/G7-G9/G8-A-B-C/G11-A-B-C `needs-additive-api`, all 9 I20 entries `Pending`, `McpCli` `PS05` `retirement-blocked` (SM-3 `2027-02-05`), `Commons.Http` unbounded `ReadAsStreamAsync`->`JsonDocument.ParseAsync` + `Guid.TryParse`, and `Builds` parity deltas (`Hexalith.Build.props` lacks local probes/cohort defines/`ContainerProvenance.targets` import; `Props/ContainerProvenance.targets` omits `ValidateContainerProvenanceInputs` SHA/SemVer/tag/HTTPS-URL rules; `Props/Logging.Build.targets` removes `Microsoft.Extensions.Logging.Generators`, opposite of Parties removing `Microsoft.Gen.Logging`). Default `Hexalith.Parties.Standalone.slnx` Release build fails in `RuntimeArtifacts:8` (`'$(HexalithSourceMappingMode)' != 'package'`) -> `references/Hexalith.Tenants/Directory.Build.targets(53,5)` because `Builds` defaults `HexalithMcpCliVersion=5.0.1` while `Tenants` requires `5.0.0`; passing `-p:HexalithSourceMappingMode=package` builds the full `Standalone.slnx` cleanly (`0` warnings, `0` errors, evaluating `HexalithCommonsVersion=3.0.5` vs `3.0.4` default). On the exact default cohort (`Commons 3.0.4`), all 7 retained test projects plus `src/Hexalith.Parties.AppHost` built cleanly (`0` warnings, `0` errors) and passed direct xUnit v3 Release runs (`1,263/1,263`, `0` failed, `0` skipped: Server `315`, Mcp `94`, Aspire `9`, Client `347`, Authentication `12`, AdminPortal `362`, HealthChecks `124`), credited strictly to pinned packages. Story 8.8 remains `blocked`, `DW-98` remains `open`, and `epic-8` remains `done`. See [Story 8.3 recheck](story-8-3-platform-api-prerequisite-matrix.md#story-88-runtime-boundary-recheck--2026-12-01), [Story 8.8 receipt](8-8-client-mcp-apphost-build-and-deploy-cleanup.md#runtime-boundary-requalification--2026-12-01), and `tests/story-8-8-2026-12-01-761655e8/README.md`.
qualification_2026_12_01_3ec2ac29: Post-sync revalidation at Parties `3ec2ac29d6dc78e4d25e706e964176ae071a8f8b` (Option A: zero submodule edits or retained Story 8.8 file changes; all 11 clean root submodules match `HEAD` with zero nested submodules; 8 synced: `Builds a22f775d`, `CiCd 6eb831c7`, `EventStore d118c1f86`, `FrontComposer 51e91eb6`, `McpCli 07b52cd0`, `Memories 782660b4`, `Platform 1fe5be5e`, `Tenants e45bffcc`). Aligned `Directory.Packages.props:27` `HexalithMcpCliVersion` `5.0.0 -> 5.0.2` and regression tests (`StandaloneSolutionTests.cs`, `AspireRuntimePreparationTests.cs:720,743,765`, `PackageCatalogFallbackTests.cs:18`). All upstream Story 8.8 deletion gates (G5/8.7, G1/G2, G6, G7/G9, G8-A/B/C, G11-A/B/C & PS05, Commons HTTP, Builds parity) remain closed and all 22 retained local files remain byte-identical. Package-mode `Standalone.slnx` Release build passed `0/0`; default `Standalone.slnx` Release build passed `Tenants` (`e45bffcc`) `5.0.2` guard and stopped solely at upstream `Memories` `782660b4` `references/Hexalith.Memories/src/Hexalith.Memories.Server/Hosting/MemoriesServerServiceCollectionExtensions.cs(393,39): error CS0103: The name 'RedisClusterTopologyReader' does not exist in the current context` under `MemoriesPublishedHostedTestProfile=true`. Direct xUnit v3 Release suites passed `1,703/1,703` (`0` failed, `0` skipped) on both package-mode and default-cohort builds (`McpCli 5.0.2`), and the 11 packed `.nupkg` artifacts built on the `McpCli 5.0.2` cohort (`Commons 3.0.4`, `0.0.0-g12-verify`) passed the G12 pack/validate/consumer scripts (`ClientConsumer` and `PortalConsumer` `0/0`) while `ContractsPackageTests` verified `Hexalith.McpCli.Abstractions` in the fresh-pack `.nuspec`. Story 8.8 and Story 8.7 stay `blocked`, `DW-98` stays `open`, and `epic-8` stays `done`. See [Story 8.3 3ec2ac29 recheck](story-8-3-platform-api-prerequisite-matrix.md#story-88-post-sync-cohort-alignment-and-recheck--2026-12-01-3ec2ac29), [Story 8.8 3ec2ac29 receipt](8-8-client-mcp-apphost-build-and-deploy-cleanup.md#post-sync-cohort-alignment-and-revalidation--2026-12-01-3ec2ac29), and `tests/test-summary.md`.
qualification_2026_12_01_74e9b5a1: Completed adoption of `74e9b5a171d377464d307eb0fb9fc284f96cc840` (`hexalith.builds.module.cli` `6.12.4`, `Platform` `v2.16.0@2fb7672e5568d8031a50e462ae0e38b9e8f7ecf6`, `Builds` `v6.12.1@dd4b4864bc44cdde05e9273b1654eeaef56befde`) and concurrent `HEAD` `edef0bc0cc4fd286858605d79496de1e3752a316` (package-mode catalog deferral), and closed Parties-owned deferrals `VG-1` (G12 `HexalithMcpCliVersion`/`Hexalith.McpCli.Abstractions` validation in packaging/release/consumer scripts + C#/Python tests) and `BH-12` (`.gitattributes` CRLF rule for `sprint-status.yaml`). All 11 clean root submodules match `HEAD` with zero nested submodules and all 22 retained Story 8.8 local files remain intact. `AppHostTenantsTopologyTests` + `DocumentationFitnessTests` (`35/35`), `gitlink-rc-gate.sh` (`--worktree` + `--push-range d32170d8...`), `check-no-warning-override.sh`, plain `git diff --check`, package-mode `Standalone.slnx` Release build (`0/0`), Python `consumer_validation_cases.py` (`8/8`), direct xUnit v3 Release suites (`Ci.Tests` `284`, `Parties.Tests` fitness/catalog `46` + `HealthChecks` `124`, `Contracts` `271`, `Mcp` `94`, `Client` `347`, `Server` `315`, `AdminPortal` `357` package-mode / `362` default-cohort, `Authentication` `12`, `Aspire` `9`, `ConsumerPortal` `129` package-mode / `141` default-cohort), and default-cohort 11-package G12 pack/validate/consumer scripts all passed (`0` failures, `0` skips); default `Standalone.slnx` Release build passes `Tenants` `5.0.2` and stops solely at upstream `Memories` `782660b4` `CS0103` (`RedisClusterTopologyReader`). All upstream Story 8.8 deletion gates remain closed; Story 8.8 and Story 8.7 stay `blocked`, `DW-98` stays `open`, and `epic-8` stays `done`. See [Story 8.3 74e9b5a1/edef0bc0 recheck](story-8-3-platform-api-prerequisite-matrix.md#story-88-platform-v2160--builds-v6121--cli-6124-adoption-and-recheck--2026-12-01-74e9b5a1--edef0bc0), [Story 8.8 74e9b5a1/edef0bc0 receipt](8-8-client-mcp-apphost-build-and-deploy-cleanup.md#platform-v2160--builds-v6121--cli-6124-adoption-g12-mcpcli-hardening-and-revalidation--2026-12-01-74e9b5a1--edef0bc0), and `tests/test-summary.md`.

### DW-99: Complete Story 8.9 FrontComposer UI consolidation

origin: migrated from legacy ledger ("Story 8.10 accepted Epic 8 closure deferrals — 2026-08-18"), 2026-09-06
location: Parties UI RCLs and FrontComposer Contracts.UI/Shell
reason: deferral_id: `8.9-frontcomposer-ui-consolidation` activated_by_spec: `_bmad-output/implementation-artifacts/spec-8-10-final-readiness-documentation-and-retirement-gate.md` activation_authority: `_bmad-output/planning-artifacts/sprint-change-proposal-2026-08-19-story-8-10-frontcomposer-shell-slice-backfill.md` delivered_slices: `G4 work package F only (shell skip links and role="main"/role="navigation" landmarks), adopted 2026-08-18 at FrontComposer root gitlink 7a337a21d4ba261bf27aeb3feedde47789f0160a; amended to 5cbc5583 on 2026-09-05/06, f0c3b6fd on 2026-09-07, b0ad2fb6 on 2026-09-13, and bf40099f in Round 6 (2026-10-04), then 374bb833 by the explicit 2026-10-04 three-pin approval (superseded). Current 2cc8dd3a3ac76c03f5ea6f6f92e65829306db470 (v4.5.0-121-g2cc8dd3a) was approved by Administrator / jpiquot later on 2026-10-04 by the working-tree decision, committed in Parties 2f6157d3, and kept in the 2026-10-05 final set; identity selection does not certify parity. Source-only FrontComposerRouteOptions / FcModuleLandingPage routing was adopted in 37f1d04b; package 4.5.0 lacks both. Commit 47e2da32 gates the route options behind source mode (DW-124 resolved 2026-10-05), and DW-139 owns the package-mode release/catalog proof. Parity counts only for receipts rerun at the 2026-10-05 final set. Work packages A-E remain undelivered and Story 8.9 stays blocked. App-owned focus-visible CSS isolation was repaired; I13 remains undischarged until Playwright focuses a content control (DW-111, accepted as a named deferral on 2026-10-05).` owner: `Hexalith.FrontComposer Contracts.UI/Shell owners + Sally (UX Designer) + Amelia (Parties Developer) + Murat (Test Architect)` exit_proof: `Deliver the complete G4 primitive set at an exact approved FrontComposer identity and pass producer bUnit plus Parties bUnit/Playwright parity for picker semantics, freshness/live regions, safe downloads, typed-name confirmation, skip links, forced colors, reduced motion, focus, and GDPR copy before changing Story 8.9 from blocked.` rollback: `Keep the Parties picker, freshness/status regions, download helpers, typed erasure confirmation, optimistic reconciliation, portal components, and current Fluent 2 styling until each replacement slice proves parity; revert a failed slice independently. The delivered shell slice rolls back by restoring the Parties-owned skip links, #parties-main-content, and #parties-app-navigation from the parent of superproject commit 2b63ab9 and pinning FrontComposer back to 97f44c499e83a0ffbf054febd0aab384054ea39e; that revert reinstates the duplicate skip-link strict-locator ambiguity the slice resolved, so it must be paired with a Playwright rerun.` evidence: `_bmad-output/implementation-artifacts/story-8-3-platform-api-prerequisite-matrix.md — FrontComposer UI primitives row; sprint-status.yaml keeps 8.9 blocked; tests/Hexalith.Parties.UI.Tests/MainLayoutAccessibilityTests.cs and _bmad-output/implementation-artifacts/tests/test-summary.md record the 2026-08-18 shell-slice adoption.`
status: open
hardening_2026_11_27: Aligned `StatusLiveRegion.razor`, `DataFreshnessIndicator.razor.cs`, `FreshnessStatus.razor`, and `PartyGdprOperationsPanel.razor` (`SharedDestructiveDialogType`, keeping `ExportAsync` download resolution intact) to check `FcOptimisticReconciler` via `IServiceProviderIsService` instead of calling `GetService(typeof(IFcBrowserDownloadService))`. FrontComposer 6.1.0 bUnit tests across `UI.Tests` (476/476), `ConsumerPortal.Tests` (140/140), and `AdminPortal.Tests` (360/360) verify both download-only registration (staying on local markup without resolving a throwing `IFcBrowserDownloadService` factory) and `AddFrontComposerFeedback()` shared activation on all four surfaces. Story 8.9 remains blocked on full G4 primitive/owner acceptance; DW-99 remains open. See `spec-dw-58-97-99-100-168-hardening.md`.

verification_followthrough_2026_11_27: Shared feedback rendered all four component surfaces with zero resolutions of a throwing downloader. Admin download-only registration retained local erasure confirmation and exported the original bytes through the registered downloader. Release Admin Portal (362), Consumer Portal (141) and UI (487) passed. Story 8.9 and the broader G4 acceptance remain open.

### DW-100: Adopt FrontComposer per-record freshness, live-region, and optimistic-reconciliation primitives after G4-B/C delivery

origin: migrated from legacy ledger ("Story 8.10 accepted Epic 8 closure deferrals — 2026-08-18"), 2026-09-06
location: Parties UI state components and FrontComposer G4-B/C primitives
source_spec: `_bmad-output/implementation-artifacts/spec-8-9-ui-frontcomposer-and-fluent-consolidation.md`
reason: This independently shippable UI-state slice was split from Story 8.9 after its hardened draft exceeded the 1,600-token workflow limit.
status: open

implementation_2026_10_27: FrontComposer now supplies transport-neutral record freshness, polite/assertive/none live regions and callback-based reconciliation. Parties retains its wire/status mapping and polling/subscription adapters. Source parity uses actual shared registration; production adoption remains gated on named owner acceptance and publication. Qualification and remaining gates: `tests/five-frontcomposer-ui-deferred-items-2026-10-27/README.md`. Status stays open; this batch does not promote G4 or Story 8.9.

adoption_2026_10_28: The opt-in 4.7.1 package now supplies actual shared freshness and polite/assertive/none live regions while preserving Parties labels, freshness mapping and unregistered local rollback. Registered package services continue to use corrected local reconciliation: readiness precedes dispatch, early confirmations wait for acceptance, cancellation drains work and completion occurs once. The package lacks the newer registration-readiness contract, so fixed shared-reconciler publication/adoption remains open. Package parity does not qualify the current source graph or all G4-B/C. Evidence: `tests/five-published-frontcomposer-adoption-2026-10-28/README.md` (UI 445/445, Admin 327/327, Consumer 85/85 and browser 68/68, zero skips/retries).

source_integration_2026_10_30: Corrected shared reconciliation now accepts caller-owned read witnesses, configured retry clocks/intervals and durable connection generations; Parties maps these source capabilities. Missing witnesses cannot complete the Parties path. Retained/shared linked-source lanes independently pass the five-item matrix. No package or version selection changed; selected FrontComposer 4.7.1 retains local orchestration and selected EventStore packages retain their legacy uncancellable transport APIs.
remaining_gate_2026_10_30: Publish and explicitly adopt exact compatible FrontComposer and EventStore transport packages, qualify actual package/runtime composition and obtain named owner acceptance before claiming complete shared-reconciler adoption or bounded teardown in the default package graph. Full source mapping currently refuses HXW009; Parties UI build refuses missing catalog APIs. These gates remain open and are not discharged by the diagnostic harness.
verification_2026_10_30: `spec-five-causal-reconciliation-deferred-items.md`; `tests/five-causal-reconciliation-2026-10-30/README.md`.


adoption_2026_11_03: The already selected FrontComposer 4.7.5 and EventStore 4.0.4 cohorts now enable the existing shared readiness/witness/retry/generation and cancellation branches. Registered execution is checked inside the actual producer assembly; unregistered and older-package local rollback remains available. Source callback draining and acknowledged membership are separately qualified owner worktree changes, not features invented for the existing 4.0.4 package. No dependency selection changed. Named owner acceptance and transport publication/adoption remain open; G4/Story 8.9 are not promoted. Evidence: `tests/five-subscription-and-package-adoption-2026-11-03/`.

adoption_2026_11_15: Exact FrontComposer 6.0.0 now enables the existing shared UI and readiness/witness/retry/generation branches. The actual producer implementation and unregistered local rollback execute within the 465 passing UI controls, with 359 Admin and 99 Consumer controls. Exact EventStore 5.1.0 transport controls require physical recovery after uncertain legacy RPC cancellation; older admitted transport retains its original connection/generation assertions. Both verify revoked callbacks and unrelated subscriber survival. No dependency/default version property changed.
remaining_gate_2026_11_15: Named owner acceptance, production composition/deployment and complete G4/Story 8.9 acceptance remain open. Local exact-package qualification cannot supply owner approval or deployed guarantees.
verification_2026_11_15: `tests/five-current-package-capability-deferrals-2026-11-15/` distinguishes current-package, older-default and source-host evidence.

qualification_released_catalog_2026_11_21: The released FrontComposer 6.0.1 and EventStore 5.4.0 UI suite passes 465 controls, including registered shared reconciliation, fallback, freshness, live regions and real SignalR membership recovery. Production composition and named owner acceptance remain open. See `spec-five-released-catalog-deferrals.md`.

followup_released_catalog_2026_11_21: The maintained runner passes all 465 UI controls, including shared and fallback freshness, live regions, optimistic reconciliation and SignalR membership recovery. Production composition and named owner acceptance remain open. See `spec-reproduce-five-released-catalog-deferrals.md`.

qualification_2026_11_23: The catalog check now requires both reconciliation registrations, freshness and live-region behavior, fallback polling, and reconnection through the production transport adapter. See `spec-verify-five-deferred-behaviors.md` for the released-package run and remaining gates.
recovery_batch_2026_11_23: The public embedded UI module and the standalone host now honor the same shared-primitives setting. Registration tests exercise enabled, disabled and absent configuration. Deployment and named owner acceptance remain open. See `spec-ten-deferred-recovery-and-runtime-checks.md`.

authority_recovery_2026_11_23: The profile editor retains accepted values when the first readback is stale or returns earlier details. A current match confirms the save. Erasure and profile changes take precedence. See `spec-five-deferred-authority-and-recovery-fixes.md`.
recovery_evidence_followup_2026_11_23: An inconclusive first profile readback schedules one further read. A matching current read confirms the accepted save and preserves any newer form edits. See `spec-five-deferred-recovery-evidence-followups.md`.

recovery_integrity_2026_11_23: A stale same-profile acceptance payload preserves submitted editable details and the read-only fields returned by the acceptance response. Erasure and replacement retain precedence. See `spec-five-deferred-recovery-integrity-checks.md`.

recovery_followthrough_2026_11_23: The form reopens on acceptance and an exceptional first readback gets the same bounded retry as an inconclusive response. An unchanged repeat submit cannot interrupt the accepted readback or duplicate the update. A current match confirms the single save while preserving a newer draft. Disposal cancels observation. Production composition and named owner acceptance remain open. See `spec-five-deferred-recovery-followthrough.md`.

recovery_evidence_2026_11_26: The FrontComposer 6.0.1 package tests exercise the actual shared live region and the unregistered markup for loading, saving, accepted and confirmed saves. Each renders one polite status. A download-only registration uses the local status. The shared Chromium profile route passed. Production composition and named owner acceptance remain open. See `spec-dw-50-58-82-100-168-recovery-evidence.md`.

continuity_verification_2026_11_27: `EditMyProfilePage` now keeps one polite live region permanently mounted across loading, ready (current and non-current freshness), saving, accepted, confirmed, degraded and load-failure states without swapping `<FreshnessStatus>` in or out. FrontComposer 6.1.0 bUnit checks verify single-source polite markup, in-place text-only header DOM diffs (for both shared feedback enabled and disabled) and identical `DynamicComponent`/`FcLiveRegion` component identity (`ConsumerPortal.Tests` 138/138, `UI.Tests` 465/465). Playwright Chromium checks (`test:ui` 81/81, `consumer-portal-routes.spec.ts` 33/33) use a `MutationObserver` (childList + `role`/`aria-live` attributes) and handle identity check to verify zero `[role="status"]` node swaps across `/me/edit` save and validation alerts. Production composition and named owner acceptance remain open. See `spec-dw-50-58-82-100-168-continuity-and-verification.md`.

freshness_styling_and_loading_continuity_2026_11_27: Restored non-live `.hx-parties-profile__freshness-dot` (`aria-hidden="true"`, hidden outside freshness display) and `--current`/`--last-known` indicator parity in `EditMyProfilePage.razor` and scoped Fluent-token rules in `EditMyProfilePage.razor.css` (including forced-colors specificity parity) without mounting `<FreshnessStatus>` or a second live region (`AccessibilityStyleGuardTests` and `ConsumerPortalPackagingTests` pass; `ConsumerPortal.Tests` 140/140 verify `loading -> ready -> saving -> accepted -> confirmed`, `UI.Tests` 477/477). Added a test-only interactive E2E load gate (`PartiesAdminPortalE2eFixture`) and extended `tests/e2e/specs/consumer-portal-routes.spec.ts` so `observeProfileLiveRegion` verifies zero `[role="status"]` DOM node swaps and zero `role`/`aria-live` attribute mutations across `loading -> ready` and `ready -> saved` in Chromium (`test:ui` 82/82). Production composition and named owner acceptance remain open. See `spec-dw-58-97-99-100-168-hardening.md`.

verification_followthrough_2026_11_27: Chromium observed ready, Saving... and Saved on one status node with stable role and aria-live. Current and last-known dots were visible, non-live and resolved fill and border to CanvasText in forced colors on both profile routes. Production composition and owner approval remain open.

### DW-101: Consolidate Admin and Consumer exports onto the approved FrontComposer browser-download service after G4-D delivery

status: done 2026-10-28
origin: migrated from legacy ledger ("Story 8.10 accepted Epic 8 closure deferrals — 2026-08-18"), 2026-09-06
source_spec: `_bmad-output/implementation-artifacts/spec-8-9-ui-frontcomposer-and-fluent-consolidation.md`
archived: 2026-11-15

### DW-102: Adopt the FrontComposer typed-name destructive confirmation mode for Admin erasure after G4-E delivery

status: done 2026-10-28
origin: migrated from legacy ledger ("Story 8.10 accepted Epic 8 closure deferrals — 2026-08-18"), 2026-09-06
source_spec: `_bmad-output/implementation-artifacts/spec-8-9-ui-frontcomposer-and-fluent-consolidation.md`
archived: 2026-11-15

### DW-103: Complete Fluent UI V5 and Fluent 2 styling and accordion conformance across all Parties UI RCLs

status: done 2026-10-23
origin: migrated from legacy ledger ("Story 8.10 accepted Epic 8 closure deferrals — 2026-08-18"), 2026-09-06
source_spec: `_bmad-output/implementation-artifacts/spec-8-9-ui-frontcomposer-and-fluent-consolidation.md`
archived: 2026-10-25

### DW-104: Delete the retained local crypto and key-management engine and reconcile published Parties security APIs after shared-provider adoption proves parity and rollback

origin: migrated from legacy ledger ("Story 8.10 accepted Epic 8 closure deferrals — 2026-08-18"), 2026-09-06
location: Hexalith.Parties.Security and published Parties security APIs
source_spec: `_bmad-output/implementation-artifacts/spec-8-7-data-protection-extraction.md`
reason: This destructive cleanup is independently shippable and was split from Story 8.7 after its hardened draft exceeded the 1,600-token workflow limit.
status: open

### DW-105: Make the parties-ui release container stay healthy in Development so the shared OCI smoke can finish and GitHub Release assets attach.

status: done 2026-10-22
origin: migrated from legacy ledger ("Story 8.10 accepted Epic 8 closure deferrals — 2026-08-18"), 2026-09-06
source_spec: `_bmad-output/implementation-artifacts/spec-update-latest-hexalith-packages.md`
archived: 2026-10-25

### DW-106: Execute the Release verify-source bash with a fake gh/GITHUB_OUTPUT harness the way EventStore does.

status: done 2026-10-21
origin: migrated from legacy ledger ("Story 8.10 accepted Epic 8 closure deferrals — 2026-08-18"), 2026-09-06
source_spec: `_bmad-output/implementation-artifacts/spec-update-latest-hexalith-packages.md`
archived: 2026-10-25

### DW-107: Add MSBuild/PublishContainer proof for rebound OCI created labels and reject impossible RFC 3339 calendar days.

status: done 2026-10-25
origin: migrated from legacy ledger ("Story 8.10 accepted Epic 8 closure deferrals — 2026-08-18"), 2026-09-06
source_spec: `_bmad-output/implementation-artifacts/spec-update-latest-hexalith-packages.md`
archived: 2026-11-15

### DW-108: Align diagnostic source gitlinks to the published nuget.org tags selected by the Builds catalog.

status: done 2026-09-07
origin: migrated from legacy ledger ("Story 8.10 accepted Epic 8 closure deferrals — 2026-08-18"), 2026-09-06
source_spec: `_bmad-output/implementation-artifacts/spec-update-latest-hexalith-packages.md`
archived: 2026-10-13

### DW-109: Cover ordinary main pushes with the root-gitlink RC sign-off gate, and pin Tenants/Memories identities.

status: done 2026-10-22
origin: code review of spec-8-10-final-readiness-documentation-and-retirement-gate (2026-09-06)
source_spec: `_bmad-output/implementation-artifacts/spec-8-10-final-readiness-documentation-and-retirement-gate.md`
archived: 2026-10-25

### DW-110: Verify validate-publication-preflight.sh's commitlint-proof path is only ever reachable through an authorized bypass.

status: done 2026-09-06
origin: code review of spec-8-10-final-readiness-documentation-and-retirement-gate (2026-09-06)
source_spec: `_bmad-output/implementation-artifacts/spec-8-10-final-readiness-documentation-and-retirement-gate.md`
archived: 2026-10-13

### DW-111: Observe app-owned content focus and reduced-motion CSS at runtime, not as source greps.

status: done 2026-10-21
origin: code review of spec-8-10-final-readiness-documentation-and-retirement-gate.md (2026-09-06)
source_spec: `_bmad-output/implementation-artifacts/spec-8-10-final-readiness-documentation-and-retirement-gate.md`
archived: 2026-10-25

### DW-112: Hide or retarget Skip to navigation when FrontComposer unmounts `#fc-nav` on compact viewports.

status: done 2026-10-28
origin: code review of spec-8-10-final-readiness-documentation-and-retirement-gate.md (2026-09-06)
source_spec: `_bmad-output/implementation-artifacts/spec-8-10-final-readiness-documentation-and-retirement-gate.md`
archived: 2026-11-15

### DW-113: Parse only the first complete JSON object from MSBuild `-getProperty/-getItem` stdout.

status: done 2026-10-21
origin: code review of spec-8-10-final-readiness-documentation-and-retirement-gate.md (2026-09-06)
source_spec: `_bmad-output/implementation-artifacts/spec-8-10-final-readiness-documentation-and-retirement-gate.md`
archived: 2026-10-25

### DW-114: Retire resolved Epic 8 closure deferrals from the accepted-wait set.

status: done 2026-10-21
origin: migrated from legacy ledger ("Deferred from: code review of spec-8-10-final-readiness-documentation-and-retirement-gate.md (2026-09-06)"), 2026-09-07
source_spec: `_bmad-output/implementation-artifacts/spec-update-all-packages-and-submodules.md`
archived: 2026-10-25

### DW-115: Reconcile the README SDK prerequisite with global.json.

status: done 2026-10-04
origin: migrated from legacy ledger ("Deferred from: code review of spec-8-10-final-readiness-documentation-and-retirement-gate.md (2026-09-06)"), 2026-09-07
source_spec: `_bmad-output/implementation-artifacts/spec-update-all-packages-and-submodules.md`
archived: 2026-10-13

### DW-116: Prove a FrontComposer RCL static asset is served in source mode.

status: done 2026-10-23
origin: migrated from legacy ledger ("Deferred from: code review of spec-8-10-final-readiness-documentation-and-retirement-gate.md (2026-09-06)"), 2026-09-07
source_spec: `_bmad-output/implementation-artifacts/spec-update-all-packages-and-submodules.md`
archived: 2026-10-25

### DW-117: Resolve the Fluent UI package root through NuGet and MSBuild configuration.

status: done 2026-10-21
origin: migrated from legacy ledger ("Deferred from: code review of spec-8-10-final-readiness-documentation-and-retirement-gate.md (2026-09-06)"), 2026-09-07
source_spec: `_bmad-output/implementation-artifacts/spec-update-all-packages-and-submodules.md`
archived: 2026-10-25

### DW-118: Make Playwright web-server ownership deterministic and test its environment matrix.

status: done 2026-10-21
origin: migrated from legacy ledger ("Deferred from: code review of spec-8-10-final-readiness-documentation-and-retirement-gate.md (2026-09-06)"), 2026-09-07
source_spec: `_bmad-output/implementation-artifacts/spec-update-all-packages-and-submodules.md`
archived: 2026-10-25

### DW-119: RecordConsentValidator does not guard LawfulBasis with IsInEnum and RevokeConsentValidator leaves Reason unbounded, unlike every sibling command validator.

status: done 2026-10-16
origin: spec-deferred 5a330376d9e2
source_spec: `spec-safe-consent-identifiers.md`
severity: medium
archived: 2026-10-21

### DW-120: The deterministic lowercased ConsentId can collide when two contact channels differ only by letter case, while the channel lookup itself is ordinal case-sensitive.

status: done 2026-10-16
origin: spec-deferred 92120d4622ad
source_spec: `spec-safe-consent-identifiers.md`
severity: medium
archived: 2026-10-21

### DW-121: The consumer portal maps the client's new ArgumentException to a generic Failed outcome while the admin portal maps it to ValidationRejected.

status: done 2026-10-17
origin: spec-deferred 637e8540aa5c
source_spec: `spec-safe-consent-identifiers.md`
archived: 2026-10-21

### DW-122: No test asserts that the production DI extension registers the consent validators, and the domain processor fails open when a validator is missing.

status: done 2026-10-16
origin: spec-deferred f8aa7466374b
source_spec: `spec-safe-consent-identifiers.md`
severity: medium
archived: 2026-10-21

### DW-123: ContactChannelNotFound and IdentifierNotFound still interpolate caller-supplied identifiers into their messages outside the two consent handlers.

status: done 2026-10-17
origin: spec-deferred 671760729b1e
source_spec: `spec-safe-consent-identifiers.md`
severity: medium
archived: 2026-10-21

### DW-124: Publish a FrontComposer Shell release carrying the module-landing route surface consumed by Parties.UI.

status: done 2026-10-05
origin: code review of spec-8-10-final-readiness-documentation-and-retirement-gate.md (2026-10-04)
source_spec: `_bmad-output/implementation-artifacts/spec-8-10-final-readiness-documentation-and-retirement-gate.md`
archived: 2026-10-13

### DW-125: Align E2E Node declarations with the supported runtime floor

status: done 2026-10-21
origin: Story 8.10 Round 6 ledger normalization (2026-10-04); preserved package-update deferral
source_spec: `_bmad-output/implementation-artifacts/spec-update-all-packages-dotnet-10-0-401-and-submodules.md`
archived: 2026-10-25

### DW-126: Reconcile the runtime-toolchain qualification packet

status: done 2026-10-28
origin: Story 8.10 Round 6 ledger normalization (2026-10-04); preserved package-update deferral
source_spec: `_bmad-output/implementation-artifacts/spec-update-all-packages-dotnet-10-0-401-and-submodules.md`
archived: 2026-11-15

### DW-127: Align ineligible identity resolver and client replies

status: done 2026-10-17
origin: Story 8.10 baseline review after three-pin approval (2026-10-04)
severity: medium
archived: 2026-10-21

### DW-146: Align server-produced Ineligible human/Unknown evidence with the public client validation contract.

status: done 2026-10-17
origin: migrated from legacy ledger (flat source_spec "_bmad-output/implementation-artifacts/spec-8-10-final-readiness-documentation-and-retirement-gate.md"; original review: Story 8.10 baseline review after three-pin approval (2026-10-04)), 2026-10-13
source_spec: `_bmad-output/implementation-artifacts/spec-8-10-final-readiness-documentation-and-retirement-gate.md`
archived: 2026-10-21

### DW-128: Validate binding command acknowledgments

status: done 2026-10-17
origin: Story 8.10 baseline review after three-pin approval (2026-10-04)
severity: medium
archived: 2026-10-21

### DW-147: Reject empty or unrelated successful HTTP objects as binding command acknowledgments.

status: done 2026-10-17
origin: migrated from legacy ledger (flat source_spec "_bmad-output/implementation-artifacts/spec-8-10-final-readiness-documentation-and-retirement-gate.md"; original review: Story 8.10 baseline review after three-pin approval (2026-10-04)), 2026-10-13
source_spec: `_bmad-output/implementation-artifacts/spec-8-10-final-readiness-documentation-and-retirement-gate.md`
archived: 2026-10-21

### DW-129: Reject ineffective identity-history snapshot protection

status: done 2026-10-17
origin: Story 8.10 baseline review after three-pin approval (2026-10-04)
severity: high
archived: 2026-10-21

### DW-148: Require identity-history snapshot protection evidence before reporting protected metadata.

status: done 2026-10-17
origin: migrated from legacy ledger (flat source_spec "_bmad-output/implementation-artifacts/spec-8-10-final-readiness-documentation-and-retirement-gate.md"; original review: Story 8.10 baseline review after three-pin approval (2026-10-04)), 2026-10-13
source_spec: `_bmad-output/implementation-artifacts/spec-8-10-final-readiness-documentation-and-retirement-gate.md`
archived: 2026-10-21

### DW-130: Qualify ordinary replay after retained-history expiry

origin: Story 8.10 baseline review after three-pin approval (2026-10-04)
location: src/Hexalith.Parties.Security/PartyPayloadProtectionService.cs:143; src/Hexalith.Parties/Domain/PartyDomainProcessor.cs:669-716
severity: high (unverified)
status: open

qualification_2026_10_28: The existing EXT-PARTIES-1 Live gate refuses before endpoint access because all twelve required live inputs are absent. No installed qualified identity-history custody binding or expiry run is supplied. Existing synthetic custody controls establish only their bounded behavior.
remaining_gate_2026_10_28: Supply the complete owner-approved installed custody/policy/restore/failure-injection bindings and qualify actual exclusive 365-day expiry, then execute ordinary profile, erasure, replay and switch-back commands and inspect persisted lifecycle continuity without expired actor values. Ordinary read denial must not authorize history skipping. Preserve independent history custody and rollback; status remains open.
verification_2026_10_28: `tests/five-data-lifecycle-qualification-2026-10-28/custody-live-gate.txt`; no continuity or expiry qualification is claimed.


### DW-149: Determine whether finite history expiry prevents ordinary Party command replay and establish value-free lifecycle continuity if needed.

origin: migrated from legacy ledger (flat source_spec "_bmad-output/implementation-artifacts/spec-8-10-final-readiness-documentation-and-retirement-gate.md"; original review: Story 8.10 baseline review after three-pin approval (2026-10-04)), 2026-10-13
location: src/Hexalith.Parties.Security/PartyPayloadProtectionService.cs:143; src/Hexalith.Parties/Domain/PartyDomainProcessor.cs:669-716
source_spec: `_bmad-output/implementation-artifacts/spec-8-10-final-readiness-documentation-and-retirement-gate.md`
reason: Blind 4: command replay unwraps every history event, but fallback catches only destroyed profile keys. A live qualified custody expiry outcome was not exercised, so harm remains unverified. Existing identity-feature paths, unchanged here. Settle by advancing an actual qualified provider beyond expiry and running profile, erasure, and replay/switch-back commands; demonstrate replayable lifecycle state without expired actor values or record the exact failure.
status: open

qualification_2026_10_28: Fresh EXT-PARTIES-1 Live execution refuses before transport on twelve missing installed-provider inputs. No provider was invented or selected, no expiry was advanced and no ordinary replay after qualified expiry was exercised.
remaining_gate_2026_10_28: Complete installed owner-approved custody acceptance and actual exclusive 365-day expiry qualification, then determine the behavior of profile, erasure, replay and switch-back commands from persisted end-state. If qualified expiry prevents ordinary replay, establish value-free lifecycle continuity without expired actor values; a generic read denial is insufficient authority. Preserve independent history custody and rollback; status remains open.
verification_2026_10_28: `tests/five-data-lifecycle-qualification-2026-10-28/`; synthetic provider receipts do not close this external gate.

recovery_boundaries_2026_11_23: In the persisted test-only custody lane, the domain processor replays ordinary profile and erasure commands with a readable identity event and fails closed after acknowledged expiry and restart. The persisted stream and ciphertext fingerprint are preserved. Installed owner-approved custody, actual expiry, value-free lifecycle continuity and deployed replay and switch-back qualification remain open. See `spec-five-deferred-recovery-boundaries.md`.

### DW-131: Validate identity fold wire representations

status: done 2026-10-21
origin: Story 8.10 baseline review after three-pin approval (2026-10-04)
severity: medium
archived: 2026-10-25

### DW-150: Reject unsupported serialization formats and metadata versions before identity source folding.

status: done 2026-10-21
origin: migrated from legacy ledger (flat source_spec "_bmad-output/implementation-artifacts/spec-8-10-final-readiness-documentation-and-retirement-gate.md"; original review: Story 8.10 baseline review after three-pin approval (2026-10-04)), 2026-10-13
source_spec: `_bmad-output/implementation-artifacts/spec-8-10-final-readiness-documentation-and-retirement-gate.md`
archived: 2026-10-25

### DW-132: Require test evidence on release validation bypass

status: done 2026-10-21
origin: Story 8.10 baseline review after three-pin approval (2026-10-04)
severity: medium
archived: 2026-10-25

### DW-151: Ensure the Commitlint-only release bypass cannot substitute for required test evidence.

status: done 2026-10-21
origin: migrated from legacy ledger (flat source_spec "_bmad-output/implementation-artifacts/spec-8-10-final-readiness-documentation-and-retirement-gate.md"; original review: Story 8.10 baseline review after three-pin approval (2026-10-04)), 2026-10-13
source_spec: `_bmad-output/implementation-artifacts/spec-8-10-final-readiness-documentation-and-retirement-gate.md`
archived: 2026-10-25

### DW-133: Exercise real Parties admission proof construction

status: done 2026-10-21
origin: Story 8.10 baseline review after three-pin approval (2026-10-04)
severity: medium
archived: 2026-10-25

### DW-152: Test real Parties identity admission scope construction rather than replacing the whole authority.

status: done 2026-10-21
origin: migrated from legacy ledger (flat source_spec "_bmad-output/implementation-artifacts/spec-8-10-final-readiness-documentation-and-retirement-gate.md"; original review: Story 8.10 baseline review after three-pin approval (2026-10-04)), 2026-10-13
source_spec: `_bmad-output/implementation-artifacts/spec-8-10-final-readiness-documentation-and-retirement-gate.md`
archived: 2026-10-25

### DW-134: Make visual regression and baseline updates executable

status: done 2026-10-21
origin: Story 8.10 baseline review after three-pin approval (2026-10-04)
severity: medium
archived: 2026-10-25

### DW-153: Provide an actual image regression baseline and an update command that updates the asserted artifact.

status: done 2026-10-21
origin: migrated from legacy ledger (flat source_spec "_bmad-output/implementation-artifacts/spec-8-10-final-readiness-documentation-and-retirement-gate.md"; original review: Story 8.10 baseline review after three-pin approval (2026-10-04)), 2026-10-13
source_spec: `_bmad-output/implementation-artifacts/spec-8-10-final-readiness-documentation-and-retirement-gate.md`
archived: 2026-10-25

### DW-135: Observe content forced-colors and reduced-motion behavior

status: done 2026-10-21
origin: Story 8.10 baseline review after three-pin approval (2026-10-04)
severity: medium
archived: 2026-10-25

### DW-154: Measure visible app-content focus and reduced-motion styles in the browser.

status: done 2026-10-21
origin: migrated from legacy ledger (flat source_spec "_bmad-output/implementation-artifacts/spec-8-10-final-readiness-documentation-and-retirement-gate.md"; original review: Story 8.10 baseline review after three-pin approval (2026-10-04)), 2026-10-13
source_spec: `_bmad-output/implementation-artifacts/spec-8-10-final-readiness-documentation-and-retirement-gate.md`
archived: 2026-10-25

### DW-136: Audit the complete shell with axe

status: done 2026-10-21
origin: Story 8.10 baseline review after three-pin approval (2026-10-04)
severity: medium
archived: 2026-10-25

### DW-155: Include navigation and skip links in the blocking accessibility scan.

status: done 2026-10-21
origin: migrated from legacy ledger (flat source_spec "_bmad-output/implementation-artifacts/spec-8-10-final-readiness-documentation-and-retirement-gate.md"; original review: Story 8.10 baseline review after three-pin approval (2026-10-04)), 2026-10-13
source_spec: `_bmad-output/implementation-artifacts/spec-8-10-final-readiness-documentation-and-retirement-gate.md`
archived: 2026-10-25

### DW-137: Verify provisioning through the registered domain processor

status: done 2026-10-21
origin: Story 8.10 baseline review after three-pin approval (2026-10-04)
severity: medium
archived: 2026-10-25

### DW-156: Add successful provisioning-envelope verification through PartyDomainProcessor with emitted events and enriched result assertions.

status: done 2026-10-21
origin: migrated from legacy ledger (flat source_spec "_bmad-output/implementation-artifacts/spec-8-10-final-readiness-documentation-and-retirement-gate.md"; original review: Story 8.10 baseline review after three-pin approval (2026-10-04)), 2026-10-13
source_spec: `_bmad-output/implementation-artifacts/spec-8-10-final-readiness-documentation-and-retirement-gate.md`
archived: 2026-10-25

### DW-138: Isolate wrong-purpose human custody rejection

status: done 2026-10-21
origin: Story 8.10 baseline review after three-pin approval (2026-10-04)
severity: medium
archived: 2026-10-25

### DW-157: Separate expired-interval and wrong-purpose client rejection cases.

status: done 2026-10-21
origin: migrated from legacy ledger (flat source_spec "_bmad-output/implementation-artifacts/spec-8-10-final-readiness-documentation-and-retirement-gate.md"; original review: Story 8.10 baseline review after three-pin approval (2026-10-04)), 2026-10-13
source_spec: `_bmad-output/implementation-artifacts/spec-8-10-final-readiness-documentation-and-retirement-gate.md`
archived: 2026-10-25

### DW-139: Wire FrontComposer reserved segments and module landing in package mode after a Shell release

status: done 2026-10-22
origin: Story 8.10 final identity reconciliation (2026-10-05); follow-up of resolved DW-124
source_spec: `_bmad-output/implementation-artifacts/spec-8-10-final-readiness-documentation-and-retirement-gate.md`
severity: low
archived: 2026-10-25

### DW-140: Classify the identity-binding and agent-provisioning commands in the Art.18 restriction inventory

status: done 2026-10-05
origin: Story 8.10 full Release test lane at the 2026-10-05 final identity set
source_spec: `_bmad-output/implementation-artifacts/spec-8-10-final-readiness-documentation-and-retirement-gate.md`
severity: medium
archived: 2026-10-13

### DW-141: Stop PartiesOverview from passing the source-only FcPageTabs.ModuleRoute parameter to packaged Shell 4.5.0

status: done 2026-10-05
origin: Story 8.10 full Release test lane at the 2026-10-05 final identity set
source_spec: `_bmad-output/implementation-artifacts/spec-8-10-final-readiness-documentation-and-retirement-gate.md`
severity: high
archived: 2026-10-13

### DW-142: Classify the identity-feature contract properties in the personal-data inventory

status: done 2026-10-05
origin: Story 8.10 full Release test lane at the 2026-10-05 final identity set
source_spec: `_bmad-output/implementation-artifacts/spec-8-10-final-readiness-documentation-and-retirement-gate.md`
severity: medium
archived: 2026-10-13

### DW-143: Give the AdminPortal E2E fixture routes a current shell scope

status: done 2026-10-21
origin: Story 8.10 review of the closure-blocker resolution (2026-10-05), Verification 1 and other
source_spec: `_bmad-output/implementation-artifacts/spec-8-10-final-readiness-documentation-and-retirement-gate.md`
severity: medium
archived: 2026-10-25

### DW-144: Require the stamped identity in every canonical closure receipt, not only Playwright

status: done 2026-10-21
origin: Story 8.10 review loop 3 (2026-10-05), L3 Blind 4 and L3 Edge 16
source_spec: `_bmad-output/implementation-artifacts/spec-8-10-final-readiness-documentation-and-retirement-gate.md`
severity: medium
archived: 2026-10-25

### DW-145: Extend the personal-data inventory to the identity-feature contracts

status: done 2026-10-22
origin: Story 8.10 review loop 3 (2026-10-05), L3 Blind 5
source_spec: `_bmad-output/implementation-artifacts/spec-8-10-final-readiness-documentation-and-retirement-gate.md`
severity: medium
archived: 2026-10-25

### DW-158: Reconcile the upstream Tenants runtime project's administrator verifier contracts with a published EventStore SDK.

status: done 2026-10-22
origin: migrated from legacy ledger (flat source_spec "_bmad-output/implementation-artifacts/spec-fix-ci-and-publish-release.md"), 2026-10-13
source_spec: `_bmad-output/implementation-artifacts/spec-fix-ci-and-publish-release.md`
archived: 2026-10-25

### DW-159: Detect external runtime roots that compile against contracts missing from their selected EventStore package

status: done 2026-11-03
origin: migrated from legacy ledger (flat source_spec "_bmad-output/implementation-artifacts/spec-fix-ci-and-publish-release.md"), 2026-10-13
source_spec: `_bmad-output/implementation-artifacts/spec-fix-ci-and-publish-release.md`
severity: medium
archived: 2026-11-15

### DW-160: Extend the existing gateway command test with a direct persisted-stream and aggregate identity read.

status: done 2026-10-22
origin: migrated from legacy ledger (flat source_spec "_bmad-output/implementation-artifacts/spec-fix-ci-and-publish-release.md"), 2026-10-13
source_spec: `_bmad-output/implementation-artifacts/spec-fix-ci-and-publish-release.md`
archived: 2026-10-25

### DW-161: Extend the persistent release verification job to validate all declared NuGet registry package bytes and repository commit metadata.

status: done 2026-10-22
origin: migrated from legacy ledger (flat source_spec "_bmad-output/implementation-artifacts/spec-nuget-trusted-publishing.md"), 2026-10-13
source_spec: `_bmad-output/implementation-artifacts/spec-nuget-trusted-publishing.md`
archived: 2026-10-25

### DW-162: Commit the existing Story 8.8 available-row identity gate correction through its owning work.

status: done 2026-10-21
origin: migrated from legacy ledger (flat source_spec "_bmad-output/implementation-artifacts/spec-unblock-eventstore-api-publication.md"), 2026-10-13
source_spec: `_bmad-output/implementation-artifacts/spec-unblock-eventstore-api-publication.md`
archived: 2026-10-25

### DW-163: D1 — Preserve coordinated Detail/Processing slots when recording an unresolved first projection delivery.

status: done 2026-10-18
origin: migrated from legacy ledger (flat source_spec "_bmad-output/implementation-artifacts/spec-run-all-tests-and-fix-issues-2.md"), 2026-10-13
source_spec: `_bmad-output/implementation-artifacts/spec-run-all-tests-and-fix-issues-2.md`
archived: 2026-10-21

### DW-164: D2 — Set an explicit SDK receiver identity for the optional sample resource matching its DAPR app ID.

status: done 2026-10-21
origin: migrated from legacy ledger (flat source_spec "_bmad-output/implementation-artifacts/spec-run-all-tests-and-fix-issues-2.md"), 2026-10-13
source_spec: `_bmad-output/implementation-artifacts/spec-run-all-tests-and-fix-issues-2.md`
archived: 2026-10-25

### DW-165: D3 — Resolve the optional Memories resource endpoint for local Aspire runs.

status: done 2026-10-21
origin: migrated from legacy ledger (flat source_spec "_bmad-output/implementation-artifacts/spec-run-all-tests-and-fix-issues-2.md"), 2026-10-13
source_spec: `_bmad-output/implementation-artifacts/spec-run-all-tests-and-fix-issues-2.md`
archived: 2026-10-25

### DW-166: D4 — Align Memories cleanup, compensation and health probing with the versioned server route without accepting a routing 404 as proof of erasure.

status: done 2026-10-18
origin: migrated from legacy ledger (flat source_spec "_bmad-output/implementation-artifacts/spec-run-all-tests-and-fix-issues-2.md"), 2026-10-13
source_spec: `_bmad-output/implementation-artifacts/spec-run-all-tests-and-fix-issues-2.md`
archived: 2026-10-21

### DW-167: D5 — Persist the canonical terminal Memories unit identity after duplicate ingestion.

status: done 2026-10-23
origin: migrated from legacy ledger (flat source_spec "_bmad-output/implementation-artifacts/spec-run-all-tests-and-fix-issues-2.md"), 2026-10-13
source_spec: `_bmad-output/implementation-artifacts/spec-run-all-tests-and-fix-issues-2.md`
archived: 2026-10-25

### DW-168: D6 — Retain Memories cleanup reconciliation until ingestion and deletion have reached their terminal states.

origin: migrated from legacy ledger (flat source_spec "_bmad-output/implementation-artifacts/spec-run-all-tests-and-fix-issues-2.md"), 2026-10-13
location: Memories cleanup mappings; CaseService asynchronous ingestion/deletion workflows
source_spec: `_bmad-output/implementation-artifacts/spec-run-all-tests-and-fix-issues-2.md`
reason: Cleanup discards mappings on HTTP success/404 although CaseService schedules deletion asynchronously and accepted ingestion may not yet have materialized a unit; verified high, pre-existing.
status: open
progress: 2026-10-23 Consumer terminal reconciliation, durable settled absence, cancellation recovery and canonical publication fences are implemented and independently reviewed. Focused source/current-package/2.27.1-floor checks and actual SDK/Dapr persistence pass. Keep this entry open: selected-producer delayed-ingestion/deletion and physical-erasure qualification are not established. The original 2.27.1 runtime attempt was blocked by authenticated gateway routing; the independently selected 2.29.8 runtime has not been live-qualified.
verification: `spec-five-memories-recovery-deferred-items.md`; `tests/five-memories-recovery-deferred-items-2026-10-23/validation.json` and historical `runtime-blocker.json`.

implementation_2026_10_24: Output-known inventory no longer certifies workflow terminality. Consumer imports require independent terminal proof before deletion/retirement. Actual Redis/FalkorDB tests establish positive backend contents before physical deletion, unrelated-source survival and permanent replay fences. The owned nonproduction runtime protocol explicitly reconciles only a fresh controlled tenant/source, then forces pre-materialization, post-output/pre-terminal and asynchronous deletion delays, lost acknowledgement and adapter restart. The actual authenticated three-target run now completes tenant/case provisioning, current-content refresh, restart/erasure and unrelated tenant/case controls. SDK native stream reads match independent persisted actor bytes; real gateway administrative replay reconstructs first/final domain states.
remaining_gate_2026_10_24: The owned selected-source live boundary is qualified with a real separate Memories domain-service host executing existing decisions/folds and unchanged events. Matching EventStore/Memories owner publication/adoption, production workload/key/trust configuration, legacy reconciliation and deployed qualification remain separate. Broad module composition still fails Platform HXR020; the retained focused component graph does not claim whole-topology health. Parent review and immutable adoption records remain pending.
verification_2026_10_24: `tests/five-memories-inventory-and-publication-2026-10-24/`; private runtime configurations/cleanup handles are retained outside the repository.

review_loop_1_2026_10_24: The enhanced authenticated three-host wrapper and child pass 1/1 each, zero skips, with normal lost-ack indexing recovery, real extraction-failure/Dapr-payload absence, native persisted stream/replay comparison, delayed producer/deletion controls and unrelated survivors. Payload/save and failed-metadata fences close the delayed-writer boundaries. Deployed/workload configuration and legacy gates remain separate. Evidence: `tests/five-memories-inventory-and-publication-2026-10-24/review1-verification.json`; prior same-day counts above remain historical.
  review_loop_2_2026_10_24: Discarded post-index losers and lost output acknowledgements retain independent cleanup obligations across restart. Annotation graph failure records non-scheduling only from the actual pre-child workflow history; ambiguous calls and lost Preparing work stay fenced. Source/package/runtime/deployed evidence remains separate.

qualification_2026_10_28: Restored Memories Client.Rest/Contracts 3.0.3 and EventStore 3.128.4 remove the earlier selected-package prerequisite for consumer refresh/inventory/recovery controls. Actual REST requests now carry canonical revision and stable refresh identity in package builds. Supersession, lost acknowledgement, cancellation, pending producers, delayed terminal evidence and uncertain deletion retain durable obligations across serialized restart. This consumer evidence does not recertify the historical source-owned runtime against the newly selected deployed package topology.
remaining_gate_2026_10_28: Qualify the installed selected producer's delayed-ingestion/deletion and physical-erasure behavior, production workload/key/trust configuration and deployment, and independently reconcile historical source inventory after older writers drain. Whole-topology health, immutable adoption/owner acceptance and production reconciliation remain separate. No deployment or historical completeness is claimed; status remains open.
verification_2026_10_28: `tests/five-data-lifecycle-qualification-2026-10-28/` retains per-test package evidence and exact external gates.


qualification_2026_11_15: Explicit Memories 4.0.0/EventStore 5.1.0 consumer recovery, pending/uncertain terminal evidence, mapping and restart controls pass. The owned full runtime is selected independently with matching child/compiler/cohort identities; its actual disposition, persisted-erasure evidence, survivors and cleanup are retained in the dated receipt rather than inferred from HTTP success.
remaining_gate_2026_11_15: Production workload/key/trust configuration, independent historical source reconciliation after older-writer drain, owner acceptance and deployed qualification remain open. The newer source per-unit authority contract is outside Memories 4.0.0 package qualification; no historical completeness or deployment is attested.
verification_2026_11_15: `tests/five-current-package-capability-deferrals-2026-11-15/` preserves the mixed-current-source refusal separately from the package-matched source-host runtime.


runtime_2026_11_15: The full owned package-matched runtime passes 1 wrapper and 1 actual child control with zero skips. It verifies same-URI revisions, lost acknowledgement and recreated adapters, admitted pre-materialization/output-known cleanup refusal, failed-producer cleanup, delayed physical deletion, persisted empty mappings/intents and unrelated survivors. Six native stream/domain-replay observations bind actual persisted bytes. The nonpackable Memories host uses exact 4.0.0 nuspec source revision c4ee997702ede948ada5f99eeae7b3782e92003b with unchanged published libraries; the current-source-host authority refusal remains separate. Owned topology disposal succeeds, its session directory is absent and cleanup records no failure.

qualification_interrupted_runtime_2026_11_15: The full current-source owned runtime passes the delayed admitted/output-known/lost-acknowledgement, failed-extraction, asynchronous physical deletion, empty retained consumer state, ETag/fence and unrelated survivor controls under its session-bound per-unit authority. Exact authority/provenance and deletion receipts remain inspectable after erasure; native persisted-stream and domain replay agree. Wrapper and child each pass once without skips; owned topology cleanup succeeds.
remaining_gate_interrupted_runtime_2026_11_15: DW-168 remains open for production workload/key/trust custody, historical reconciliation, writer drain, publication/adoption, deployment and owner acceptance. Services remain running through consumer client recreation; this supplies no producer-workload restart or production physical-erasure certification.
verification_interrupted_runtime_2026_11_15: `tests/five-interrupted-runtime-and-browser-deferrals-2026-11-15/`


review_interrupted_runtime_2026_11_15: Final current-source wrapper/child each pass with13 authority observations; four invalid variants refuse refresh and actual cleanup, preserve obligations/bytes, and recover after exact restoration. Cleanup and unrelated survivors verify. Consumer/custody controls pass42/42. Evidence: `tests/five-interrupted-runtime-and-browser-deferrals-2026-11-15/review-final/`. External gates remain open.

qualification_producer_restart_2026_11_16: Separate actual Memories replacements interrupt output-known/nonterminal ingestion and an independently running accepted-deletion workflow. Original process exit and distinct healthy replacements preserve exact inventory, authority, deletion receipts, SDK reconciliation and unrelated survivor bytes. Terminal workflow evidence and physical absence are required before empty mappings/intents and changed ETags verify. The replay-safety guard remains enabled; its two five-minute timeout events and exact phase timings are retained.
remaining_gate_producer_restart_2026_11_16: Production workload/key/trust custody, historical reconciliation, writer drain, current-source publication/adoption, deployment and owner acceptance remain open. This current-source process evidence does not certify published Memories 4.0.0 or global runner SIGINT cleanup.
verification_producer_restart_2026_11_16: `tests/five-producer-restart-deferred-items-2026-11-15/review-final/`; the final frozen cohort also passes controlled coordination cancellation, with incomplete replacement quiescence before backing removal and completed owned disposal.
runner_interruption_goal_2026_11_16: `_bmad-output/implementation-artifacts/spec-five-runner-interruption-deferred-items.md`.
implementation_runner_interruption_2026_11_16: Separate actual runner SIGINT cases cover independently persisted output-known ingestion and accepted asynchronous deletion; interrupted business work remains incomplete. Fixture worker custody includes direct consumer/bootstrap launches and teardown-discovered marked orphans; cleanup permanently closes late SDK startup admission. External recovery authority is issued before creation; inherited runner/consumer lineage and exact labels retain incremental and failure custody. After live backing/attachment and byte audits, final held-pidfd authorization requires the current owned stopped producer, fresh persisted state and phase expiry. Independent closure includes anonymous volumes while preserving named/unrelated volumes and a foreign sentinel. Emergency reconciliation cannot qualify success.
remaining_gate_runner_interruption_2026_11_16: Status remains open for publication/adoption, real historical inventory, older-writer exclusion, deployment and owner acceptance. Disposable backing removal supplies no physical business-erasure claim.
verification_runner_interruption_2026_11_16: Historical review-loop 2/source 39: `tests/five-runner-interruption-2026-11-16/review-2/` binds one unchanged isolated current-layout Release wrapper/prepared/actual Runtime.IntegrationTests child cohort. Six actual SIGINT cases, 32 process, 88 cleanup, 38+ 22 exact consumer, 5 startup, 7 configuration and 5 queue controls, real persisted-state refusal/restoration, ordinary six-restart wrapper/actual child, coordination cancellation and all four live modes pass with zero targeted skips or main emergency recoveries. Independent exact readback confirms 325 captured lifetimes, 36 containers, 6 networks and 12 anonymous volumes absent. All final jobs were awaited/their scratch removed; semantic false-closure/wrong-session controls pass. Prior v1/review-1/source 27/nativeDebug/intermediate failures remain historical; original 47/49/51 authenticated SDK custody remains unestablished. Observed native MSB4018/readiness refusal justifies the retained explicit Release fallback; old NU1109 is historical. Interrupted business work and all existing production/publication/historical-inventory/writer-exclusion/deployment/owner-acceptance gates remain OPEN. Superseded by final qualification below.
verification_runner_interruption_final_2026_11_17: Final qualification: `tests/five-runner-interruption-2026-11-16/review-final/` binds isolated d0/source 39 and one unchanged explicit Release wrapper/prepared/Runtime.IntegrationTests child cohort. All six actual SIGINT cases, 32 process, 101 cleanup, 38+22 consumer, 5 startup, 7 configuration and 5 queue controls, real state refusal/restoration, ordinary six-replacement wrapper/actual child, controlled cancellation and four live modes pass. Independent closure finds 320 lifetimes, 36 containers, 6 networks and 12 anonymous volumes absent; full input/helper pre/post readback is unchanged, final jobs are awaited and scratch removed. Native d0 writer-lease/disposal failure and 41/105880 drifts, both earlier100/101 suites and all prior outcomes remain unqualified or historical. Explicit invocation pins do not adopt current defaults. Original47/49/51 authenticated SDK custody stays unestablished. Interrupted business work and every existing publication/adoption, historical-inventory, older-writer-exclusion, deployment/workload/key/trust-custody and owner-acceptance gate remain OPEN.

qualification_released_catalog_2026_11_21: The Parties consumer, built with released Memories 4.1.0 client and contracts packages, passes 39 cleanup/recovery controls, covering required terminal evidence, persisted obligations, cancellation and retry. The owned current-source producer run passes delayed ingestion and physical deletion checks with unrelated survivors and complete teardown. This run qualifies the current-source host. Production workload custody, historical reconciliation and deployed physical erasure remain open. See `spec-five-released-catalog-deferrals.md`.

followup_released_catalog_2026_11_21: The maintained runner passes 39 terminal cleanup and recovery controls. The producer built from the Memories 4.1.0 package source passes delayed ingestion, physical deletion, survivor and replay checks with generation-scoped ownership in the disposable runtime. Historical reconciliation, production workload custody and deployed physical erasure remain open. See `spec-reproduce-five-released-catalog-deferrals.md`.

qualification_2026_11_22: The delayed-ingestion and deletion rehearsal passed against the Memories 4.1.0 producer. After the consumer restarted, its first successful cleanup observed terminal source inventory and scoped physical absence and persisted the settled receipt. All seven focused terminal-wait controls passed. Production workload custody, historical reconciliation and deployed physical erasure remain open. See `spec-read-model-and-memories-recovery-qualification.md`.

qualification_2026_11_23: The catalog check now requires accepted deletion to retain obligations, pending producers to survive restart, and a mapping-removal failure to prevent cleanup success. See `spec-verify-five-deferred-behaviors.md` for the released-package run and remaining gates.
recovery_batch_2026_11_23: Cleanup retains the observed producer binding when legacy inventory imports workflow and unit facts. Restarting against another endpoint preserves the outstanding work for its original producer. Production custody and erasure evidence remain open. See `spec-ten-deferred-recovery-and-runtime-checks.md`.

authority_recovery_2026_11_23: Bulk cleanup retains a shared unit and its mappings until every known workflow for that unit has validated terminal evidence. A single scoped deletion attempt supplies evidence for the unit per pass. See `spec-five-deferred-authority-and-recovery-fixes.md`.
recovery_evidence_followup_2026_11_23: An unresolved inventory or legacy workflow with unknown output protects candidates in its case during cleanup retries and producer changes. Other cases and independently verified refreshes can continue. See `spec-five-deferred-recovery-evidence-followups.md`.

recovery_integrity_2026_11_23: Direct cleanup retains the selected alias while another known workflow may still publish the same unit. A prior absence receipt cannot settle a newly published output after a failed deletion or absence read. See `spec-five-deferred-recovery-integrity-checks.md`.

recovery_boundaries_2026_11_23: Direct cleanup requires fresh scoped absence when an active terminal producer shares the unit, whether selected by its workflow or by a historical receipt. Failed DELETE and delayed absence retain the pending obligations for retry. Qualification of concurrent inventory imports and newly observed legacy aliases remains open. Production workload, key and trust custody, historical reconciliation, writer drain, adoption, deployed physical erasure and owner acceptance remain open. See `spec-five-deferred-recovery-boundaries.md`.

recovery_followthrough_2026_11_23: Direct cleanup persists exact terminal status before attempting deletion. A durable observation marker holds same-case candidates after a terminal-evidence write failure and later unavailable status, in both direct and bulk paths. Shared units and mappings remain until exact inventory evidence and independent scoped absence are available. Imports persisted before the deletion decision prevent the stale request. Imports during DELETE or receipt-based completion prevent stale settlement. Separately verified newer typed revisions can still progress when an ordinary older status is unavailable. Pending status alone supplies no authority for unrelated units. Production workload, key and trust custody, historical reconciliation, writer drain, adoption, deployed physical erasure and owner acceptance remain open. See `spec-five-deferred-recovery-followthrough.md`.

recovery_evidence_2026_11_26: With the Memories 4.1.0 REST client, direct cleanup durably binds an independently terminal sibling to its different unit even when that unit has an old absence receipt. A fresh client retries from the binding after workflow status expires, retains the obligation while the unit is present and settles it after new scoped absence. Production workload, key and trust custody, historical reconciliation, writer drain, adoption, deployed physical erasure and owner acceptance remain open. See `spec-dw-50-58-82-100-168-recovery-evidence.md`.

continuity_verification_2026_11_27: Isolated the post-authorization-to-DELETE gap by pausing strictly after `ConfirmDirectCleanupAsync(..., [])`, importing a same-case `"Admitted"` obligation and releasing the request (`DirectCleanupPostAuthorizationGapSendsUnconditionalDeleteWhileRetainingPendingObligations`). Observed result: 1 unconditional `DELETE` reached Memories, the selected `"shared"` unit was removed while `"unrelated"` survived, the racing call returned `Cleaned == false` via `memory-ingestion-cleanup-snapshot-changed`, and fresh `PartyMemoryIngestionIntentStore.GetAsync` and direct/bulk `PartyMemoryCleanupService` instances retained both pending obligations and refused completion with 0 new `DELETE`s. Decision: pursue a conditional `DELETE` contract (e.g. `If-Match` / source-inventory revision guard) with the Memories owner, because local optimistic concurrency alone cannot prevent remote mutation once `ConfirmDirectCleanupAsync` authorizes dispatch. Production workload, key and trust custody, historical reconciliation, writer drain, adoption, deployed physical erasure and owner acceptance remain open. See `spec-dw-50-58-82-100-168-continuity-and-verification.md`.

post_race_and_bulk_gap_2026_11_27: Extended `DirectCleanupPostAuthorizationGapSendsUnconditionalDeleteWhileRetainingPendingObligations` across both post-race terminal outcomes (`"shared"` already-deleted unit and `"different"` distinct unit), verifying fresh Parties instances require fresh scoped `404 MEMORY_UNIT_NOT_FOUND` absence before settling both obligations while preserving `"unrelated"`. Added companion bulk race test `BulkCleanupPreDeleteRaceSendsUnconditionalDeleteWhileRetainingImportedObligation` pausing `DeleteByPartyAsync` right after `RetainTerminalStatusAsync` before `DELETE` dispatch while importing a same-case `"Admitted"` obligation: 1 unconditional `DELETE` removed `"shared"` while `"unrelated"` survived, racing and fresh bulk/direct Parties instances kept `"imported"` pending with `SourceClosureVersion == null`, refused completion (`Cleaned == false`), and issued 0 new `DELETE`s (`Hexalith.Parties.Tests` 2,964/2,964). Production workload, key and trust custody, historical reconciliation, writer drain, adoption, deployed physical erasure and owner acceptance remain open. See `spec-dw-58-97-99-100-168-hardening.md`.

verification_followthrough_2026_11_27: Bulk recovery rejected unqualified absence on the shared unit and delayed deletion on the different unit. Both cases required a fresh DELETE and qualified 404 to settle the imported receipt and seal source closure. The selected receipt and unrelated unit survived. All 88 source-inventory controls passed. Production custody and historical reconciliation gates remain open.

### DW-169: D7 — Use concurrency-aware removal when cleaning a party memory-unit mapping inventory.

status: done 2026-10-18
origin: migrated from legacy ledger (flat source_spec "_bmad-output/implementation-artifacts/spec-run-all-tests-and-fix-issues-2.md"), 2026-10-13
source_spec: `_bmad-output/implementation-artifacts/spec-run-all-tests-and-fix-issues-2.md`
archived: 2026-10-21

### DW-170: D8 — Preserve durable reconciliation for cancellation after Memories accepts ingest but before the Parties mapping persists.

status: done 2026-10-23
origin: migrated from legacy ledger (flat source_spec "_bmad-output/implementation-artifacts/spec-run-all-tests-and-fix-issues-2.md"), 2026-10-13
source_spec: `_bmad-output/implementation-artifacts/spec-run-all-tests-and-fix-issues-2.md`
archived: 2026-10-25

### DW-171: D9 — Bound last-known-cache generation bookkeeping while retaining in-flight read invalidation.

status: done 2026-10-17
origin: migrated from legacy ledger (flat source_spec "_bmad-output/implementation-artifacts/spec-run-all-tests-and-fix-issues-2.md"), 2026-10-13
source_spec: `_bmad-output/implementation-artifacts/spec-run-all-tests-and-fix-issues-2.md`
archived: 2026-10-21

### DW-172: D10 — Prevent a second Parties instance from serving cached personal data after another instance completes erasure.

status: done 2026-10-18
origin: migrated from legacy ledger (flat source_spec "_bmad-output/implementation-artifacts/spec-run-all-tests-and-fix-issues-2.md"), 2026-10-13
source_spec: `_bmad-output/implementation-artifacts/spec-run-all-tests-and-fix-issues-2.md`
archived: 2026-10-21

### DW-173: D11 — Fence rebuild search notifications against erasure after the canonical index snapshot is read.

status: done 2026-10-19
origin: migrated from legacy ledger (flat source_spec "_bmad-output/implementation-artifacts/spec-run-all-tests-and-fix-issues-2.md"), 2026-10-13
source_spec: `_bmad-output/implementation-artifacts/spec-run-all-tests-and-fix-issues-2.md`
archived: 2026-10-21

### DW-174: Enforce the identity-query deadline during synchronous admission and source folding.

status: done 2026-10-22
origin: migrated from legacy ledger (flat source_spec "_bmad-output/implementation-artifacts/spec-fix-ci-and-publish-release.md"), 2026-10-13
source_spec: `_bmad-output/implementation-artifacts/spec-fix-ci-and-publish-release.md`
archived: 2026-10-25

### DW-175: Bound noncooperative identity-query provider work after a caller deadline.

status: done 2026-10-22
origin: migrated from legacy ledger (flat source_spec "_bmad-output/implementation-artifacts/spec-fix-ci-and-publish-release.md"), 2026-10-13
source_spec: `_bmad-output/implementation-artifacts/spec-fix-ci-and-publish-release.md`
archived: 2026-10-25

### DW-176: Make long retained human-actor history folds linear.

status: done 2026-10-21
origin: migrated from legacy ledger (flat source_spec "_bmad-output/implementation-artifacts/spec-fix-ci-and-publish-release.md"), 2026-10-13
source_spec: `_bmad-output/implementation-artifacts/spec-fix-ci-and-publish-release.md`
archived: 2026-10-25

### DW-177: Show accepted-command acknowledgement before slow admin list loading finishes.

status: done 2026-10-21
origin: migrated from legacy ledger (flat source_spec "_bmad-output/implementation-artifacts/spec-fix-ci-and-publish-release.md"), 2026-10-13
source_spec: `_bmad-output/implementation-artifacts/spec-fix-ci-and-publish-release.md`
archived: 2026-10-25

### DW-178: Clear the admin updating notice when the saved party reaches the projection.

status: done 2026-10-21
origin: migrated from legacy ledger (flat source_spec "_bmad-output/implementation-artifacts/spec-fix-ci-and-publish-release.md"), 2026-10-13
source_spec: `_bmad-output/implementation-artifacts/spec-fix-ci-and-publish-release.md`
archived: 2026-10-25

### DW-179: Restore the erasure confirmation action after a dialog open failure.

status: done 2026-10-21
origin: migrated from legacy ledger (flat source_spec "_bmad-output/implementation-artifacts/spec-fix-ci-and-publish-release.md"), 2026-10-13
source_spec: `_bmad-output/implementation-artifacts/spec-fix-ci-and-publish-release.md`
archived: 2026-10-25

### DW-180: Reproduce whether immediate blob URL revocation loses a supported-browser privacy export.

status: done 2026-10-21
origin: migrated from legacy ledger (flat source_spec "_bmad-output/implementation-artifacts/spec-fix-ci-and-publish-release.md"), 2026-10-13
source_spec: `_bmad-output/implementation-artifacts/spec-fix-ci-and-publish-release.md`
archived: 2026-10-25

### DW-181: Resolve the loop-sweep ledger fallback through layered BMAD configuration.

status: done 2026-10-21
origin: migrated from legacy ledger (flat source_spec "_bmad-output/implementation-artifacts/spec-fix-ci-and-publish-release.md"), 2026-10-13
source_spec: `_bmad-output/implementation-artifacts/spec-fix-ci-and-publish-release.md`
archived: 2026-10-25

### DW-182: Obtain owner signoff for all root gitlinks changed since Parties v1.2.1 before another release.

status: done 2026-11-02
origin: migrated from legacy ledger (flat source_spec "_bmad-output/implementation-artifacts/spec-fix-ci-and-publish-release.md"), 2026-10-13
source_spec: `_bmad-output/implementation-artifacts/spec-fix-ci-and-publish-release.md`
archived: 2026-11-15

### DW-183: Test reason-only degraded admin search preserving last known rows.

status: done 2026-10-21
origin: migrated from legacy ledger (flat source_spec "_bmad-output/implementation-artifacts/spec-fix-ci-and-publish-release.md"), 2026-10-13
source_spec: `_bmad-output/implementation-artifacts/spec-fix-ci-and-publish-release.md`
archived: 2026-10-25

### DW-184: Assert accessible checked state after switching the admin party-type radios.

status: done 2026-10-21
origin: migrated from legacy ledger (flat source_spec "_bmad-output/implementation-artifacts/spec-fix-ci-and-publish-release.md"), 2026-10-13
source_spec: `_bmad-output/implementation-artifacts/spec-fix-ci-and-publish-release.md`
archived: 2026-10-25

### DW-185: Narrow the operator-created NuGet trusted-publishing policy to the Parties package IDs and publish-only operations.

status: done 2026-11-24
origin: migrated from legacy ledger (flat source_spec "_bmad-output/implementation-artifacts/spec-fix-ci-and-publish-release.md"), 2026-10-13
source_spec: `_bmad-output/implementation-artifacts/spec-fix-ci-and-publish-release.md`
archived: 2026-11-26

### DW-186: Check whether BMAD visual-tool consumers require an array from the layered TOML setting.

status: done 2026-10-21
origin: migrated from legacy ledger (flat source_spec "_bmad-output/implementation-artifacts/spec-fix-ci-and-publish-release.md"), 2026-10-13
source_spec: `_bmad-output/implementation-artifacts/spec-fix-ci-and-publish-release.md`
archived: 2026-10-25

### DW-187: Test authenticated actor and tenant-delivery callbacks through the real service route.

status: done 2026-10-21
origin: migrated from legacy ledger (flat source_spec "_bmad-output/implementation-artifacts/spec-fix-ci-and-publish-release.md"), 2026-10-13
source_spec: `_bmad-output/implementation-artifacts/spec-fix-ci-and-publish-release.md`
archived: 2026-10-25

### DW-188: Exercise the release registry-floor comparison with isolated published-version fixtures.

status: done 2026-10-21
origin: migrated from legacy ledger (flat source_spec "_bmad-output/implementation-artifacts/spec-fix-ci-and-publish-release.md"), 2026-10-13
source_spec: `_bmad-output/implementation-artifacts/spec-fix-ci-and-publish-release.md`
archived: 2026-10-25

### DW-189: Run the existing contact-selector browser test in required CI.

status: done 2026-10-21
origin: migrated from legacy ledger (flat source_spec "_bmad-output/implementation-artifacts/spec-fix-ci-and-publish-release.md"), 2026-10-13
source_spec: `_bmad-output/implementation-artifacts/spec-fix-ci-and-publish-release.md`
archived: 2026-10-25

### DW-190: Require the FrontComposer shared-status structural command and test its missing-command outcome.

status: done 2026-10-21
origin: migrated from legacy ledger (flat source_spec "_bmad-output/implementation-artifacts/spec-gh-38399980224-fix-ci-and-publish-release.md"), 2026-10-13
source_spec: `_bmad-output/implementation-artifacts/spec-gh-38399980224-fix-ci-and-publish-release.md`
archived: 2026-10-25

### DW-191: Validate McpCli and Platform source-selection rows independently of the eight consumed dependency fitness checks.

status: done 2026-10-21
origin: migrated from legacy ledger (flat source_spec "_bmad-output/implementation-artifacts/spec-gh-38399980224-fix-ci-and-publish-release.md"), 2026-10-13
source_spec: `_bmad-output/implementation-artifacts/spec-gh-38399980224-fix-ci-and-publish-release.md`
archived: 2026-10-25

### DW-192: Derive erasure status from committed events or reconcile it after event persistence; cover failed append and retry before reporting Verified or Erased.

status: done 2026-10-23
origin: retro action item epic-8-retro-erasure-status-after-commit
source_spec: `_bmad-output/implementation-artifacts/epic-8-retro-2026-10-09.md`
severity: low
archived: 2026-10-25

### DW-193: Fence live and rebuild search notifications against concurrent erasure; test both interleavings and reconcile deferred-work DW-80 with D11.

status: done 2026-10-19
origin: retro action item epic-8-retro-erasure-search-fence
source_spec: `_bmad-output/implementation-artifacts/epic-8-retro-2026-10-09.md`
severity: low
archived: 2026-10-21

### DW-194: Preserve the typed destroyed-key outcome when the crypto-pending marker write fails; add focused fault-injection coverage.

status: done 2026-10-18
origin: retro action item epic-8-retro-destroyed-key-marker-fault
source_spec: `_bmad-output/implementation-artifacts/epic-8-retro-2026-10-09.md`
severity: low
archived: 2026-10-21

- source_spec: `_bmad-output/implementation-artifacts/spec-fix-ci-and-publish-release.md`
  summary: Reject inconsistent consecutive revocations in certified expired actor-history prefixes.
  evidence: RetainedHumanActorHistoryFold advances expired certificate versions without live/revoked state; readable transitions enforce a stronger lifecycle. Later domain work, separate from the CI/release patch.

  status: done 2026-10-21
  resolution: Certified expired prefixes now track whether the current version is revoked and reject a second revocation without a rebind. Serialized establish/revoke/revoke plus readable-successor regression rejects before custody; establish/revoke/rebind and establish/rebind/revoke controls retain exact successor evidence.
  verification: `spec-five-identity-callback-deferred-items.md`; `tests/five-identity-callback-deferred-items-2026-10-21/validation.json`.

- source_spec: `_bmad-output/implementation-artifacts/spec-fix-ci-and-publish-release.md`
  summary: Run the existing admin browser accessibility assertions in a blocking CI lane.
  evidence: The shadow-root warning and dropdown semantics are tested by Playwright, but root CI executes only .NET suites with mocked JS interop; the later portal behavior can regress while those suites pass.
  status: done 2026-10-21
  resolution: The required combined UI browser command executes the existing shadow-root warning, accessible-description, dropdown relationship and option semantics in the full admin spec. All three portal/picker specs pass in Release/package mode with the specimen in one report; the CI job remains unconditional and blocking.
  verification: `spec-five-browser-deferred-items.md`; `tests/five-browser-deferred-items-2026-10-21/validation.json`.

- source_spec: `_bmad-output/implementation-artifacts/spec-fix-ci-and-publish-release.md`
  summary: Give concurrent Parties integration topologies independent Dapr control planes, namespaces and app identities.
  evidence: The existing fixed control-plane container names/ports reject incompatible ownership; explicit mTLS reuse still shares application identities. Private Redis fixes direct store isolation but does not add general parallel-topology support.
  status: done 2026-10-22
  resolution: Immutable session configuration owns control-plane containers/networks, explicit external/internal ports, namespaces, trust/configuration paths and suffixed literal identities. Generated ACLs, workload/routing IDs and component scope follow the session without process-global environment mutation. The real two-session case proves independent markers and same-party event streams, own-peer routing, cross-session rejection and survivor work after peer disposal; bootstrap tests cover conflicts, cancellation and failed-cleanup ownership retry.
  verification: `spec-five-runtime-isolation-and-form-authorization-deferred-items.md`; `tests/five-runtime-isolation-and-form-authorization-2026-10-22/validation.json`. Release/package live acceptance passed with zero skips; mapped Debug test-build qualification limits are recorded separately.


- source_spec: `_bmad-output/implementation-artifacts/spec-fix-ci-and-publish-release.md`
  summary: Propagate the topology startup token through its final HTTP health waits.
  evidence: Both independent three-minute health waits lack the overall startup cancellation token at the original release baseline, so total startup can exceed the declared five-minute budget.

  status: done 2026-10-21
  resolution: Already implemented by the current fixture: one linked five-minute startup token reaches both final HTTP health waits, in-flight GetAsync and poll delays. All six existing fixture cases pass, including pending-request cancellation, environment restoration, owned control-plane cleanup and retry after failed cleanup. No extra fixture abstraction or runtime-topology qualification is claimed.
  verification: `spec-five-identity-callback-deferred-items.md`; `tests/five-identity-callback-deferred-items-2026-10-21/validation.json`.

- source_spec: `_bmad-output/implementation-artifacts/spec-fix-ci-and-publish-release.md`
  summary: Verify bounded Aspire shutdown before adding explicit teardown deadlines.
  evidence: Unverified medium: StopAsync and disposal lack caller-side bounds, but a nonterminating SDK shutdown path has not been reproduced; trace SDK host/DCP timeout behavior or demonstrate a hung owned process before changing cleanup semantics.
  status: done 2026-10-22
  resolution: Exact Aspire 13.6.1 IL and DCP 0.26.5 source establish SDK host/disposal bounds but no executable-before-container cleanup dependency. The fixture therefore stops owned hosts and then sidecars before fully awaited SDK disposal, re-observes late workers within one cumulative thirty-second quiescence budget, and retains ownership on failure. Direct Linux PID/start-clock observations repair a separately reproduced cached non-child Process false positive. Normal, canceled, failed-start and retained-cleanup-failure/retry cases pass with workers gone while backing containers still exist, followed by owned container/network/listener cleanup. Completed stop proof survives observer failures and failed-stop siblings across automatic and explicit retries. The final integration batch passes 28/28, including seven real host cases, with zero skips; total observed cleanup is below sixty seconds in these runs, not an unconditional global SDK bound. All recorded intermediate resources were checked absent by exact ownership.
  verification: `spec-five-sdk-runtime-deferred-items.md`; `tests/five-sdk-runtime-deferred-items-2026-10-22/final-verification.json` and `shutdown-sdk-inspection.json`.

- source_spec: `_bmad-output/implementation-artifacts/spec-dw-119-consent-validation.md`
  summary: Reconcile the isolated gateway fixture with the synced EventStore folded-snapshot qualification hosted service.
  evidence: The final source-reference run fails 52 EventStoreGatewayRoutingTests cases at the explicit hosted-service snapshot before routing. The same failures occur with the original consent validators. Inspect FoldedSnapshotQualificationHostedService dependencies before deliberately revising KnownExcludedHostedServiceNames; evidence is in tests/dw-119-consent-validation-2026-10-16/validation.json.
  status: done 2026-10-16
  resolution: Retained the safe DI-check/log-only startup service; the exclusion snapshot and existing assertions are unchanged. Full assembly passes 978/978. See tests/dw-119-consent-validation-2026-10-16/full-gate-validation.json.

- source_spec: `_bmad-output/implementation-artifacts/spec-dw-119-consent-validation.md`
  summary: Refresh current-source dependency observations and fitness constants for the three root gitlinks advanced by the prior sync.
  evidence: FinalDependencyReceiptsMatchTheSelectedPackageAndSourceGraph expects the pre-sync EventStore, FrontComposer, and Tenants pointers while HEAD records the synced identities. It fails identically with the original consent validators. Update exact current observations without recertifying dated parity evidence or fabricating owner signoff; evidence is in tests/dw-119-consent-validation-2026-10-16/validation.json.
  status: done 2026-10-16
  resolution: Refreshed the three current-source identities/describes against committed gitlinks; preserved dated observations and owner approvals. Dependency fitness and full assembly pass. See tests/dw-119-consent-validation-2026-10-16/full-gate-validation.json.

- source_spec: `_bmad-output/implementation-artifacts/spec-dw-120-channel-id-collisions.md`
  summary: Make renewed same-channel consent revocable after a grant, revoke, and regrant sequence.
  severity: medium
  evidence: PartyState.Apply(ConsentRecorded) appends a second row with the same deterministic ConsentId after regrant, while PartyAggregate.Handle(RevokeConsent) selects the first already-revoked row and returns NoOp. PartyDetailProjectionHandler also ignores regrants with an existing ConsentId. This predates DW-120 and affects one owner without case collisions; fix aggregate/state/projection renewal semantics together with replay and lifecycle tests.
  status: done 2026-10-16
  resolution: Shared ordered consent folding retains renewal history and revokes all active same-owner rows; historical cross-owner collisions still reject. Exact retained-evidence replay and sequence-checkpoint transport retries are safe. Debug source-reference builds pass with zero warnings/errors; focused server consent/collision tests pass 71/71, DW-119 tests 86/86, contract/state/API tests 66/66, full Server.Tests 302/302, full Parties.Tests 978/978, and full Projections.Tests 238/238 without skips. Independent review and follow-up completed. Existing projections that omitted renewals require full SDK rebuild, documented and covered through persisted rebuild read-back. See spec-same-channel-consent-renewal.md and tests/consent-renewal-2026-10-16/validation.json. Wire contracts, dependency versions, and completed DW-119/DW-120 evidence remain unchanged. No push.

### DW-195: Align named-enum command binding between Parties clients and EventStore

status: done 2026-10-16
origin: DW-122 baseline reproduction
source_spec: `_bmad-output/implementation-artifacts/spec-dw-122-production-validation.md`
severity: medium
archived: 2026-10-21

- source_spec: `_bmad-output/implementation-artifacts/spec-dw-129-identity-history-snapshot-protection.md`
  summary: Qualify retained-history snapshot capture through the EventStore SDK's folded-state input.
  status: done 2026-10-23
  implementation_2026_10_23: Strict modeled PartyState codec bridges SDK folded JSON to typed profile/history protection and restores all modeled state. Actual SnapshotManager capture, persisted storage recreation and post-restore command controls use synthetic custody; production custody/retention/expiry qualification remains external.
  verification_2026_10_23: tests/five-recovery-integration-2026-10-23/validation.json; independent review and final publication are parent-owned.
  severity: medium
  evidence: SnapshotManager serializes state to JsonElement before calling protection, while the pre-existing Parties guard requires typed PartyState for independent profile/history protection. Retain that fail-closed guard; a safe owner-supported typed integration and persisted SDK capture/read-back test are needed. The DW-129 encrypted unit round trip proves local validation and serialized restore only; no production custody qualification or SDK capture availability is claimed.

  resolution_2026_10_23: Strict codec and shared writer-policy validation pass actual SDK capture, serialized restart, restored command and malformed/mixed-profile controls. Local integration debt closes; production custody and expiry remain unqualified.
  final_verification: `tests/five-recovery-integration-2026-10-23/final-verification.json`.

- source_spec: `_bmad-output/implementation-artifacts/spec-dw-163-coordinated-unresolved-projection.md`
  summary: Make EventStore unguarded batch reconciliation preserve newer canonical writes, including erasure tombstones.
  evidence: A real SDK InMemoryReadModelStore fault at BeforeReceipt after newer sequence-5 Detail/Processing erasure tombstones persist makes CompactAndCompleteAsync restore the older initialization candidate. The six-case candidate reproduction passed five cases and failed this interleaving; candidate source/logs/XML are retained in /tmp/dw-163-validation. EventStore owns this persistence guarantee; the Parties candidate was withdrawn and DW-163 stays open.

  status: done 2026-10-26
  resolution: Published owner main 596de60e140da779f170279a822ded010070d774 preserves superseding ordinary state and finishes owned retained anchors before verification. Complete Client suite passes 2,116 cases with zero failures and two environment skips; mapped Parties source controls pass 999/999 including all four erasure-tombstone interleavings.
  historical_remaining_gate_2026_10_23: User-selected package 3.127.0 does not contain the recovery fix; its package closure stays open pending matching publication/adoption. The following legacy normal-batch compaction debt is unchanged.
  verification: `tests/five-owner-config-and-recovery-deferred-items-2026-10-23/final-verification.json`; earlier original-candidate and pre-review records remain historical.
  implementation_2026_10_23: Source review, owner publication and root adoption are complete. User-selected published SDK 3.127.0 demonstrably still overwrites newer state; matching publication/adoption remains an open prerequisite.

  resolution_2026_10_26: Published EventStore 3.128.0 contains owner 596de60e140da779f170279a822ded010070d774 and is adopted by the actual package consumer graph. All four newer-erasure interleavings execute and preserve serialized canonical state. This supersedes the 3.127.0 publication/adoption prerequisite; foreign and uncertain ownership remains retryable and no retained rollback seam is removed.
  verification_2026_10_26: `tests/five-published-sdk-and-runtime-closure-2026-10-26/`

- source_spec: `_bmad-output/implementation-artifacts/spec-dw-166-versioned-memories-cleanup.md`
  summary: Reconcile current dependency source observations and the unchanged release gitlink fitness constants with the already-committed Builds selection.
  evidence: FinalDependencyReceiptsMatchTheSelectedPackageAndSourceGraph fails in the final full service suite and its focused invocation: expected Builds 4f53d9f37c5b86cfd43fbcc8fa5dd4df19b84c77, actual 544fd2e907d62ccdc4b8f24168b8ab5dfcc13eb9. The starting Parties commit d2ec85c9e2b85e2b0c7a50d92ffaf197590ea053 already selects the latter, and the fitness test's baseline/current Git blob identities are identical. Restore accurate current-source observations through owning work without weakening the gate, fabricating owner signoff or recertifying historical parity receipts. Exact failing command, exits and proof are recorded in tests/dw-166-versioned-memories-cleanup-2026-10-18/validation.json.
  status: done 2026-10-18
  resolution: Current observations and fitness constants match all committed source selections; the old current observation is retained as history. All 33 prerequisite fitness tests and 1157 service tests pass. Dependency versions, gitlinks, owner signoffs and historical parity receipts are unchanged. See tests/dependency-receipts-2026-10-18/validation.json.

- source_spec: `_bmad-output/implementation-artifacts/spec-dw-163-coordinated-unresolved-projection.md`
  summary: Complete legacy non-retained normal-batch compaction before a subsequent projection tail needs writable ETags.
  status: done 2026-10-26
  implementation_2026_10_23: EventStore adds a caller-attested nonexpiring legacy recovery capability using original committed marker/envelopes, conditional writes and content-free final anchors. Generic callers still refuse unknown v1 retention. Parties source selection uses it only for known nonexpiring detail/processing writers; package 3.127.0 publication/adoption and source qualification remain distinct gates.
  verification_2026_10_23: tests/five-recovery-integration-2026-10-23/validation.json; independent review and final publication are parent-owned.
  evidence: The baseline PartyDetailSdkProjectionHandler from 6b0641829b68d22656fb173eec6578c65e8e91f0, compiled against the actual 3.125.1 package graph, returns Indeterminate after an injected AfterCommit failure, AlreadyCompleted on original redelivery, then Retryable/projection_partial_retry for a subsequent supported tail while its committed envelopes remain uncompacted. Replaying the exact original SDK batch compacts them. This predates DW-163 and the approved fix preserves normal batching; do not repair it by retaining payload-bearing manifests without owner-supported erasure/recovery guarantees. Reproduction uses that tracked baseline handler with ReadModelBatchPhase.AfterCommit fault injection in the existing SDK fake.

  resolution_2026_10_23: Reviewed EventStore da50f853b6c2c37193e9b1a8819858778d48d0f3 is published and adopted at a9f4edb5a8a769e36499063b5b88413af01a7bd0. Source recovery, mixed deletes, conditional races and next-tail writes pass. Matching published SDK adoption remains open because package 3.127.0 is unchanged.
  final_verification: `tests/five-recovery-integration-2026-10-23/final-verification.json`.

  resolution_2026_10_26: Published EventStore 3.128.0 contains owner da50f853b6c2c37193e9b1a8819858778d48d0f3 and is adopted. All four legacy controls execute in package mode, including interruption/restart, erasure preservation, compacted ETags and successful next-tail progress without payload retention. This supersedes the earlier package prerequisite; DW-50 writer drain, historical reconciliation and migration gates remain open.
  verification_2026_10_26: `tests/five-published-sdk-and-runtime-closure-2026-10-26/`

- source_spec: `_bmad-output/implementation-artifacts/spec-dw-67-central-consumer-support-versions.md`
  summary: Normalize NuGet versions consistently before validating support artifact filenames and nuspec versions.
  severity: medium
  evidence: The unchanged validate_support_packages helper rejects SDK-produced 6.5.4.0 and 6.5.4+build.9 packages: both filenames normalize to 6.5.4, while nuspec versions are respectively 6.5.4 and 6.5.4+build.9. Independent review reproduced both forms for FrontComposer.Contracts, Commons.Http and EventStore.Client, confirming a pre-existing shared-helper limitation. Current selected 4.6.0/5.8.0 versions do not trigger it; fix and cover all families together rather than changing established Commons/EventStore semantics inside DW-67.
  status: done 2026-10-21
  resolution: The shared support validator normalizes zero revisions, short cores and build metadata across Commons, EventStore, FrontComposer and Tenants. Strict filenames, meaningful revisions, prereleases and artifact inventories remain checked; real SDK-produced archive regressions cover the normalized forms.
  verification: `_bmad-output/implementation-artifacts/tests/five-package-validation-deferred-items-2026-10-21/validation.json`; spec `spec-five-package-validation-deferred-items.md`.

- source_spec: `_bmad-output/implementation-artifacts/spec-dw-67-central-consumer-support-versions.md`
  summary: Qualify restored FrontComposer and Tenants consumer versions against their evaluated central support versions.
  severity: medium
  evidence: validate_consumer calls only validate_event_store_assets after restore, so correct local FrontComposer/Tenants support artifacts do not prove those versions were selected if NuGet chooses a different transitive requirement. The same gap exists in the baseline; add restored-asset family checks and a synthetic selected-version mismatch regression separately. DW-67 checks the generated direct support artifacts and preserves the existing configured-feed transitive boundary.
  status: done 2026-10-21
  resolution: Consumer validation checks every restored family package against its evaluated central version before build, and portal consumers require all four direct FrontComposer/Tenants support packages. Main-path wiring and stale, missing, project-backed and case-variant selection regressions cover both consumers.
  verification: `_bmad-output/implementation-artifacts/tests/five-package-validation-deferred-items-2026-10-21/validation.json`; spec `spec-five-package-validation-deferred-items.md`.

- source_spec: `_bmad-output/implementation-artifacts/spec-dw-69-consumer-nuget-source-isolation.md`
  summary: Isolate consumer validation from inherited NuGet fallback package folders.
  severity: medium
  evidence: Independent review restored a synthetic package from an inherited fallbackPackageFolders cache despite generated packageSources containing only empty local feeds. This separate setting is unchanged from baseline; resetting packageSources does not reset fallback folders. The DW-69 documentation now limits its guarantee to packageSources. Add deliberate fallback isolation and a missing-package regression without weakening package-only Release consumer validation.
  status: done 2026-10-21
  resolution: Generated NuGet configuration clears fallbackPackageFolders. Real offline restores prove a populated parent fallback cannot satisfy an undeclared dependency while explicit feed selection succeeds with a fresh private cache.
  verification: `_bmad-output/implementation-artifacts/tests/five-package-validation-deferred-items-2026-10-21/validation.json`; spec `spec-five-package-validation-deferred-items.md`.

- source_spec: `_bmad-output/implementation-artifacts/spec-dw-69-consumer-nuget-source-isolation.md`
  summary: Prevent inherited disabledPackageSources from suppressing explicitly selected consumer feeds.
  severity: medium
  evidence: An inherited disabledPackageSources entry for additional-source-1 suppresses an explicitly selected generated feed and makes a synthetic package restore fail with NU1101. Generated keys and inheritance predate DW-69. The documentation exposes the limitation; isolate/reset disabled-source settings and cover effective restored sources separately.
  status: done 2026-10-21
  resolution: Generated NuGet configuration clears disabledPackageSources. An offline restore succeeds with both generated local and explicit feed keys disabled by the parent, and asserts the effective source set and selected package.
  verification: `_bmad-output/implementation-artifacts/tests/five-package-validation-deferred-items-2026-10-21/validation.json`; spec `spec-five-package-validation-deferred-items.md`.

- source_spec: `_bmad-output/implementation-artifacts/spec-dw-72-production-publish-environments.md`
  summary: Qualify production authentication configuration for optional Memories in retained AppHost publish output.
  evidence: The unchanged Memories publish branch supplies Redis/FalkorDB connection strings but no JWT authority/signing key, issuer or audience. Memories appsettings.Production.json supplies none, and ValidateServerAuthenticationOptions rejects their absence at startup. Pinned Aspire 13.6.1 adds launch-profile environment variables only in run mode, so baseline publish already defaults this optional service to Production; DW-72 makes that default explicit without changing its authentication configuration. Provide owner-supported configuration and production startup proof separately.
  status: open
  implementation_2026_10_23: The publish model configures external HTTPS OIDC authority/issuer, audience, asymmetric algorithms and tenant claim. App env emission contains secret parameter references; matching sidecar annotations are model-only proof. Actual app startup/liveness and missing-input controls pass with real Dapr/Redis/FalkorDB and an explicitly operator-configured sidecar; producer validators remain intact. All 20 final controls pass while an unrelated listener occupies 50002/9090; internal gRPC is allocated and unused metrics disabled. Authenticated Dapr outbound health and app-id metadata pass, missing/wrong sidecar tokens return 401, and a stopped-sidecar control fails readiness.
  remaining_gate_2026_10_23: Actual Aspire.Hosting 13.6.3 SDK manifest emission for docker/k8s/aca produces memories-dapr as dapr.v0 without APP_API_TOKEN or DAPR_API_TOKEN bindings. Selected CommunityToolkit.Aspire.Hosting.Dapr 13.6.1-beta.935 drops sidecar environment annotations. Positive sidecar token publication is an upstream publisher/adaptor gate; no generic publisher plumbing or dependency change was added. Effective algorithm replacement also remains gated: actual producer binding retains initialized HS256 alongside configured RS256/ES256. Deployment, Parties bearer forwarding and search remain unqualified.
  verification_2026_10_23: `tests/five-publish-and-process-safety-2026-10-23/`.
  evidence_2026_11_10: The sidecar-token gate this entry depends on is still unmet on the current 13.6.4/13.6.2-beta.959 pins: memories-dapr carries no token binding in docker, k8s or aca manifests. See the sidecar token emission entry and `tests/five-admission-interactivity-and-process-containment-2026-11-10/sdk-sidecar-emission.json`.


- source_spec: `_bmad-output/implementation-artifacts/spec-dw-72-production-publish-environments.md`
  summary: Reconcile current dependency package documentation and source-selection receipts after the concurrent root-gitlink sync.
  evidence: After rebasing onto bec09f01aa00bd9ef83554fd099ed36fb59ab2c6, the complete service suite passes 2001/2003. MaintainedTechnologyTablesMatchCentralPackageCatalog expects docs/ci.md to describe EventStore 3.126.0 selected by the new Builds catalog, and FinalDependencyReceiptsMatchTheSelectedPackageAndSourceGraph still expects Builds 332b2c144defba546fe0a09626a4a72f2340e22f while the parent selects 5d03f1db9c38db34ecac7fe6048937478ffb82cc. Both unchanged methods fail identically on the exact parent checkout; commands, results and matching test-source blob identities are retained in the DW-72 evidence. Refresh current observations without weakening gates, fabricating owner approval or recertifying historical parity evidence.
  status: done 2026-10-22
  resolution: The existing reconciliation is verified with fresh Release/package binaries at d55058ddaa4bfc94c47b799e5f5d9e9eff8dce77. MaintainedTechnologyTablesMatchCentralPackageCatalog and FinalDependencyReceiptsMatchTheSelectedPackageAndSourceGraph both pass (2/2); the full service assembly passes 2421/2421. Selected EventStore 3.126.1, Builds 3fcb8f38919bb0961b06a19b57aa45623b35a33e and FrontComposer a258b992d08e73e2d3251c865ef01a982eba31ac agree with maintained observations. No dependencies, gitlinks, historical receipts or owner approvals change.
  verification: `tests/five-identity-routing-deferred-items-2026-10-22/validation.json`; spec `spec-five-identity-routing-deferred-items.md`.

- source_spec: `_bmad-output/implementation-artifacts/spec-dw-86-erasure-certificate-validation.md`
  summary: Provide an owner-supported recovery path for legacy erasure certificates.
  status: done 2026-10-23
  implementation_2026_10_23: Additive explicit RecoverKeyDestructionEvidence opt-in reuses key destruction/read-back/audit, validates scoped fresh Verified evidence and persists it before cleanup. Default retry behavior continues to refuse ambiguous evidence. No deployed recovery was executed.
  verification_2026_10_23: tests/five-recovery-integration-2026-10-23/validation.json; independent review and final publication are parent-owned.
  severity: medium
  evidence: Earlier cleanup retries overwrote key-destruction certificate status with Pending/Failed, indistinguishable from genuine key deletion failures. DW-86 must reject that ambiguous evidence; the current Parties gateway exposes no supported reissuance/persistence command. Key-management owners must qualify authoritative read-back and auditable certificate replacement before legacy retries can be certified. Never manually promote status or accept failed evidence.

  resolution_2026_10_23: Explicit opt-in regenerates fresh scoped Verified evidence through deletion/read-back/audit and persists it before cleanup; default refusal remains. Fault, malformed evidence and post-persistence cancellation/restart controls pass. No deployed recovery was executed.
  final_verification: `tests/five-recovery-integration-2026-10-23/final-verification.json`.

- source_spec: `_bmad-output/implementation-artifacts/spec-dw-90-bounded-test-processes.md`
  summary: Contain test-process descendants that inherit output pipes after their direct parent has already exited.
  severity: medium
  evidence: Independent DW-90 review reproduced the same orphan in the baseline shared package runner and the consolidation candidate. Once the direct parent exits, Process.Kill(entireProcessTree: true) cannot identify that orphan; bounded output capture still fails promptly. The inherited-pipe regression explicitly owns and terminates its descendant. Qualify an appropriate process-group/job strategy separately before claiming orphan cleanup.
  status: done 2026-10-23
  resolution: Linux commands now run under a dedicated session/subreaper that terminates and reaps owned descendants through normal parent exit, inherited/closed streams, timeout and separate sessions. All 18 process controls pass, including unrelated-worker survival and runtime argument-parsing parity. Non-Linux platforms retain the prior bounded runner and its documented exited-parent cleanup limitation; no cross-platform containment claim is made.
  verification: `spec-five-recovery-and-ui-conformance-deferred-items.md`; `tests/five-recovery-and-ui-conformance-2026-10-23/validation.json` and `matrix-audit.json`.

- source_spec: `_bmad-output/implementation-artifacts/spec-five-admin-deferred-items.md`
  summary: Bind accepted edit convergence to a command-specific projection witness or expected edited state.
  severity: medium
  evidence: DW-178 deliberately closes matching-row identity visibility. An existing party already has that identity, so a healthy Current list/search response can contain its pre-edit row before the accepted update projects. The accepted receipt currently carries only party ID and authorization context, without a command/version witness. Matching identity must not be advertised as proof of the latest edit; qualify an owner-supported witness and an edit-specific stale-value regression separately.

  status: done 2026-10-22
  resolution: The circuit retains the submitted update and generated child IDs. Healthy Current authorized detail must match all replacement person/organization fields and added child IDs, types, values and preference before clearing the edit notice; list identity still reconciles creates. Receipt/detail version, submitting context, scope reset, route and disposal fences reject late work. This proves expected-state convergence, not that a specific command version projected.
  verification: `tests/five-review-runtime-convergence-deferred-items-2026-10-22/validation.json`; spec `spec-five-review-runtime-convergence-deferred-items.md`.

- source_spec: `_bmad-output/implementation-artifacts/spec-five-package-validation-deferred-items.md`
  summary: Reject malformed prerelease identifiers in the release registry-floor version index.
  severity: medium
  evidence: Independent review executes the unchanged registry-floor jq expression with 3.16.0-a..b and 3.16.0-.; both are accepted by the permissive prerelease regex and then excluded as prereleases. These invalid identifiers should make the registry evidence unprovable. The behavior predates DW-188, which qualifies stable numerical floor comparison; correct the grammar and add executable rejection fixtures in separate release-gate work.
  status: done 2026-10-21
  resolution: Require nonempty dot-separated prerelease identifiers before excluding prereleases. Full workflow-shell rejection fixtures and valid dotted/hyphenated controls pass.
  verification: `tests/five-validation-boundary-deferred-items-2026-10-21/validation.json`; spec `spec-five-validation-boundary-deferred-items.md`.


- source_spec: `_bmad-output/implementation-artifacts/spec-five-identity-routing-deferred-items.md`
  summary: Bound identity-query options acquisition and policy revalidation when an options provider is noncooperative.
  severity: medium
  evidence: Both baseline and current PartyIdentityQueryService call IOptionsMonitor.CurrentValue synchronously before creating the deadline and in PolicyIsCurrent. The admission/fold work boundary does not cover these pre-existing calls. A gated CurrentValue implementation should qualify caller completion, cancellation precedence and shared capacity before changing setup semantics.
  status: done 2026-10-22
  resolution: Both queries establish a thirty-second setup boundary before options access, then apply the configured cumulative budget from original query entry without releasing the lease. Every policy read uses bounded work; caller cancellation wins and abandoned options work retains capacity through late faults and cleanup.
  verification: `tests/five-query-release-deferred-items-2026-10-22/validation.json`; spec `spec-five-query-release-deferred-items.md`.

- source_spec: `_bmad-output/implementation-artifacts/spec-five-identity-routing-deferred-items.md`
  summary: Include post-fold current and historical interval selection in the identity-query work budget.
  severity: medium
  evidence: Both baseline and current PartyIdentityQueryService synchronously materialize state.HumanActorBindings candidates and historical matches after the bounded fold. The following deadline checks deny late evidence but do not bound the scan itself. Qualify a gated or large-source selection with unavailable completion before releasing work; preserve exact interval semantics and cancellation precedence.
  status: done 2026-10-22
  resolution: Both interval scans now execute inside the same query deadline and work lease, with cooperative cancellation between items. Gated real-scanner tests prove bounded caller waiting and retained capacity; existing query and focused interval tests preserve ambiguity/gap outcomes, exclusive ends, custody and source positions.
  verification: `tests/five-query-release-deferred-items-2026-10-22/validation.json`; spec `spec-five-query-release-deferred-items.md`.


- source_spec: `_bmad-output/implementation-artifacts/spec-five-query-release-deferred-items.md`
  summary: Bind successful main-push range signoff proof to release publication.
  severity: medium
  evidence: Both the baseline and current publication workflow require successful exact-source ci.yml and a release-floor tip diff, but do not consume the independent RC workflow verdict. An unsigned intermediate pointer can fail a range check while the final signed tip passes the existing publication check. Qualify a governed exact-source range-proof integration separately; this batch preserves the approved full-CI and protected manual publication contract.
  status: done 2026-10-22
  resolution: The release caller now requires independent validated ci.yml and rc-gate.yml identities plus completed successful exact-SHA main push runs before protected publication. Executable fixtures accept both valid proofs and reject absent, stale, failed, pending, canceled, wrong-event, wrong-branch, wrong-workflow and malformed evidence. The release-floor signoff gate remains unchanged.
  verification: `tests/five-runtime-release-deferred-items-2026-10-22/validation.json`; spec `spec-five-runtime-release-deferred-items.md`.

- source_spec: `/home/administrator/projects/hexalith/parties/_bmad-output/implementation-artifacts/spec-five-query-release-deferred-items.md`
  summary: Historical identity reads still deserialize the query envelope before the deadline.
  evidence: ResolveAtAsync parses the envelope before PartyIdentityQueryDeadline exists. That order predates the options and selection budget. A bounded parse would need its own qualification.
  status: done 2026-10-22
  resolution: Historical deserialization now runs inside the configured cumulative deadline and existing shared work lease before authority admission. Gated tests prove timeout, caller-cancellation precedence, retained capacity through late completion/fault, saturation and recovery; malformed payloads fail closed and ordinary attribution outcomes remain covered. Failures before parsing return empty unparsed metadata with no evidence.
  verification: `tests/five-runtime-release-deferred-items-2026-10-22/validation.json`; spec `spec-five-runtime-release-deferred-items.md`.

- source_spec: `/home/administrator/projects/hexalith/parties/_bmad-output/implementation-artifacts/spec-five-query-release-deferred-items.md`
  summary: The first matching GitHub release tag becomes the publication version when several tags share the dispatched commit.
  evidence: maybe-false, medium if true. The selector breaks on the first non-draft tag whose peeled SHA matches. GitHub's list order for two tags on one SHA would settle whether a non-version tag can be proved.
  status: done 2026-10-22
  resolution: Publication inspects all unique non-draft canonical stable vMAJOR.MINOR.PATCH tags, skips non-version spellings and rejects multiple distinct exact-source versions. Executable fixtures prove both list orders, duplicate entries, annotated refs, deleted refs and safe outputs. Other API/object failures remain fatal.
  verification: `tests/five-runtime-release-deferred-items-2026-10-22/validation.json`; spec `spec-five-runtime-release-deferred-items.md`.

- source_spec: `/home/administrator/projects/hexalith/parties/_bmad-output/implementation-artifacts/spec-five-query-release-deferred-items.md`
  summary: Main-push workflow triggers and concurrency groups are not executed locally.
  evidence: GitHub evaluates the main push trigger and the per-SHA concurrency expression. Local fixtures run the step scripts those expressions select. A wording assertion would not execute scheduling.

  status: done 2026-10-22
  resolution: Two reviewed exact-source main push RC runs, 39820004780 and 39820014459, completed successfully. Their run lifetimes overlap twelve seconds and their actual gate jobs overlap four seconds. Logged event.before ranges bind the preceding remote main tips to both source SHAs; the RC workflow blob is unchanged. This is executed GitHub scheduling evidence, without a release dispatch or environment-approval claim.
  verification: `tests/five-review-runtime-convergence-deferred-items-2026-10-22/scheduler-proof.json`; spec `spec-five-review-runtime-convergence-deferred-items.md`.

- source_spec: `/home/administrator/projects/hexalith/parties/_bmad-output/implementation-artifacts/spec-five-query-release-deferred-items.md`
  summary: The publication job's production environment is not isolated from the release job's environment assertion.
  evidence: The release job already contains environment production, so removing it from verify-publication still satisfies that assertion. GitHub is what enforces the environment rule.
  status: done 2026-10-22
  resolution: Both credential-bearing jobs are independently extracted and required to declare production. The negative control removes only verify-publication protection while release remains protected and must fail; the reciprocal mutation is also rejected. This checks declarations locally and does not claim execution of GitHub environment protection.
  verification: `tests/five-runtime-release-deferred-items-2026-10-22/validation.json`; spec `spec-five-runtime-release-deferred-items.md`.

- source_spec: `_bmad-output/implementation-artifacts/spec-five-review-runtime-convergence-deferred-items.md`
  summary: Invalidate loaded admin form authorization across tenant/sign-in transitions and revalidate it before sending commands.
  severity: high
  evidence: Independent source review confirms the baseline CreateEditPartyPage loads authorization once, does not independently observe authentication transitions, and submits through the API client's current credentials without a pre-send comparison. Tenant A form values can therefore be sent after switching to B; an A/B/A transition can also evade a later signature-only comparison if no portal scope reset occurs. The current batch preserves that existing send behavior while qualifying accepted-receipt context, scope-reset and disposal fences. Add a stale-form/no-send regression and an authentication-transition epoch before claiming this broader form-context boundary.
  status: done 2026-10-22
  resolution: Authentication notifications and captured query-scope cancellation synchronously invalidate the form generation and cancel pending work. The form clears/reloads and fences stale loads, including A/B/A and unchanged signatures; snapshot-before-await submissions require fresh bounded authority and unchanged context/scope/generation. Full AdminPortal regression passes 315/315, including zero-send role/inactive/fault/timeout/transition/disposal cases and unchanged create/update single-send controls, while accepted-edit convergence remains covered.
  verification: `spec-five-runtime-isolation-and-form-authorization-deferred-items.md`; `tests/five-runtime-isolation-and-form-authorization-2026-10-22/validation.json`. Release/package live acceptance passed with zero skips; mapped Debug test-build qualification limits are recorded separately.

- source_spec: `spec-five-runtime-isolation-and-form-authorization-deferred-items.md`
  summary: Make the referenced EventStore admin/sample UI Dapr client target identities configurable before qualifying their application API flows in concurrent suffixed sessions.
  evidence: Upstream AdminUIServiceExtensions calls AddEventStoreDaprServiceInvocation("eventstore-admin") and Sample.BlazorUI Program calls it with "eventstore"; the current owner tests qualify Parties gateway/Tenants invocation and all eight sidecar metadata endpoints, not those reference UI API flows. The frozen intent forbids upstream edits; target configurability needs an upstream change and later adoption.

  status: done 2026-10-23
  resolution: Reviewed owner main 596de60e140da779f170279a822ded010070d774 supplies validated configured targets and historical defaults. Root adoption 79768d1f2b7071db6fa49bffbfe179a43a00baa7 records it. Final actual dual-session runtime passes 1/1 with zero skips (157.014s), asserting distinct persisted counter values, own Admin UI targets, cross-session denial and survivor operation. Full Admin.UI and Sample suites pass.
  remaining_gate: Mapped Debug Integration is still blocked by the unchanged FrontComposer AssetsFile source gate. Runtime proof uses the separately built retained Release/package graph and reviewed reference hosts, not a published owner-package claim.
  verification: `tests/five-owner-config-and-recovery-deferred-items-2026-10-23/final-verification.json`; earlier original-candidate and pre-review records remain historical.
  implementation_2026_10_23: Review corrections, owner publication and root source adoption are complete. Runtime qualifies actual reference UI clients; matching packages and the separate mapped Integration build remain distinct boundaries.

- source_spec: `_bmad-output/implementation-artifacts/spec-five-sdk-runtime-deferred-items.md`
  summary: Qualify descendant-process quiescence when a Dapr CLI wrapper exits before its runtime child.
  evidence: Unverified medium: the current fixture observes DCP executable PID/start identities and qualified listener cleanup, but the reviewer could not establish that an escaped daprd child is impossible before backing removal. A controlled producer-owned wrapper/orphan case or exact CLI/DCP descendant-stop contract would settle the claim; normal 22/22 live results alone do not establish this broader guarantee.
  status: done 2026-11-10
  implementation_2026_10_23: Both generated mTLS launchers have executed PID-continuity proof. Early descendant observation retains exact PID/start identities across wrapper exit; controlled captured-child, separate-session, retry and unrelated-worker cases pass. An already-lost ordinary CLI wrapper now fails closed and retains backing resources.
  remaining_gate_2026_10_23: Polling cannot prove the ordinary CLI launch-to-first-observation race. Do not infer blanket orphan containment from a handshake-delayed control. Live direct-exec matrix results and any blocked modes are recorded separately from this unqualified ordinary CLI path.
  verification_2026_10_23: `tests/five-publish-and-process-safety-2026-10-23/`.
  resolution: The topology fixture now runs every ordinary (non dapr-session) Dapr CLI under a test-owned PR_SET_CHILD_SUBREAPER launcher. It forwards SIGTERM/SIGINT to every child, kills children left after a 10 s grace period and exits only after reaping all of them, so a runtime orphaned before the first poll stays a child of the observed wrapper PID. Under the configured launcher, custody also requires that PID to run the exact launcher. A process-only control, where a fake CLI forks a child and exits before the first poll, shows the child adopted, then terminated by the forwarded stop. It fails on the reverted fixture with the CLI run directly and with the prctl removed. The real dapr 1.19.1 CLI under the launcher forwards SIGTERM, daprd exits and the launcher exits 143. The mTLS dapr-session path and its PID-continuity proof are unchanged.
  remaining_gate_2026_11_10: No unskipped local test starts the ordinary profile under DCP, and CI ordinary runs select the dapr-session launcher, so live DCP stop timing through the launcher is not exercised; tracked as the open "Exercise the ordinary-profile subreaper launcher's stop timing under live DCP" entry.
  verification_2026_11_10: `spec-five-admission-interactivity-and-process-containment-deferred-items.md`; `tests/five-admission-interactivity-and-process-containment-2026-11-10/`.


- source_spec: `_bmad-output/implementation-artifacts/spec-five-memories-recovery-deferred-items.md`
  summary: Provide and adopt producer support for refreshing changed Parties content under an unchanged canonical Memories source URI.
  severity: medium
  evidence: Selected reference CheckIdempotencyActivity falls back from a new token to the permanent source-URI record, and SaveDedupKeyActivity stores that record without expiry. Baseline indexing already used the same canonical URI. A new token cannot establish refreshed content or recreate a deleted source. This batch retains canonical provenance and rejects known-cleaned IDs; producer update/reindex support and consumer adoption need separate qualification.
  status: open

  implementation_2026_10_24: Mapped-source Parties calls explicit revision-aware Memories refresh. Native Redis visibility predicates precede TopK/paging, existing schemas gain an idempotent optional field, and graph source pointers remain monotonic. Both same-predecessor completion orders, stable retry/body binding, predecessor conflict, delayed superseded compensation, restart, exact-predecessor recreation and erasure replay fences are exercised through real adapters. Superseded consumer attempts retain canonical provenance and a durable successor link.
  remaining_gate_2026_10_24: The owned authenticated selected-source runtime now verifies a different canonical output and current changed content at the same URI. Explicit producer acknowledgement rejects older servers that ignore refresh fields, retaining uncertain admission across recreation. Unchanged catalog packages retain ordinary ingest defaults; matching Memories/EventStore publication/adoption and deployed qualification remain separate. No claim of refreshed content is made from a new token alone.
  verification_2026_10_24: `tests/five-memories-inventory-and-publication-2026-10-24/`.
  review_loop_1_2026_10_24: Canonical revision is required before reservation/submission. Lost-ack recovery requires exact tenant/source/authority/token plus durable explicit-refresh protocol/revision/body binding and independent terminal success. Redis publication retains durable graph repair authority; graph reads reject overlapping publication, and retired neighbor metadata is filtered. Both revision orders, actual semantic caller, graph denial/restart repair and alias/deletion convergence pass; source/package/deployed boundaries remain separate. Final evidence: `tests/five-memories-inventory-and-publication-2026-10-24/review1-verification.json`.
  review_loop_2_2026_10_24: Consumer reservations retain the original protocol/revision/body digest before admission. Canonical JSON redelivery recovers that persisted identity without resubmission or unproved legacy adoption; a proven unsubmitted successor binds its own actual body. Modern refresh uses bounded key provenance, incomplete legacy registration is rediscovered natively before sealing, and actual NL TopK/current publication controls remain required. Final evidence is retained separately in the loop2 receipt.

  qualification_2026_11_03: Matching Debug wrapper/child configuration, selected family versions, mapping identity and shared producer bytes are now enforced before runtime mutation. Two focused authenticated child runs pass same-URI revision/current-content, both-output erasure, terminal mapping/intent and unrelated-case byte-preservation assertions. Full malformed-PDF cleanup still refuses with inventory HTTP 409; the focused wrapper still refuses native gateway proof with HTTP 503 despite later Available actor inspection. Both broader gates and all production/history acceptance remain open. Evidence: `tests/five-subscription-and-package-adoption-2026-11-03/README.md`.

  qualification_2026_11_15: Exact Memories 4.0.0 now compiles revision-aware REST refresh with stable persisted request identity. The always-compiled capability/request control and all 27 REST/recovery cases pass. The exact cohort is selected explicitly; the retained default catalog view remains unchanged. Runtime content at the same source URI is an independent lane in the dated receipt.
  remaining_gate_2026_11_15: Unknown historical inventory, older-writer exclusion, production workload/deployment and named owner acceptance remain open. The newer source per-unit authority contract is not qualified by this 4.0.0 package evidence; initial mixed-current-source refusal is preserved.
  verification_2026_11_15: `tests/five-current-package-capability-deferrals-2026-11-15/` binds package/source/assembly identities, per-test outcomes and cleanup.

  runtime_2026_11_15: The full owned package-matched wrapper and child pass without skips: actual requests refresh revisions 1 and 2 at one source URI, distinct canonical outputs expose changed current content, both outputs are physically erased, unrelated case/tenant bytes survive, and native persisted-stream/domain replay agrees. Exact 4.0.0 source-host revision, package/assembly hashes and completed cleanup are retained; newer source per-unit authority and external gates remain excluded.

  qualification_producer_restart_2026_11_16: Settled revision 1 precedes an observed actual Memories process replacement; revision 2 retains the same canonical URI and persisted request binding while exposing changed current content and a distinct output. Both exact outputs are physically erased; retained receipts, empty SDK mapping/intent state, native stream/domain replay and unrelated case/tenant bytes verify.
  remaining_gate_producer_restart_2026_11_16: Installed/deployed qualification, unknown historical coverage, older-writer exclusion and named owner acceptance remain open. Current-source process evidence remains separate from package publication/adoption and the unchanged package-matched profile.
  verification_producer_restart_2026_11_16: `tests/five-producer-restart-deferred-items-2026-11-15/review-final/`; final wrapper/child pass once each, with six observed replacements and no targeted skips.
  runner_interruption_goal_2026_11_16: `_bmad-output/implementation-artifacts/spec-five-runner-interruption-deferred-items.md`.
  implementation_runner_interruption_2026_11_16: The settled same-URI revision checkpoint retains its original source/revision inventory and authority evidence across actual runner SIGINT. Fixture worker custody includes direct consumer/bootstrap launches and teardown-discovered marked orphans; cleanup permanently closes late SDK startup admission. External recovery authority is issued before creation; inherited runner/consumer lineage and exact labels retain incremental and failure custody. After live backing/attachment and byte audits, final held-pidfd authorization requires the current owned stopped producer, fresh persisted state and phase expiry. Independent closure includes anonymous volumes while preserving named/unrelated volumes and a foreign sentinel. Emergency reconciliation cannot qualify success.
  remaining_gate_runner_interruption_2026_11_16: Status remains open for publication/adoption, real historical inventory, older-writer exclusion, deployment and owner acceptance. Disposable backing removal supplies no physical business-erasure claim.
  verification_runner_interruption_2026_11_16: Historical review-loop 2/source 39: `tests/five-runner-interruption-2026-11-16/review-2/` binds one unchanged isolated current-layout Release wrapper/prepared/actual Runtime.IntegrationTests child cohort. Six actual SIGINT cases, 32 process, 88 cleanup, 38+ 22 exact consumer, 5 startup, 7 configuration and 5 queue controls, real persisted-state refusal/restoration, ordinary six-restart wrapper/actual child, coordination cancellation and all four live modes pass with zero targeted skips or main emergency recoveries. Independent exact readback confirms 325 captured lifetimes, 36 containers, 6 networks and 12 anonymous volumes absent. All final jobs were awaited/their scratch removed; semantic false-closure/wrong-session controls pass. Prior v1/review-1/source 27/nativeDebug/intermediate failures remain historical; original 47/49/51 authenticated SDK custody remains unestablished. Observed native MSB4018/readiness refusal justifies the retained explicit Release fallback; old NU1109 is historical. Interrupted business work and all existing production/publication/historical-inventory/writer-exclusion/deployment/owner-acceptance gates remain OPEN. Superseded by final qualification below.
  verification_runner_interruption_final_2026_11_17: Final qualification: `tests/five-runner-interruption-2026-11-16/review-final/` binds isolated d0/source 39 and one unchanged explicit Release wrapper/prepared/Runtime.IntegrationTests child cohort. All six actual SIGINT cases, 32 process, 101 cleanup, 38+22 consumer, 5 startup, 7 configuration and 5 queue controls, real state refusal/restoration, ordinary six-replacement wrapper/actual child, controlled cancellation and four live modes pass. Independent closure finds 320 lifetimes, 36 containers, 6 networks and 12 anonymous volumes absent; full input/helper pre/post readback is unchanged, final jobs are awaited and scratch removed. Native d0 writer-lease/disposal failure and 41/105880 drifts, both earlier100/101 suites and all prior outcomes remain unqualified or historical. Explicit invocation pins do not adopt current defaults. Original47/49/51 authenticated SDK custody stays unestablished. Interrupted business work and every existing publication/adoption, historical-inventory, older-writer-exclusion, deployment/workload/key/trust-custody and owner-acceptance gate remain OPEN.

  qualification_2026_11_22: Two tests at the Memories 4.1.0 producer source revision passed both publication completion orders with the real Redis and graph stores. Each verified current content and a retryable newer revision at the same source URI. The earlier Parties consumer rehearsal and pending deployment and owner prerequisites retain their existing scope. See `spec-five-backfill-and-released-memories-deferrals.md`.
  followup_repeatable_2026_11_22: The maintained runner binds the producer checkout to both restored Memories 4.1.0 packages and checks both refresh publication orders. Installed deployment and owner acceptance remain open. See `spec-repeat-backfill-and-memories-deferrals.md`.
  recovery_batch_2026_11_23: A failed predecessor lookup before the refresh request permits a subsequent delivery to retry. The consumer verifies one submission and the resulting mapping. Both completion orders passed against the source of the released producer. Installed deployment and owner acceptance remain open. See `spec-ten-deferred-recovery-and-runtime-checks.md`.

- source_spec: `_bmad-output/implementation-artifacts/spec-five-memories-recovery-deferred-items.md`
  summary: Qualify whether ingestion-inventory persistence needs a separate health capability probe.
  severity: medium
  evidence: Original unverified finding: mapping and ingestion inventories use the same configured SDK backend, but only mapping sentinel persistence is probed. A real backend key-prefix permission or serializer configuration that permits mapping operations while rejecting ingestion-inventory writes would establish the claimed additional gap; no such supported deployment counterexample was demonstrated. Keep this claim unverified until that condition is reproduced.

  status: done 2026-10-23
  resolution: A password-authenticated non-default Redis ACL user with mapping-prefix permission and denied ingestion-prefix permission reproduces the gap through the actual C# Dapr SDK and health check. The new actual-shape inventory sentinel reports Degraded in enabled and disabled modes; granting the ingestion prefix repairs both. Exact conditional cleanup, independent cancellation budget, primary-failure retention and actual sentinel absence are qualified. Both owned runtime processes are removed.
  remaining_gate: This capability probe does not establish authoritative remote inventory, existing-workflow authorization or physical erasure.
  verification: `tests/five-owner-config-and-recovery-deferred-items-2026-10-23/final-verification.json`; earlier original-candidate and pre-review records remain historical.
  implementation_2026_10_23: Review corrections, actual 3.127.0 SDK ACL health control, reserved-sentinel absence and owned cleanup pass. One-minute TTL, missing-capability preflight and lost-response/foreign-state tests pass; remote inventory and physical-erasure debts remain separate.
  review_correction_2026_10_23: Probe writes now require both conditional erase and expiring-store capabilities before mutation and use one-minute SDK TTL through the actual registration CAS. Normal ingestion remains durable; foreign bytes and primary failures remain protected.

- source_spec: `_bmad-output/implementation-artifacts/spec-five-memories-recovery-deferred-items.md`
  summary: Qualify workflow-status retention and opportunistic reconciliation of superseded acknowledged ingestion attempts.
  severity: medium-unverified
  evidence: Older pending attempts remain durably discoverable and are reconciled by cleanup; current-revision delivery does not poll every older workflow. The selected source search found no automatic workflow purge or status-expiry policy. Demonstrate the producer retention/purge contract and an expiry-before-cleanup case before requiring additional scheduling; expired or unavailable status must continue to block uncertain cleanup.
  status: done 2026-10-23
  resolution: The selected Memories source contract retains completed workflow history until explicit purge and adds no automatic purge feature. Serialized restart tests retain superseded acknowledged attempts while newer work progresses, reconcile terminal output at cleanup, and retain uncertainty under missing, hypothetical expired and unavailable status. No scheduling defect was demonstrated under that contract and no production scheduler was added. This qualifies the contract/consumer boundary, not deployed retention or physical erasure.
  verification: `spec-five-recovery-and-ui-conformance-deferred-items.md`; `tests/five-recovery-and-ui-conformance-2026-10-23/validation.json` and `matrix-audit.json`.

- source_spec: `_bmad-output/implementation-artifacts/spec-five-memories-recovery-deferred-items.md`
  summary: Reconstruct complete searchable contact and identifier content for a first successful ingestion after failed submission and canonical redelivery.
  severity: medium
  evidence: Baseline 6c83309d08a10f36a0da866521b9d0da6f8fc998 already marks SearchableContactChannels and SearchableIdentifiers JsonIgnore and BuildReconciliationFold returns serialized canonical state. A first rejected/failed submission followed by restart can therefore submit a summary without those transient collections. Reconstruct only from canonical-matching replay or another authorized complete source; never publish stale content from an older delivery. This pre-existing projection-content requirement is separate from durable ingestion identity and cleanup provenance.
  status: done 2026-10-23
  resolution: Live delivery and first-success retry reconstruct ignored contact/identifier content only from a complete, contiguous canonical-matching replay. Stale or partial sources remain retryable. New internal digests bind complete content and are removed at erasure; legacy rows have the documented weaker witness. Real adapters, serialized restart, rejected first submission, same-checkpoint altered content, newer writes and erasure controls pass. Existing shared-rebuild completion source limitations and unchanged-URI producer refresh remain separate.
  verification: `spec-five-recovery-and-ui-conformance-deferred-items.md`; `tests/five-recovery-and-ui-conformance-2026-10-23/validation.json` and `matrix-audit.json`.


- source_spec: `_bmad-output/implementation-artifacts/spec-five-recovery-and-ui-conformance-deferred-items.md`
  summary: Qualify package-runner cleanup after external interruption of the runner or its dedicated Linux supervisor.
  evidence: Normal exit, early failure and timeout use owned cleanup; external SIGTERM can bypass Python finally and external caller termination also left descendants alive in the baseline runner. Add cancellation/signal and parent-disappearance controls before claiming interruption containment; SIGKILL remains outside cooperative cleanup.
  status: done 2026-10-23
  implementation_2026_10_23: Cooperative SIGTERM/SIGINT handlers are installed before launch; explicit caller PID/start identity is captured before Python starts and checked before/during work. Signal-during-work/cleanup, isolated caller death, inherited pipes, descendant reaping and unrelated-worker controls pass within bounds. The supervisor retains one cleanup deadline.
  resolution_2026_10_23: Independent review fixes remove filesystem bookkeeping from cleanup correctness and inject a deterministic signal during actual cleanup. All 26 process controls pass, including caller loss, missing state directory, inherited pipes and unrelated-worker survival. Changes are committed and published on main. Direct supervisor SIGKILL remains outside cooperative cleanup.
  verification_2026_10_23: `tests/five-publish-and-process-safety-2026-10-23/`.


- source_spec: `spec-five-publish-and-process-safety-deferred-items.md`
  summary: Replace initialized Memories algorithm defaults when explicit JWT algorithms are configured before qualifying an asymmetric-only policy.
  evidence: Independent blind and edge review probes against the selected producer options with the .NET 10 binder produce HS256,RS256,ES256,RS256,ES256 after RS256/ES256 configuration. The initialized collection and binding contract predate this caller change; app environment entries do not establish effective options. Require owner-supported replacement semantics and effective JwtBearerOptions verification; the Memories publication entry remains open.

  status: done 2026-10-26
  resolution: Owner registration replaces explicitly configured algorithm lists while retaining BindConfiguration reload notifications, absent defaults, programmatic initialization and the public init-only setter signature. Effective named JwtBearerOptions and real signed RS256/ES256 acceptance with HS256 rejection pass; blank and empty JSON lists fail startup.
  historical_remaining_gate_2026_10_23: Matching Memories package publication/adoption and the separate Dapr sidecar secret-token publisher gate remain open.
  verification: `tests/five-owner-config-and-recovery-deferred-items-2026-10-23/final-verification.json`; earlier original-candidate and pre-review records remain historical.
  implementation_2026_10_23: Reviewed server source is published in Memories main 4190ec6549dd83bcaaf268e7bb723dcff8f7286b and adopted at root 79768d1f2b7071db6fa49bffbfe179a43a00baa7. Eight registered authentication controls pass; matching package and independent publisher gates remain open.
  review_correction_2026_10_23: Domain-option reload notifications remain, but the named bearer policy retains its startup selection and requires restart for policy changes. Registered programmatic configuration is verified through public initialization and the registered options callbacks; MCP binding remains deferred separately.

  resolution_2026_10_26: The actual AppHost resolves non-packable Memories Server by project path at selected 39be000902254c4717df6726bfcc3ea927b26b70. Eight registered Server controls pass without skips: effective selected algorithms replace defaults, signed RS256/ES256 pass, HS256 fails and empty/blank lists fail startup. The actual registration slice and policy/test/factory sources are byte-identical to released 2.29.15 source 38128624763c313238904c30aaeb88eb4fd9a6d0. This explicit project-host/released-source proof supersedes the stale client-package-only prerequisite. The separate sidecar token publisher entry, container/deployment and refresh/inventory gates remain open; no client upgrade or producer change was needed.
  verification_2026_10_26: `tests/five-published-sdk-and-runtime-closure-2026-10-26/`

- source_spec: `spec-five-publish-and-process-safety-deferred-items.md`
  summary: Deliver supported Dapr sidecar secret-token emission through the selected SDK/target publisher before qualifying Memories publish authentication.
  status: open
  evidence: Actual SDK CLI manifests for docker/k8s/aca contain both Memories app secret references but no env/token bindings on memories-dapr. Selected Toolkit 13.6.1-beta.935 custom dapr.v0 callback and SDK 13.6.3 outer writer do not serialize these annotations. The omission predates the caller configuration and also affects existing generic helpers. App-only startup with an operator-configured sidecar is separate evidence; require owner-supported publisher delivery and full positive app/sidecar manifest proof.
  evidence_2026_11_10: Fresh actual manifest publishes on the current pins (Aspire.Hosting and AppHost SDK 13.6.4, CommunityToolkit.Aspire.Hosting.Dapr 13.6.2-beta.959) for docker, k8s and aca still emit memories with both secret references and memories-dapr as dapr.v0 with no env, APP_API_TOKEN or DAPR_API_TOKEN binding; the aca memories container-app module has no Dapr block. The 13.6.2-beta.959 dapr.v0 callback writes no environment. The entry stays open and no emission assertion was added. Evidence: `tests/five-admission-interactivity-and-process-containment-2026-11-10/sdk-sidecar-emission.json`.
  activated_by_snapshot_spec_2026_11_11: `_bmad-output/implementation-artifacts/spec-five-snapshot-history-and-publish-deferrals.md`
  implementation_snapshot_2026_11_11: Three fresh selected SDK manifest publications execute and pass conformance/refusal controls: app secret references exist, but memories-dapr remains dapr.v0 with only dapr/type and no environment. Aspire.Hosting13.6.4, Toolkit13.6.2-beta.959 and EventStore.Aspire4.2.0 remain selected. Supported paired target emission is still an upstream publisher gate; no generic publisher, dependency or deployment change is claimed.
  verification_snapshot_2026_11_11: `tests/five-snapshot-history-and-publish-2026-11-11/`

- source_spec: `spec-five-owner-config-and-recovery-deferred-items.md`
  summary: Make Memories MCP explicit JWT algorithm lists replace initialized defaults through registered configuration.
  status: done 2026-10-23
  implementation_2026_10_23: Registered configuration now replaces explicit algorithm lists while preserving the public init setter, absent defaults and configuration notifications. Registered token/HTTP controls cover asymmetric acceptance, HS256 refusal and invalid lists; publication/adoption and deployment remain separate.
  verification_2026_10_23: tests/five-recovery-integration-2026-10-23/validation.json; independent review and final publication are parent-owned.
  evidence: The unchanged MCP composition root binds Authentication:JwtBearer while options initialize HS256/RS256/ES256. A reviewer probe of the actual source and registered binding produced HS256,RS256,ES256,RS256,ES256 for explicit RS256/ES256; deployment selects that asymmetric list. Existing MCP options tests bypass binding. Verify exact registered named JwtBearerOptions and signed-token rejection when fixing this separate ingress.

  resolution_2026_10_23: Reviewed Memories 5a852389327bf45df7d59b2c2e29c7adbe353f19 is published and adopted at a9f4edb5a8a769e36499063b5b88413af01a7bd0. Registered HTTP/token/default/invalid/reload controls pass in the full 120-case suite; deployment remains external.
  final_verification: `tests/five-recovery-integration-2026-10-23/final-verification.json`.


### DW-196: Fence legacy natural-language migration and erase both NL namespaces

status: done 2026-10-25
origin: review-loop-3
severity: medium
archived: 2026-11-15

- source_spec: `_bmad-output/implementation-artifacts/spec-five-memories-inventory-and-publication-deferred-items.md`
  summary: Fence legacy natural-language migration and erase both NL namespaces.
  evidence: Pre-existing canonical-only deletion and the unfenced RedisNaturalLanguageNamespaceMigrator can retain or recreate legacy NL rows; verify the actual migrator, both namespaces, deletion races, restart and unrelated survivors. No production legacy migration is authorized by this batch.

implementation_2026_10_25: Atomic unit/source-fenced legacy copy/retirement and both-namespace deletion are implemented in Memories. Real native RedisSearch/FalkorDB race, recreation and survivor controls pass; final owner review/publication is pending.
verification_2026_10_25: `tests/five-processing-and-memories-erasure-2026-10-25/`; source receipt remains separate from package/deployment qualification.


review1_2026_10_25: Review-1 migration rejects incomplete canonical targets with an explicit owner-reconciliation result while retaining valid legacy content. The real adapter lane passes 69 controls with no skips; production migration remains unexecuted. Final executed evidence: `tests/five-processing-and-memories-erasure-2026-10-25/review1-verification.json`.

resolution_2026_10_25_final: Memories 7b0c8b5692600e293346eea7a84652eb87e4c346 publishes the reviewed atomic legacy migration and both-namespace erasure fixes. Actual persisted-state race/restart/survivor controls pass. Historical orphan qualification and production migration remain external.
verification_final: `tests/five-processing-and-memories-erasure-2026-10-25/`; spec `spec-five-processing-and-memories-erasure-deferred-items.md`.

qualification_process_2026_11_16: Separate worker processes execute actual migration, replacement, unit/case erasure and late migration. Both victim namespaces stay absent; unknown ownership still refuses and all unrelated hash bytes persist. Existing completed algorithm status and production migration/owner gates are unchanged.
verification_process_2026_11_16: `tests/five-process-erasure-boundaries-2026-11-16/` maps the exact process variants, persisted hashes, observed exits/births, unchanged backing custody and cleanup.


### DW-197: Qualify erasure of natural-language retry payloads and delayed retry work

status: done 2026-10-25
origin: review-loop-3
severity: medium
archived: 2026-11-15

- source_spec: `_bmad-output/implementation-artifacts/spec-five-memories-inventory-and-publication-deferred-items.md`
  summary: Qualify erasure of natural-language retry payloads and delayed retry work.
  evidence: Pre-existing live/dead NL retry registries retain queued raw JSON outside the workflow claim-check ledger; qualify actual registry/worker payload erasure and delayed retries across restart. No production legacy migration is authorized by this batch.

implementation_2026_10_25: Retry admission/requeue/overflow and exact-unit modern/legacy live/dead purge are fenced. New workflow inputs contain no raw content; an actual Dapr legacy raw-input history purge and worker recreation control passes with physical Redis key absence. Missing workflow cleanup capability fails explicitly. New IDs preserve tenant/unit boundaries; stored scope is checked before mutation. Matching legacy history fails closed until the owner explicitly qualifies scheduler quiescence, while foreign or ambiguous scope is never mutated. Final owner review/publication is pending.
verification_2026_10_25: `tests/five-processing-and-memories-erasure-2026-10-25/`; source receipt remains separate from package/deployment qualification.


review1_2026_10_25: Review-1 restores atomically fenced JSON-only live retry processing, canonical-unit guards before work/publication, valid-overflow dead caps and persisted successful NL output. Maintained IntegrationSlow controls execute actual content-bearing legacy activity history, purge, late completion and recreation without endpoint skips. Default legacy scheduler-quiescence refusal remains enforced. Final executed evidence: `tests/five-processing-and-memories-erasure-2026-10-25/review1-verification.json`.

resolution_2026_10_25_final: Memories 7b0c8b5692600e293346eea7a84652eb87e4c346 publishes scoped live/dead payload erasure and content-free retry execution. Real unit/case workflow-history, late completion, derived-output and replacement controls pass. Legacy scheduler qualification, tenant-wide cleanup and separately recorded stale retry races remain external.
verification_final: `tests/five-processing-and-memories-erasure-2026-10-25/`; spec `spec-five-processing-and-memories-erasure-deferred-items.md`.

qualification_process_2026_11_16: Actual original raw retry history is suspended in each content activity before process exit. A distinct upgraded worker erases scoped modern/legacy live/dead queue payloads, history and derived output; another replacement cannot restore them. Complete unrelated same-tenant queue/hash bytes persist and separate modern work progresses. Existing algorithm evidence and external scheduler-drain, publication/adoption, deployment and owner gates remain unchanged.
verification_process_2026_11_16: `tests/five-process-erasure-boundaries-2026-11-16/` retains activity/history checkpoints, all queue/payload obligations, process identities and strict owned cleanup.


### DW-198: Bound legacy semantic deletion discovery without full Redis keyspace scans

status: done 2026-10-25
origin: review-loop-3
severity: medium
archived: 2026-11-15

- source_spec: `_bmad-output/implementation-artifacts/spec-five-memories-inventory-and-publication-deferred-items.md`
  summary: Bound legacy semantic deletion discovery without full Redis keyspace scans.
  evidence: FindSemanticKeysAsync retains its pre-existing complete KeysAsync scan; verify bounded exact-unit discovery or explicit owner reconciliation with sparse databases, exact scope and cancellation. No production legacy migration is authorized by this batch.

implementation_2026_10_25: Both deletion paths now share bounded exact-key/native-index discovery with scoped key and index coverage validation. Missing legacy coverage requires explicit reconciliation. Sparse-keyspace/cancellation controls pass; broader refresh compatibility verification and owner review/publication remain pending.
verification_2026_10_25: `tests/five-processing-and-memories-erasure-2026-10-25/`; source receipt remains separate from package/deployment qualification.

review1_2026_10_25: Review-1 native TAG queries retain discovered obligations without certifying historical coverage. Missing-TAG and unknown legacy coverage require explicit qualified owner reconciliation; old automatic legacy-complete markers are rejected. Modern exact provenance remains supported. Synthetic fixture owners reconcile only their own known inventories; this grants no production completeness. Final executed evidence: `tests/five-processing-and-memories-erasure-2026-10-25/review1-verification.json`.

qualification_producer_restart_2026_11_16: After actual producer replacement, unknown historical exact-unit coverage refuses live HTTP cleanup while the complete known key/hash fixture bytes remain unchanged. The existing owner ReconcileUnitAsync seam conditionally records only this explicitly enumerated disposable inventory under unchanged session generation/exclusion; subsequent bounded cleanup proves every exact key absent and retains authority/deletion receipts. Native TAG visibility never supplies historical completeness.
remaining_gate_producer_restart_2026_11_16: Existing source implementation status is unchanged. Production historical inventory, independent writer exclusion, owner acceptance, publication/adoption and deployment remain separate; synthetic fixture custody certifies none of them.
verification_producer_restart_2026_11_16: `tests/five-producer-restart-deferred-items-2026-11-15/review-final/` records the sixth replacement, pre-refusal exact key hashes, SDK obligations retained after both refusals, conditional fixture reconciliation and terminal physical absence.
runner_interruption_goal_2026_11_16: `_bmad-output/implementation-artifacts/spec-five-runner-interruption-deferred-items.md`.
implementation_runner_interruption_2026_11_16: Unknown bounded legacy discovery retains scoped inventory and exact-unit evidence across actual runner SIGINT; no historical completeness is granted. Fixture worker custody includes direct consumer/bootstrap launches and teardown-discovered marked orphans; cleanup permanently closes late SDK startup admission. External recovery authority is issued before creation; inherited runner/consumer lineage and exact labels retain incremental and failure custody. After live backing/attachment and byte audits, final held-pidfd authorization requires the current owned stopped producer, fresh persisted state and phase expiry. Independent closure includes anonymous volumes while preserving named/unrelated volumes and a foreign sentinel. Emergency reconciliation cannot qualify success.
remaining_gate_runner_interruption_2026_11_16: Status remains open for publication/adoption, real historical inventory, older-writer exclusion, deployment and owner acceptance. Disposable backing removal supplies no physical business-erasure claim.
verification_runner_interruption_2026_11_16: Historical review-loop 2/source 39: `tests/five-runner-interruption-2026-11-16/review-2/` binds one unchanged isolated current-layout Release wrapper/prepared/actual Runtime.IntegrationTests child cohort. Six actual SIGINT cases, 32 process, 88 cleanup, 38+ 22 exact consumer, 5 startup, 7 configuration and 5 queue controls, real persisted-state refusal/restoration, ordinary six-restart wrapper/actual child, coordination cancellation and all four live modes pass with zero targeted skips or main emergency recoveries. Independent exact readback confirms 325 captured lifetimes, 36 containers, 6 networks and 12 anonymous volumes absent. All final jobs were awaited/their scratch removed; semantic false-closure/wrong-session controls pass. Prior v1/review-1/source 27/nativeDebug/intermediate failures remain historical; original 47/49/51 authenticated SDK custody remains unestablished. Observed native MSB4018/readiness refusal justifies the retained explicit Release fallback; old NU1109 is historical. Interrupted business work and all existing production/publication/historical-inventory/writer-exclusion/deployment/owner-acceptance gates remain OPEN. Superseded by final qualification below.
verification_runner_interruption_final_2026_11_17: Final qualification: `tests/five-runner-interruption-2026-11-16/review-final/` binds isolated d0/source 39 and one unchanged explicit Release wrapper/prepared/Runtime.IntegrationTests child cohort. All six actual SIGINT cases, 32 process, 101 cleanup, 38+22 consumer, 5 startup, 7 configuration and 5 queue controls, real state refusal/restoration, ordinary six-replacement wrapper/actual child, controlled cancellation and four live modes pass. Independent closure finds 320 lifetimes, 36 containers, 6 networks and 12 anonymous volumes absent; full input/helper pre/post readback is unchanged, final jobs are awaited and scratch removed. Native d0 writer-lease/disposal failure and 41/105880 drifts, both earlier100/101 suites and all prior outcomes remain unqualified or historical. Explicit invocation pins do not adopt current defaults. Original47/49/51 authenticated SDK custody stays unestablished. Interrupted business work and every existing publication/adoption, historical-inventory, older-writer-exclusion, deployment/workload/key/trust-custody and owner-acceptance gate remain OPEN.

  qualification_2026_11_22: Four Memories 4.1.0 producer cases passed exact-chunk and dual-namespace discovery, unrelated-unit preservation, and refusal of missing index, missing tag and partial timeout coverage. Unknown historical inventory still requires reconciliation. See `spec-five-backfill-and-released-memories-deferrals.md`.
  followup_repeatable_2026_11_22: The maintained runner selects all four bounded-discovery cases and checks their individual results. Unknown historical inventory still requires reconciliation. See `spec-repeat-backfill-and-memories-deferrals.md`.

- source_spec: `spec-five-processing-and-memories-erasure-deferred-items.md`
  summary: Qualify deterministic replay of the original content-bearing NL retry workflow under upgraded workers (medium, unverified).
  evidence: Review R2-B5; suspend an actual original workflow in description or embedding, upgrade the registered worker, and verify terminal/retry behavior plus retained-history erasure. The new worker path is content-free; the replay defect itself has not been reproduced.
  status: done 2026-10-27
  resolution: Qualified the original cdd73d7361f67781a523f63f04853491a687f426 protocol under the production workflow name. Actual authenticated Dapr workers stop with description or embedding blocked, upgrade, resume to the bounded legacy restart result without reexecuting content activities, run the modern scheduler through fenced NL publication and purge historical input across another restart. No incompatibility reproduced at these boundaries; production retry behavior remains unchanged. Unknown deployed histories and legacy scheduler-drain attestation remain unqualified.
  verification: `spec-five-legacy-recovery-and-evidence-deferred-items.md`; `tests/five-legacy-recovery-and-evidence-2026-10-27/`. Source safety qualification and evidence preservation remain separate from publication/adoption, deployment and owner acceptance.

- source_spec: `spec-five-processing-and-memories-erasure-deferred-items.md`
  summary: Tenant deletion must purge existing live/dead NL retry payloads and scoped workflow histories (high, pre-existing).
  evidence: Review R2-B7; approved Memories baseline cdd73d7 DeleteTenantDataKeysActivity already omits retry queues/payload hashes and RetryWorkflowErasure. Verify physical absence and unrelated-tenant survival through the tenant workflow.
  status: done 2026-10-26
  resolution: Tenant cleanup now installs the permanent fence, retains bounded content-free history discovery before scheduling/removal, preserves per-attempt scheduling uncertainty, reconciles live/dead payloads and purges independently scoped running/completed Dapr histories. Actual authenticated Dapr/Redis tests prove physical absence, restart and unrelated survival. Unknown historical coverage, uncertain scheduling and unqualified legacy scheduler drain still block cleanup; no production reconciliation is attested.
  verification: `spec-five-nl-retry-safety-deferred-items.md`; `tests/five-nl-retry-safety-2026-10-26/final-verification.json` and `final-executed-tests.json` (125 unit/indexing and 90 actual Redis/authenticated Dapr controls, zero targeted skips). Source qualification is separate from package publication/adoption and deployment.

- source_spec: `spec-five-processing-and-memories-erasure-deferred-items.md`
  summary: Qualify malformed historical NL retry payload addressing (medium, pre-existing).
  evidence: Review R3-B4; Baseline cdd73d7 accepts payload MemoryUnitId differing from its hash field/member; current writers use exact addressing. Corrupt or older malformed layouts need explicit reconciliation and erasure qualification.
  status: done 2026-10-26
  resolution: Modern queue/hash addresses must exactly match parsed tenant and unit before retry, overflow or erasure. Misaddressed/foreign records cannot mutate another unit; malformed pruning retains a content-free unresolved-history obligation. Actual persisted-state controls exercise both tenant and unit mismatches and preserve unrelated bytes.
  verification: `spec-five-nl-retry-safety-deferred-items.md`; `tests/five-nl-retry-safety-2026-10-26/final-verification.json` and `final-executed-tests.json` (125 unit/indexing and 90 actual Redis/authenticated Dapr controls, zero targeted skips). Source qualification is separate from package publication/adoption and deployment.

- source_spec: `spec-five-processing-and-memories-erasure-deferred-items.md`
  summary: Reconcile pre-tombstone orphan legacy NL hashes before namespace activation (medium, pre-existing).
  evidence: Review R3-B5; Baseline migration copies valid legacy hashes without syntactic unit existence. Current tombstones fence known erasures; no qualification of unknown historical orphan owners is inferred.
  status: done 2026-10-27
  resolution: Namespace migration checks exact live syntactic id, tenant, case and nonempty observed source URI in its final atomic script before shared key ownership enrollment. Missing, foreign and concurrently removed owners cause a bounded reconciliation refusal without activating or retiring content. Actual Redis tests preserve orphan and unrelated bytes across restart; explicit synthetic owner repair then permits migration. No production data was migrated and unknown historical completeness remains unqualified.
  verification: `spec-five-legacy-recovery-and-evidence-deferred-items.md`; `tests/five-legacy-recovery-and-evidence-2026-10-27/`. Source safety qualification and evidence preservation remain separate from publication/adoption, deployment and owner acceptance.

- source_spec: `spec-five-processing-and-memories-erasure-deferred-items.md`
  summary: Correct named-argument casing in the concurrent identity-history test helper (medium, external work).
  evidence: Review R3-E4; The untracked tests/Hexalith.Parties.IntegrationTests/Identity/TestOnlyIdentityHistoryCustody.cs uses pending/destroyed/acknowledged against UnitStatus Pending/Destroyed/Acknowledged. Excluded from this build and preserved for its active owner.

  status: done 2026-10-28
  resolution: Already corrected in tracked main at `17290ed694801d3537a62b04b47c10ebab6e775d`: UnitStatus construction uses positional arguments. A fresh actual IntegrationTests Debug build and the persisted identity verifier controls qualify this bounded compiler/helper report; no custody backend or Live acceptance is implied.
  verification: `tests/five-reconciliation-and-migration-2026-10-28/`; `spec-five-reconciliation-and-migration-deferred-items.md`.

- source_spec: `spec-five-processing-and-memories-erasure-deferred-items.md`
  summary: Make corrupt retry pruning and backlog trimming conditional on the selected payload or score (medium, pre-existing).
  evidence: Review R4-B10; baseline cdd73d7 removes selected queue members/hash fields without checking the observed bytes or score, so a concurrently replaced valid payload can be deleted. Qualify interleaved replacement through both pruning and trim paths; atomic type preflight does not settle selection freshness.
  status: done 2026-10-26
  resolution: Live corruption pruning, overflow and dead trimming compare the observed member, payload presence/bytes and score in the final atomic Redis mutation. Actual registry command-boundary interleavings preserve replacements in all three maintenance paths; bounded expansions and ordinary queue caps remain covered.
  verification: `spec-five-nl-retry-safety-deferred-items.md`; `tests/five-nl-retry-safety-2026-10-26/final-verification.json` and `final-executed-tests.json` (125 unit/indexing and 90 actual Redis/authenticated Dapr controls, zero targeted skips). Source qualification is separate from package publication/adoption and deployment.

- source_spec: `spec-five-processing-and-memories-erasure-deferred-items.md`
  summary: Retire obsolete legacy retry aliases after modern-first completion using qualified lineage (medium, pre-existing).
  evidence: Review R5-B1; baseline cdd73d7 Complete removes the unit and exact completed JSON, leaving a different legacy JSON alias available to the old raw-input workflow. Qualify equal-score modern-first ordering and preserve genuinely newer work; current erasure fences still refuse erased units.
  status: done 2026-10-26
  resolution: Completion retires inspected aliases only when immutable admission lineage matches, while comparing their final observed score/payload. A content-free completion marker blocks obsolete legacy promotion across restart. Distinct/ambiguous lineage is retained for reconciliation, and modern work still progresses with batch size one.
  verification: `spec-five-nl-retry-safety-deferred-items.md`; `tests/five-nl-retry-safety-2026-10-26/final-verification.json` and `final-executed-tests.json` (125 unit/indexing and 90 actual Redis/authenticated Dapr controls, zero targeted skips). Source qualification is separate from package publication/adoption and deployment.

- source_spec: `spec-five-processing-and-memories-erasure-deferred-items.md`
  summary: Bind final natural-language retry publication atomically to the current retry payload or version (medium, pre-existing).
  evidence: Review R5-B3; baseline cdd73d7 publishes generated input after asynchronous checks without a retry-version publication fence. Current exact-record checks protect generation boundaries but leave a final check/write race. Qualify replacement during index readiness and preserve newer output and queued work.
  status: done 2026-10-26
  resolution: Generated NL output compares the exact expected retry payload and live unit inside the final atomic publication operation, after readiness awaits. Replaced/erased attempts return content-free outcomes while preserving newer output and queue state. Scoped workflow version binding and verified terminal retirement retain replacement progress.
  verification: `spec-five-nl-retry-safety-deferred-items.md`; `tests/five-nl-retry-safety-2026-10-26/final-verification.json` and `final-executed-tests.json` (125 unit/indexing and 90 actual Redis/authenticated Dapr controls, zero targeted skips). Source qualification is separate from package publication/adoption and deployment.

- source_spec: `spec-five-processing-and-memories-erasure-deferred-items.md`
  summary: Preserve retained failed audit facts beyond the processing checkpoint during shorter rebuilds (high, pre-existing).
  evidence: Review R5-B4; baseline 1ef274e PrepareRebuildAsync replaces Processing using the requested replay without checking either checkpoint or retained audit boundaries. Qualify unresolved retained facts through sequence 100 followed by a resolved rebuild through 50, for both inline and bucket storage, without losing retained facts or inventing replay completeness.
  status: done 2026-10-27
  resolution: Pure rebuild preparation protects the last retained inline or bucket audit sequence independently of both checkpoints. Checkpoint 50 with failed facts through 100 refuses replay through 50 before staging/publication with unchanged persisted bytes. Full resolved replay repairs the facts and advances coordinated checkpoints; a concurrent failed fact 101 wins the ETag race in both storage modes.
  verification: `spec-five-legacy-recovery-and-evidence-deferred-items.md`; `tests/five-legacy-recovery-and-evidence-2026-10-27/`. Source safety qualification and evidence preservation remain separate from publication/adoption, deployment and owner acceptance.

resolution_2026_10_25_final: Memories 7b0c8b5692600e293346eea7a84652eb87e4c346 publishes bounded exact-key discovery and ownership checks. Missing TAG/unknown coverage remains an explicit reconciliation requirement; no production completeness or attestation is inferred.
verification_final: `tests/five-processing-and-memories-erasure-2026-10-25/`; spec `spec-five-processing-and-memories-erasure-deferred-items.md`.

- source_spec: `_bmad-output/implementation-artifacts/spec-ext-parties-1-owner-delivery.md`
  summary: Retain the EXT-PARTIES-1 review-triage record outside the owner-delivery spec.
  evidence: Token split from the stopped owner-delivery spec. Findings BH-01–BH-10, EC-01, VG-01, and VG-02 stay in `_bmad-output/implementation-artifacts/tests/ext-parties-1-owner-delivery-2026-10-25/resume-recovery/review-triage.json`. This split does not authorize Identity test edits, a custody backend, or Live.
  status: done 2026-10-27
  resolution: The existing separate resume-recovery archive retains all 13 finding IDs and dispositions, its reviewed diff and 14 source snapshots. A reproducible read-only check verifies their recorded hashes against the existing 71-file manifest without historical temporary files. This reconciles evidence retention only; stopped owner-delivery intent and approval gates remain unchanged.
  verification: `spec-five-legacy-recovery-and-evidence-deferred-items.md`; `tests/five-legacy-recovery-and-evidence-2026-10-27/`. Source safety qualification and evidence preservation remain separate from publication/adoption, deployment and owner acceptance.

- source_spec: `_bmad-output/implementation-artifacts/spec-ext-parties-1-owner-delivery.md`
  summary: Retain the EXT-PARTIES-1 Local and Live verification history outside the owner-delivery spec.
  evidence: Token split from the stopped owner-delivery spec. Command results, source snapshots, and hashes stay in `_bmad-output/implementation-artifacts/tests/ext-parties-1-owner-delivery-2026-10-25/resume-recovery/`. The historical Local exit 1 is not Available. This split does not execute Live.
  status: done 2026-10-27
  resolution: The existing separate resume-recovery archive retains all 17 original historical receipt hashes and exact bytes, including the original 446-pass/4-fail Server XML, Local exit 1 and both Live refusals. Read-only checks confirm accepted, available and liveQualified remain false and installed hashes/date remain null. Neither EXT Local nor Live was executed; no owner delivery or production custody is qualified.
  verification: `spec-five-legacy-recovery-and-evidence-deferred-items.md`; `tests/five-legacy-recovery-and-evidence-2026-10-27/`. Source safety qualification and evidence preservation remain separate from publication/adoption, deployment and owner acceptance.

- source_spec: `_bmad-output/implementation-artifacts/spec-five-frontcomposer-ui-deferred-items.md`
  summary: Reconciliation can miss a confirmation delivered before subscription registration.
  evidence: Both retained Parties ReconcileAsync and the extracted producer subscribe after IssueCommand; a fast projection confirmation then produces no read until another signal.

  status: done 2026-10-28
  resolution: Parties and FrontComposer now establish transport readiness before dispatch, buffer confirmations until acceptance and drain registration on rejection/cancellation. Delayed registration, an only-early confirmation, no-confirm old-Current, rejection and cancellation controls pass in retained/mapped/producer lanes. Source implementation is complete; matching FrontComposer package publication/adoption and G4 acceptance remain separate open gates.
  verification: `tests/five-reconciliation-and-migration-2026-10-28/`; `spec-five-reconciliation-and-migration-deferred-items.md`.

- source_spec: `_bmad-output/implementation-artifacts/spec-five-frontcomposer-ui-deferred-items.md`
  summary: Reconciliation does not re-enter polling after a connected subscription later disconnects.
  evidence: Both retained Parties ReconcileAsync and the extracted producer inspect connectivity once; later disconnect leaves completion waiting until cancellation or another confirmation.

  status: done 2026-10-28
  resolution: The operation keeps connectivity observation active through reconnects, serializes re-reads and drains polling/timers/subscriptions at completion or cancellation. Repeated disconnect/reconnect controls pass in retained, mapped and producer lanes. The producer callback contract and Parties driver now require observation for the full operation lifetime. Matching package publication/adoption and deployed qualification remain separate.
  verification: `tests/five-reconciliation-and-migration-2026-10-28/`; `spec-five-reconciliation-and-migration-deferred-items.md`.

- source_spec: `_bmad-output/implementation-artifacts/spec-five-reconciliation-and-migration-deferred-items.md`
  summary: Correlate projection confirmations and Current reads with the accepted command or aggregate checkpoint.
  evidence: Review BH-01: existing tenant/projection-only notifications can originate from another party while a queried old model reports Current. Qualify a command/version witness through the transport and query callback before claiming per-command causal confirmation; the new readiness buffer preserves the existing signal semantics.
  status: done 2026-10-30
  resolution: The strengthened Parties request requires an operation-specific read witness after Current; missing witnesses remain pending. Retained/shared controls reject another party at checkpoint 100 and the correct party below the accepted checkpoint, then complete once at the matching checkpoint. The witness is caller-owned authority, not inferred notification metadata.
  verification: `spec-five-causal-reconciliation-deferred-items.md`; `tests/five-causal-reconciliation-2026-10-30/README.md`. Source qualification remains separate from package publication, owner acceptance and deployment.


- source_spec: `_bmad-output/implementation-artifacts/spec-five-reconciliation-and-migration-deferred-items.md`
  summary: Observe brief disconnect/reconnect transitions and recover confirmations lost entirely between polling ticks.
  evidence: Review BH-02/EC-01: existing IsConnected-only interval sampling sees neither edge when an outage fits between ticks. Add an owner-supported transition/catch-up seam and deterministic sub-interval outage proof; long recurring-disconnect sampling is qualified separately.
  status: done 2026-10-30
  resolution: EventStore exposes a durable connection-loss/rejoin generation and Parties forwards it in source mode. Retained/shared catch-up retains an outage during acceptance, and connected interval retries recover when legacy packages cannot expose transitions. Source qualification does not certify deployed transport recovery.
  verification: `spec-five-causal-reconciliation-deferred-items.md`; `tests/five-causal-reconciliation-2026-10-30/README.md`. Source qualification remains separate from package publication, owner acceptance and deployment.


- source_spec: `_bmad-output/implementation-artifacts/spec-five-reconciliation-and-migration-deferred-items.md`
  summary: Retry a stale or failed reconciliation read after its sole observed confirmation while the transport stays connected.
  evidence: Review BH-03: baseline and current connected paths retry only on another confirmation; a lone stale/error read can remain pending after the model catches up. Qualify bounded retry semantics without mistaking unrelated old Current data for the accepted command.
  status: done 2026-10-30
  resolution: Retained and shared orchestration retry serially at the configured interval after acceptance, qualify Current with the operation witness and drain timers/reads at completion or cancellation. Deterministic sole-confirmation stale/error controls pass independently in both lanes.
  verification: `spec-five-causal-reconciliation-deferred-items.md`; `tests/five-causal-reconciliation-2026-10-30/README.md`. Source qualification remains separate from package publication, owner acceptance and deployment.


- source_spec: `_bmad-output/implementation-artifacts/spec-five-reconciliation-and-migration-deferred-items.md`
  summary: Provide cancellation-aware projection subscription and removal before claiming bounded teardown under stalled transport RPCs.
  evidence: Review BH-08: the existing IProjectionStream/EventStoreSignalRClient SubscribeAsync and UnsubscribeAsync surfaces provide no cancellation token, and the producer JoinGroup/LeaveGroup invocations are uncancellable. Current owned draining waits for them; synthetic delayed tests release them explicitly. Require owner-supported cancellation with no late callback registration and an actual stalled-RPC control before claiming bounded operation/circuit shutdown.
  status: done 2026-10-30
  resolution: EventStore adds compatible cancellation-aware join/leave APIs and revocable callback registrations; Parties forwards supported source capabilities. Actual stalled signal/scoped-detail RPC controls settle cancellation before server release, then verify absence of callbacks after late server completion. Cancelling one join preserves another subscriber. Selected older package transport remains unqualified for bounded teardown; publication/adoption stays explicitly open in DW-100.
  verification: `spec-five-causal-reconciliation-deferred-items.md`; `tests/five-causal-reconciliation-2026-10-30/README.md`. Source qualification remains separate from package publication, owner acceptance and deployment.


- source_spec: `spec-five-causal-reconciliation-deferred-items.md`
  summary: Qualify revocation and draining of raw synchronous callbacks already executing when transport removal begins.
  evidence: Review BH-03/EC-03; the original raw Action dispatch and the new revocation check both allow a delegate already inside Invoke to finish after removal. Captured-but-not-started registrations and Parties-owned asynchronous read effects are separate qualified boundaries. Stronger arbitrary delegate quiescence needs a reentrancy-safe owner protocol and deterministic concurrent proof.
  status: done 2026-11-03
  resolution: Registration entry and revocation share a gate; external removal retains and drains entered calls, including after cancellation or earlier self-removal. Group-wide concurrent self-removals return without mutual waits. Ordinary/scoped controls execute on the actual client.
  verification: `spec-five-subscription-and-package-adoption-deferred-items.md`; `tests/five-subscription-and-package-adoption-2026-11-03/`. Qualification is source-only; publication/adoption and deployed guarantees remain separate.

- source_spec: `spec-five-causal-reconciliation-deferred-items.md`
  summary: Serialize remote group leave and replacement join operations without evicting surviving subscribers.
  evidence: Review BH-04; baseline removal and the current client release local registration ownership before the remote leave, allowing a newer join to precede the older leave. Qualify actual server delivery with concurrent group operations; local callback fencing alone does not settle remote membership ordering.
  status: done 2026-11-03
  resolution: New clients negotiate full connection-local generation-ordered snapshots. Production hub/client tests reorder leave/replacement, preserve same-group and unrelated survivors, replace at quota, and reconnect with and without negotiation.
  verification: `spec-five-subscription-and-package-adoption-deferred-items.md`; `tests/five-subscription-and-package-adoption-2026-11-03/`. Qualification is source-only; publication/adoption and deployed guarantees remain separate.

- source_spec: `spec-five-causal-reconciliation-deferred-items.md`
  summary: Reconcile uncertain remote group joins after cancellation or lost acknowledgement without removing surviving subscribers.
  evidence: Review BH-05; baseline JoinGroup failure rollback and current cancellation can revoke local authority while a server join still finishes later. Source client invocation cancellation does not certify remote group absence. Require an owner-supported acknowledgement/reconciliation protocol and actual remote-membership evidence.
  status: done 2026-11-03
  resolution: Full snapshots retain canceled/lost-ack intent until reconciliation or connection termination. Protocol-owned server inventory retains applied-but-unacknowledged adds and failed removals; real backend fault controls verify repaired raw membership. Legacy ordinary acknowledged leaves retire bookkeeping, while uncertain legacy operations remain explicitly unqualified until connection termination.
  verification: `spec-five-subscription-and-package-adoption-deferred-items.md`; `tests/five-subscription-and-package-adoption-2026-11-03/`. Qualification is source-only; publication/adoption and deployed guarantees remain separate.

### DW-199: Bring the five-verification maintenance spec under the spine I17 six-clause gate

status: done 2026-11-02
origin: Deferred from: code review of spec-8-10-final-readiness-documentation-and-retirement-gate.md (2026-11-01)
source_spec: `_bmad-output/implementation-artifacts/spec-8-10-final-readiness-documentation-and-retirement-gate.md`
severity: medium
archived: 2026-11-15

### DW-200: Decide whether executed DI exclusions should guard the retired projection interfaces again

status: done 2026-11-02
origin: Deferred from: code review of spec-8-10-final-readiness-documentation-and-retirement-gate.md (2026-11-01)
source_spec: `_bmad-output/implementation-artifacts/spec-8-10-final-readiness-documentation-and-retirement-gate.md`
severity: low
archived: 2026-11-15

### DW-201: Reconcile the stale Tenants row in the architecture technology table

status: done 2026-11-02
origin: Deferred from: code review of spec-8-10-final-readiness-documentation-and-retirement-gate.md (2026-11-01)
source_spec: `_bmad-output/implementation-artifacts/spec-8-10-final-readiness-documentation-and-retirement-gate.md`
severity: low
archived: 2026-11-15

### DW-202: Stop the solution build and the Admin UI TestHost from building one EventStore project two ways

status: done 2026-11-02
origin: Deferred from: code review of spec-8-10-final-readiness-documentation-and-retirement-gate.md (2026-11-01), Round 8 decision (a)
source_spec: `_bmad-output/implementation-artifacts/spec-8-10-final-readiness-documentation-and-retirement-gate.md`
severity: medium
archived: 2026-11-15

### DW-203: Keep ClientPackageTests from rewriting the shared restore state of in-repo dependency projects

status: done 2026-11-02
origin: Deferred from: code review of spec-8-10-final-readiness-documentation-and-retirement-gate.md (2026-11-01), Round 8 decision (a)
source_spec: `_bmad-output/implementation-artifacts/spec-8-10-final-readiness-documentation-and-retirement-gate.md`
severity: medium
archived: 2026-11-15

### DW-204: Reconcile current I16 committed-selection assertions and Platform/McpCli gitlink signoff

status: done 2026-11-02
origin: Deferred from: implementation of spec-five-build-and-governance-deferred-items.md (2026-11-02); converted from an unnumbered bullet by the spec 8.10 Round 9 review
source_spec: `_bmad-output/implementation-artifacts/spec-five-build-and-governance-deferred-items.md`
severity: medium
archived: 2026-11-15

### DW-205: Reconcile the DW-182 spec's bookkeeping with its review and successor history

status: done 2026-11-03
origin: Deferred from: code review of spec-8-10-final-readiness-documentation-and-retirement-gate.md (2026-11-02), Round 9
source_spec: `_bmad-output/implementation-artifacts/spec-8-10-final-readiness-documentation-and-retirement-gate.md`
severity: low
archived: 2026-11-15

### DW-206: Cover the caller-catalog branch of the root package fallbacks

status: done 2026-11-03
origin: Deferred from: code review of spec-8-10-final-readiness-documentation-and-retirement-gate.md (2026-11-02), Round 9 (reclassified from patch at owner direction)
source_spec: `_bmad-output/implementation-artifacts/spec-8-10-final-readiness-documentation-and-retirement-gate.md`
severity: medium
archived: 2026-11-15

### DW-207: Make the supervisor fixtures' ready-file handshake atomic

status: done 2026-11-03
origin: Deferred from: spec-8-10-final-readiness-documentation-and-retirement-gate.md Round 10 requalification (2026-11-02); flaky verification, not a review finding
source_spec: `_bmad-output/implementation-artifacts/spec-8-10-final-readiness-documentation-and-retirement-gate.md`
severity: low
archived: 2026-11-15

- source_spec: `spec-five-subscription-and-package-adoption-deferred-items.md`
  summary: Reconcile failed-ingestion source inventory after payload cleanup before certifying complete Memories erasure.
  evidence: Two actual owned runs retain one failed-unit record after sourcePayloads and retainedPayloadReferences reach zero; producer inventory returns HTTP 409 INVENTORY_INCOMPLETE. The endpoint hides the underlying InvalidOperationException. Preserve cleanup refusal and determine the exact producer guard with fault-level diagnostics; no attestation or policy override is authorized.
  status: done 2026-11-11
  implementation_2026_11_11: Fresh admission now records one-use candidate coverage before extraction; tracked writes retain keys without certifying legacy history. Red producer rows fail2/3 before correction, and legacy tracked-write rows fail2/2 before their correction. Expanded source integration71/71 and indexing/restore/deletion unit50/50 pass. Final full owned recovery wrapper passes1/1 with real payload/failed-record cleanup and survivors, without per-unit attestation. Independent review and owner adoption remain pending.
  verification_2026_11_11: `spec-five-memories-proof-and-process-observation-deferred-items.md`; `tests/five-memories-proof-and-process-observation-2026-11-11/`.
  resolution_2026_11_11: Fresh one-use admission retains exact cleanup coverage before extraction without certifying legacy retries. Reviewed owner commit43d2d72f is pushed to Memories main; source integration71/71, adapters50/50 and the full owned recovery wrapper pass without per-unit attestation.
  final_verification: `tests/five-memories-proof-and-process-observation-final-2026-11-11/verification.json`.


- source_spec: `spec-five-subscription-and-package-adoption-deferred-items.md`
  summary: Resolve native gateway stream-read refusal when direct actor inspection reports an available matching source proof.
  evidence: Two focused owned wrappers fail RequireNativeProof stream reads with bare HTTP 503. The diagnostic run independently reads matching persisted proof at head 3, erased false, and authenticated InspectSourceProofAsync returns Available for the same identity. Native batch/remoting/gateway cause remains unproved. Keep native proof and authoritative replay assertions enabled.
  status: done 2026-11-11
  implementation_2026_11_11: Localized the bare503 before controller dispatch: the qualification caller omitted current catalog generation stamps. Typed source proof, native batch/range and later inspection match at stable head3. The caller now derives stamps from actual SDK authority state and uses the exact owned replay tenant grant. Missing/stale generation503 and other-tenant403 remain live controls; both final wrappers pass with native proof and replay. Owner controller/actor guards remain unchanged;149 source safeguards pass. Independent review and owner adoption remain pending.
  verification_2026_11_11: `spec-five-memories-proof-and-process-observation-deferred-items.md`; `tests/five-memories-proof-and-process-observation-2026-11-11/`.
  resolution_2026_11_11: The caller supplies actual SDK catalog-generation stamps and the exact replay tenant grant. SDK native-chain verification is anchored to independent stored actor proof; proof/digest/incarnation mutations refuse. Both owned wrappers pass, missing/older-generation reads retain503, other-tenant replay retains403 and149 owner safeguards pass.
  final_verification: `tests/five-memories-proof-and-process-observation-final-2026-11-11/verification.json`.


- source_spec: `spec-five-subscription-and-package-adoption-deferred-items.md`
  summary: Qualify physical termination or stronger repair for canceled joins against legacy membership peers.
  activated_by_spec: `_bmad-output/implementation-artifacts/spec-five-membership-and-admission-deferrals.md`
  status: done 2026-11-11
  implementation_2026_11_11: Legacy indeterminate RPCs retire their physical transport before convergence. Real ordinary/scoped controls retain replacement identities, delayed completion, callback revocation and survivor delivery. Source Debug passes 63/63; isolated reversed client passes 57/63 with six expected regressions. Matching packages and deployment remain separate.
  verification_2026_11_11: `tests/five-membership-and-admission-final-2026-11-11/`; reviewed source at EventStore d35a4febffbfcead9c0ff096d052b4698d1242db. Matching package/deployment and unknown-history qualification remain separate.
  resolution_2026_11_11: Independent review complete; final focused suites and committed source checks pass. Owning source is published before parent adoption; scope excludes package/deployment parity.
  evidence: Review pass 2 BH2-01; the legacy wire has no generation fence, so an older join can apply after a repair leave. This predates the task and remains explicitly unqualified; retained bookkeeping must not be interpreted as remote absence. Matching protocol-1 producer/client evidence is separate.

- source_spec: `spec-five-subscription-and-package-adoption-deferred-items.md`
  summary: Guarantee standalone runtime-child teardown when final authority receipt persistence fails.
  evidence: Review pass 2 BH2-07; baseline writes runtime.authority.json before both teardown calls in the same finally. A filesystem failure skips child-level teardown. The owned wrapper independently disposes its topology, but standalone configured runs need nested cleanup/failure preservation.
  status: done 2026-11-10
  resolution: The authority receipt is written inside a finalization helper that always runs both owned teardowns afterwards. Serialization, write and teardown failures surface only after both teardowns and only for a completed qualification, so a propagating qualification failure is never replaced. Real unwritable-receipt and injected serialization/primary/survivor teardown controls pass.
  verification: `spec-five-cleanup-readiness-and-processing-paging-deferred-items.md`; `tests/five-cleanup-readiness-and-processing-paging-2026-11-10/`.

- source_spec: `spec-five-subscription-and-package-adoption-deferred-items.md`
  summary: Extend authoritative native stream and replay qualification to every recorded canonical Memories output.
  evidence: Review pass 2 BH2-08; the baseline helper selects UnitIds.Last although refresh records multiple canonical outputs. Both-output qualified REST absence is now tested; native gateway proof/replay remains unqualified due HTTP 503 and needs complete per-output expectations after that refusal is resolved.
  implementation_2026_11_11: Independent revision1/2 CanonicalOutputs authority must match both unit IDs; omission, duplication and wrong revision refuse. Both final wrappers pass native proof, independent actor bytes, actual-prefix first/final replay and stable rereads for both canonical units plus tenant/case streams. Final aggregate model lane41/41 passes; overlapping process reruns are not summed. Independent review and owner adoption remain pending.
  verification_2026_11_11: `spec-five-memories-proof-and-process-observation-deferred-items.md`; `tests/five-memories-proof-and-process-observation-2026-11-11/`.
  status: done 2026-11-11
  resolution_2026_11_11: Both revision1/2 canonical outputs independently pass native chain verification, stored event-byte comparison, actual-prefix first/final replay and stable rereads in both final owned wrappers. Omission and invalid authority refuse; the final native/process model lane passes53/53.
  final_verification: `tests/five-memories-proof-and-process-observation-final-2026-11-11/verification.json`.


- source_spec: `/tmp/parties-release-20261105/parties-runtime-r5/_bmad-output/implementation-artifacts/spec-sync-upgrade-and-release-2026-11-05.md`
  summary: Unverified medium risk that a pathological blocked regular filesystem can outlast synchronous snapshot I/O deadline checks.
  evidence: L2-B6 identifies synchronous regular-file open/read/write operations; actual8191-file source capture/export passes in11.258seconds. A controlled slow-filesystem reproducer is required to establish a practical overrun. No source/runtime qualification is granted by this deferral.
  status: done 2026-11-11
  owner: Hexalith.Platform (reassigned 2026-11-10 by owner decision; ledger-only, no Parties code-fix credit)
  trace_2026_11_10: Parties has no snapshot capture or export code, and the source spec under /tmp no longer exists. The nearest match is Platform 081178aa src/Hexalith.Platform.Composition/PlatformCurrentOwnerSourceState.cs:26-67: Capture and RequireUnchanged check the optional deadline only inside PlatformCurrentOwnerSourceInventory.Read (PlatformCurrentOwnerSourceInventory.cs:14-17,79, before and between git ls-tree calls), then Hash() runs a synchronous File.ReadAllBytes for every eligible input with no further deadline check. spec-sync-upgrade-and-release-2026-11-05.md IB-05 cites the actual 1138-directory/8202-entry owner. A slow-filesystem reproducer and any fix belong in Platform.
  activated_by_snapshot_spec_2026_11_11: `_bmad-output/implementation-artifacts/spec-five-snapshot-history-and-publish-deferrals.md`
  implementation_snapshot_2026_11_11: Owned regular-file leases reproduce approximately three-second caller overruns against a 750ms deadline. Internal owned .NET source measurement now preserves SHA-256 and the cumulative deadline, bounds caller return and reaps the worker. Source Debug controls pass 11/11; isolated reversed SourceState passes 9/11 with exactly two expected lease failures. Independent review and owner publication remain parent-owned.
  verification_snapshot_2026_11_11: `tests/five-snapshot-history-and-publish-2026-11-11/`

  resolution_snapshot_2026_11_11: The owned regular-file lease overrun is reproduced and corrected in pushed Platform 3ad2f29ae50858ba665499568623b557725b9d93. The caller keeps its original deadline while every worker is retained until exit; capture and final hash-worker controls, forced termination failure and copied-child cleanup pass. Final14/14 controls and exact reversed failures are retained. This closes the demonstrated source-measurement boundary, not all possible production filesystem behavior.

- source_spec: `/home/administrator/projects/hexalith/parties/_bmad-output/implementation-artifacts/spec-sync-upgrade-and-release-2026-11-06.md`
  summary: Evaluate fixed digest verification for the manual Dapr diagnostic toolchain archives (unverified medium).
  evidence: B4: version-pinned official HTTPS downloads are present, but no wrong bytes were demonstrated. Settle with an actual mutable-asset/compromise scenario or an applicable checksum policy; preserve the qualified runtime versions and normal failure gates.
  status: done 2026-11-10
  resolution: Already delivered by `2849c5b4`/`4c0167b8`: the lifecycle and startup-diagnostics workflows verify every Dapr archive against the digests Builds pins in Props/dapr-toolchain-sha256.json. They refuse before download when no digest is pinned, and never extract a refused archive. Reconciled this stale entry; no new credit.
  verification: digest verification steps in `.github/workflows/ci-lifecycle-qualification.yml` and `.github/workflows/current-owner-startup-diagnostics.yml`; refusal controls in `tests/ci-lifecycle/test_review_fixes.py` and `tests/ci-lifecycle/test_loop2_fixes.py`, run in the lifecycle lane of `tests/five-paging-readiness-and-evidence-readers-2026-11-10/`.

- source_spec: `/home/administrator/projects/hexalith/parties/_bmad-output/implementation-artifacts/spec-sync-upgrade-and-release-2026-11-06.md`
  summary: Reject lifecycle reacknowledgements whose message ID or descriptor conflicts with the existing correlation.
  evidence: B6: FrontComposer baseline6059af7e GetOrCreateEntry returns an existing correlation unchanged, while TrackAcknowledged can return the newly supplied unmapped message ID. This predates this synchronization; add same-principal changed-message/descriptor tests in the owning follow-up.
  implementation_2026_11_10: Source correction and final regression proof implemented locally: changed messages/descriptors refuse before subscription, transitions or retry guidance; structural clones and retained caller-collection snapshots remain compatible. Owner lifecycle 119/119 and full MCP 529/529 pass. Workflow review, owner push and exact source adoption remain pending. Evidence: `tests/five-lifecycle-and-qualification-2026-11-10/verification.json`; spec `spec-five-lifecycle-and-qualification-deferred-items.md`.
  status: done 2026-11-10
  resolution_2026_11_10: Changed messages and structurally different descriptors refuse before subscriptions, transitions or retry guidance mutate; identical and racing retries retain coherent snapshots. Reviewed owner source 7ace06c5c50406b9021fc95d8d87cf962b5180dd is pushed and selected. Final owner suite: 531/531, zero skips. Published FrontComposer 4.7.6 is unchanged; source follow-up complete.
  verification: `spec-five-lifecycle-and-qualification-deferred-items.md`; `tests/five-lifecycle-and-qualification-2026-11-10/final-verification.json`.

- source_spec: `/home/administrator/projects/hexalith/parties/_bmad-output/implementation-artifacts/spec-sync-upgrade-and-release-2026-11-06.md`
  summary: Enforce FrontComposer lifecycle uniqueness across correlation and message aliases.
  evidence: B7: both baseline6059af7e and current code check dictionaries separately while lookup prioritizes correlations; a new correlation equal to another message can shadow that handle. Cover both alias directions and preserve tenant/user hidden-unknown behavior.
  implementation_2026_11_10: Both aliases reserve under the capacity lock before publication. Both collision directions, foreign owners, equal aliases, conflicting/identical races, capacity and eviction/reuse pass owner controls. Source proof only; review, owner push and exact source adoption remain pending. Evidence: `tests/five-lifecycle-and-qualification-2026-11-10/verification.json`; spec `spec-five-lifecycle-and-qualification-deferred-items.md`.
  status: done 2026-11-10
  resolution_2026_11_10: Both aliases reserve atomically across index roles. Coordinated same/foreign-owner races, equal aliases, capacity, eviction and reuse pass in the reviewed owner source 7ace06c5c50406b9021fc95d8d87cf962b5180dd, pushed and selected. Final owner suite: 531/531, zero skips. Package/deployment qualification remains separate.
  verification: `spec-five-lifecycle-and-qualification-deferred-items.md`; `tests/five-lifecycle-and-qualification-2026-11-10/final-verification.json`.

- source_spec: `/home/administrator/projects/hexalith/parties/_bmad-output/implementation-artifacts/spec-sync-upgrade-and-release-2026-11-06.md`
  summary: Qualify lifecycle ownership/admission behavior under a changing context accessor (unverified medium).
  evidence: B8: ReadCoreAsync captures ownership context before ResolveAsync obtains context again. The ordinary HTTP path has no demonstrated identity mutation. Settle with a supported changing-accessor reproduction, including authentication loss, then choose a bound-context or fail-closed equivalence check.
  implementation_2026_11_10: Supported changing-accessor/authentication-loss regressions reproduce the second-context defect and now pass: the tracker binds the validated reader into internal admission. Unusable/foreign readers and schema refusal retain hidden-unknown behavior. Source proof only; review, owner push and exact source adoption remain pending. Evidence: `tests/five-lifecycle-and-qualification-2026-11-10/verification.json`; spec `spec-five-lifecycle-and-qualification-deferred-items.md`.
  status: done 2026-11-10
  resolution_2026_11_10: Supported changing-accessor and authentication-loss controls settle the claim: ownership and admission share one validated reader, while hidden-unknown and schema refusal remain intact. Reviewed owner source 7ace06c5c50406b9021fc95d8d87cf962b5180dd is pushed and selected; 531/531 MCP controls pass. No ordinary HTTP exploit or deployed behavior is inferred.
  verification: `spec-five-lifecycle-and-qualification-deferred-items.md`; `tests/five-lifecycle-and-qualification-2026-11-10/final-verification.json`.

- source_spec: `_bmad-output/implementation-artifacts/spec-dw-27-invalid-page-failure.md`
  summary: Repair the current source-mapped service-test catalog-selector aliases without weakening source validation.
  evidence: On 2026-11-09, pinned hexalith-module 4.44.13 prepare-build succeeds with HXW010/HXW011 observations, but its generated Debug source environment gives CS0234 for eventstore::Hexalith.EventStore.Queries types at PartiesCatalogGatewaySelectorTests.cs lines 20–22. The source SDK/Parties host compile and the selected-package build plus 952 handler/gateway tests pass. Exact command/environment and diagnostics are retained in tests/dw-27-invalid-page-failure-2026-11-09/validation.json.
  status: done 2026-11-10
  resolution: Already delivered by `0be5b476` (spec-catalog-selector-source-build.md): the selector test resolves the three query types through the global Gateway assembly in both modes. Reconciled this stale entry; no code change and no new credit.
  verification: `tests/hxw006-admin-ui-source-mapping-2026-11-10/verification.json` check `source-selector-tests` (mapped source Debug selector class, exit 0). This batch did not rerun source mode.

- source_spec: `_bmad-output/implementation-artifacts/spec-dw-27-invalid-page-failure.md`
  summary: Reconcile the current dependency observation fitness controls with their immutable historical records.
  evidence: On 2026-11-09, the unchanged package full suite passes 2848 tests, skips 13, and fails four PlatformApiPrerequisitesTests: CommittedSelectionObservations_PreservePackageGraphAndImmutableConsumptionRefusals, Matrix_ValidationEvidenceCommandsAreReproducible, and CommittedSourceSelections_RecordOverridesAndRefuseInvalidImmutableConsumption for McpCli and Platform. Current committed gitlinks and EventStore sprint state differ from the dated expected observations. Preserve historical receipts and investigate the current observation policy; see tests/dw-27-invalid-page-failure-2026-11-09/validation.json.
  status: done 2026-11-10
  resolution: Already delivered by `806ed7b8` (spec-dw-27-prerequisite-observations.md): source observations align with the committed selections, and historical approvals are preserved. The current package suite runs PlatformApiPrerequisitesTests green. Reconciled this stale entry; no new credit.
  verification: `spec-five-paging-readiness-and-evidence-reader-deferred-items.md`; `tests/five-paging-readiness-and-evidence-readers-2026-11-10/`.


- source_spec: `_bmad-output/implementation-artifacts/spec-dw-27-invalid-page-failure.md`
  summary: Assess the processing-history query's existing invalid-cursor classification separately from list/search paging.
  evidence: ReadProcessingPageAsync in src/Hexalith.Parties/Queries/PartySdkQueryService.ProcessingBuckets.cs returns InvalidPage after failed cursor decoding or invalid decoded positions; ProcessingFirstPageWithoutRevisionAuthorityReturnsReadModelUnavailableAsync preserves that response. This predates the current review and is separate from DW-27's list/search goal. A follow-up must decide compatibility before changing the processing-query contract.
  status: done 2026-11-10
  resolution: Owner decision 2026-11-10: processing cursor decode, scope and decoded-position failures return invalid-cursor, aligned with list/search, and are documented in docs/api-contracts.md. Actual stale-cursor and substitute decode controls pass; HTTP 400 query_invalid_page is unchanged.
  verification: `spec-five-cleanup-readiness-and-processing-paging-deferred-items.md`; `tests/five-cleanup-readiness-and-processing-paging-2026-11-10/`.

- source_spec: `_bmad-output/implementation-artifacts/spec-dw-27-invalid-page-failure.md`
  summary: Assess paging-validation precedence for the separate processing-history query.
  evidence: GetProcessingRecordsAsync reads detail and processing models before ReadProcessingPageAsync validates independent page size/offset inputs. Missing detail, model corruption or store failure can take precedence over invalid page sizes, including publicly admitted sizes 101/200. This existing ordering is outside DW-27's list/search change; establish the intended existence/revision precedence before altering it.
  status: done 2026-11-10
  resolution: Owner decision 2026-11-10: unsupported processing page sizes or offsets reject as invalid-page after envelope validation and before any detail or processing read. 48 controls across existing/missing/outage/corrupt models, cursor pairings and the gateway mapping pass.
  verification: `spec-five-cleanup-readiness-and-processing-paging-deferred-items.md`; `tests/five-cleanup-readiness-and-processing-paging-2026-11-10/`.

- source_spec: `spec-published-catalog-sdk-adoption.md`
  summary: Validate the complete released G4 test-result schema before public evidence acceptance.
  evidence: R-B1: the current passing fixture lacks schema-required tool/suite/artifacts/deadlines bindings; require the actual released schema and real-result controls.
  status: done 2026-11-10
  resolution: Both readers now refuse a result missing any top-level or bindings key the released hexalith.test-result.v1 schema requires, using constants bound to its sha256 9773678f...7e39 (Builds 5ec17790). The shared fixture is rebuilt in the genuine hosted shape: 0 full-schema errors, from 18. Missing-key controls fail on the reverted readers. A full-schema check runs when jsonschema and the Builds schema are both present; CI adds no dependency. The unchanged genuine 42690523916 artifact still passes. Complete validation stays with the producer (see the full-validator entry below).
  verification: `spec-five-paging-readiness-and-evidence-reader-deferred-items.md`; `tests/five-paging-readiness-and-evidence-readers-2026-11-10/`.

- source_spec: `spec-published-catalog-sdk-adoption.md`
  summary: Bind persisted public/private G4 aggregate tenant to the declared synthetic tenant.
  evidence: R-B2: validators currently accept any g4t- tenant prefix; use result.bindings.environment.isolation.syntheticTenantId and coherent foreign-tenant refusal controls.
  status: done 2026-11-10
  resolution: Both readers now require populated isolation metadata and exact equality to the issued synthetic tenant. Coherently resealed foreign-tenant and malformed-binding controls pass; the unchanged genuine hosted artifact also passes.
  verification: `spec-five-evidence-and-process-safety-deferred-items.md`; `tests/five-evidence-and-process-safety-2026-11-10/`.

- source_spec: `spec-published-catalog-sdk-adoption.md`
  summary: Bind G4 public image measurements to the issued execution interval.
  evidence: R-B4: the current public verifier accepts a2099measurement timestamp; check actual execution start/end and future-time refusal.
  status: done 2026-11-10
  resolution: Already delivered by the prior integration-evidence correction: measurements are bounded by the persistence interval and ordered after image start. All 24 public reader controls and the unchanged genuine hosted artifact pass; reconciled this stale entry without changing the reader.
  verification: `spec-five-harness-and-identity-deferred-items.md`; `tests/five-harness-and-identity-2026-11-10/`.

- source_spec: `spec-published-catalog-sdk-adoption.md`
  summary: Propagate the lifecycle qualification deadline through both nested persistence operations.
  evidence: R-B7: LifecycleQualificationTests creates240s cancellation but nested persistence and recheck use independent120s lifetimes; add bounded cancellation at the shared operation boundary.
  status: done 2026-11-10
  resolution: Initial persistence and recheck now receive the same lifecycle token and link it with runner/test cancellation under the existing 120-second cap. Existing native facts exercise expired admission and caller cancellation during a real stalled HTTP body read; native reporter identities are preserved.
  verification: `spec-five-harness-and-identity-deferred-items.md`; `tests/five-harness-and-identity-2026-11-10/`.

- source_spec: `_bmad-output/implementation-artifacts/spec-qualify-eventstore-4.0.4-for-mcpcli.md`
  summary: Run the lifecycle controller safety tests automatically.
  evidence: medium; resumed review BH1. No checked workflow invokes the full tests/ci-lifecycle discovery; the verification-gap layer independently confirms the process-birth refusal test is omitted. This later lifecycle work predates this resumed qualification and is independent of the 4.0.4 offline job. Parent probes and full triage: `tests/eventstore-4.0.4-resumed-2026-11-09/receipt.json` relative to the source spec.
  status: done 2026-11-10
  resolution: Already delivered: ordinary main/PR CI and diagnostic qualification both run full tests/ci-lifecycle discovery. Reconciled the stale entry after executing all 111 controls, including process-birth refusal and the workflow registration guards. No workflow change was needed.
  verification: `spec-five-evidence-and-process-safety-deferred-items.md`; `tests/five-evidence-and-process-safety-2026-11-10/`.

- source_spec: `_bmad-output/implementation-artifacts/spec-qualify-eventstore-4.0.4-for-mcpcli.md`
  summary: Determine whether the supplemental public/private result readers need the full released contract validator.
  evidence: maybe-false (medium unverified); resumed review BH2. Both readers accept their intentionally minimal synthetic fixtures. The owning CLI produces the real result first; no malformed production result was demonstrated. Trace that released producer/validator contract and construct a reachable invalid artifact to settle the claim. Parent probes and full triage: `tests/eventstore-4.0.4-resumed-2026-11-09/receipt.json` relative to the source spec.
  status: done 2026-11-10
  resolution: Settled by trace: not needed. Builds TestResultWriter.cs:194-200 validates every generated result against the embedded released schema (same sha256 9773678f...7e39, format validation required) before File.Move publishes it, so a schema-invalid result cannot come from the producer. After-the-fact tampering can recompute every hash, so a reader-side validator adds no authenticity. The stdlib required-key guard catches producer drift without a CI dependency.
  verification: `spec-five-paging-readiness-and-evidence-reader-deferred-items.md`; `tests/five-paging-readiness-and-evidence-readers-2026-11-10/`.

- source_spec: `_bmad-output/implementation-artifacts/spec-qualify-eventstore-4.0.4-for-mcpcli.md`
  summary: Bind native TRX timestamps and execution identity to the current integration owner.
  evidence: medium; resumed review BH3. The supplemental public validator accepts a resealed report with all required names but Times in 1900. Its name/counter checks do not bind the native report to the current functional observation interval. This is a later integration-reader issue. Parent probes and full triage: `tests/eventstore-4.0.4-resumed-2026-11-09/receipt.json` relative to the source spec.
  status: done 2026-11-10
  resolution: Both readers now bind report/case times and matching reporter execution definitions to the owner-issued interval and persistence observation; retained real xUnit TRX compatibility and resealed refusal controls pass.
  verification: `spec-five-integration-evidence-deferred-items.md`; `tests/five-integration-evidence-2026-11-10/`.

- source_spec: `_bmad-output/implementation-artifacts/spec-qualify-eventstore-4.0.4-for-mcpcli.md`
  summary: Require selector compatibility observations in the private current-owner reader.
  evidence: medium; resumed review BH4. The public reader now refuses false after a concurrent correction; the private reader still accepts selectorCompatibilityObserved=false in the parent probe. Preserve the other session correction and defer only the remaining private-reader issue. Parent probes and full triage: `tests/eventstore-4.0.4-resumed-2026-11-09/receipt.json` relative to the source spec.
  status: done 2026-11-10
  resolution: The private reader requires selectorCompatibilityObserved to be the boolean true; absent, false, numeric and string substitutes are refused.
  verification: `spec-five-integration-evidence-deferred-items.md`; `tests/five-integration-evidence-2026-11-10/`.

- source_spec: `_bmad-output/implementation-artifacts/spec-qualify-eventstore-4.0.4-for-mcpcli.md`
  summary: Reject boolean and non-integer sequence/count representations in integration evidence.
  evidence: medium; resumed review BH5. Parent probes confirm both public/private readers accept metadataSequence=true and eventCount=1.0. Equality to len(events) does not enforce the advertised integer representation. This affects later evidence readers, not the 4.0.4 codec/build proof. Parent probes and full triage: `tests/eventstore-4.0.4-resumed-2026-11-09/receipt.json` relative to the source spec.
  status: done 2026-11-10
  resolution: Both readers require JSON integer eventCount, metadataSequence and sequenceNumber values before exact count/order comparison.
  verification: `spec-five-integration-evidence-deferred-items.md`; `tests/five-integration-evidence-2026-11-10/`.

- source_spec: `_bmad-output/implementation-artifacts/spec-qualify-eventstore-4.0.4-for-mcpcli.md`
  summary: Bound public runtime and functional observation times to their recorded execution interval.
  evidence: medium; resumed review BH6. The public reader accepts measuredAtUtc in 2999 and observedAtUtc in 1900; its only measurement ordering check compares image start with measurement. The offline cohort job does not use this reader. Parent probes and full triage: `tests/eventstore-4.0.4-resumed-2026-11-09/receipt.json` relative to the source spec.
  status: done 2026-11-10
  resolution: Both readers bind functional observation time to the current persistence case; the public reader additionally requires persistence-case start <= image measurement <= functional observation and preserves exact image-start ordering.
  verification: `spec-five-integration-evidence-deferred-items.md`; `tests/five-integration-evidence-2026-11-10/`.

- source_spec: `_bmad-output/implementation-artifacts/spec-qualify-eventstore-4.0.4-for-mcpcli.md`
  summary: Enforce loaded-process and copied-output assembly scopes in the private evidence reader.
  evidence: medium; resumed review BH7. Parent probes relabel both inventories copied-static-image without refusal. The public reader enforces their distinct scopes, while the private reader currently checks identities/hashes alone. Parent probes and full triage: `tests/eventstore-4.0.4-resumed-2026-11-09/receipt.json` relative to the source spec.
  status: done 2026-11-10
  resolution: The private reader requires bounded nonempty inventories with loaded-native-test-process and copied-native-composition-output scopes, preserving existing identity/hash checks.
  verification: `spec-five-integration-evidence-deferred-items.md`; `tests/five-integration-evidence-2026-11-10/`.

- source_spec: `_bmad-output/implementation-artifacts/spec-qualify-eventstore-4.0.4-for-mcpcli.md`
  summary: Determine whether lifecycle metadata can reach a symlinked parent after directory admission.
  evidence: maybe-false (medium unverified); resumed review BH8. The standalone read() follows a symlinked parent in a parent probe. private_directory() rejects linked ancestor paths during admission, so hostile hosted-path reachability is unproven. Trace every caller and demonstrate a post-admission directory replacement to settle it. Parent probes and full triage: `tests/eventstore-4.0.4-resumed-2026-11-09/receipt.json` relative to the source spec.
  status: done 2026-11-10
  resolution: Confirmed and fixed. A parent probe showed read() returned replacement bytes after a post-check parent-symlink, file-symlink or hard-link swap, and it followed a static linked parent. All 18 metadata callers go through read(), which now holds each ancestor as an O_PATH descriptor and opens the next component with O_NOFOLLOW, then checks size and link count on the descriptor it reads. The peer claim digest now hashes those same held bytes instead of reopening the claim by name. Linked-parent and swap controls fail on the reverted reader; existing symlink, hard-link, oversized and missing outcomes are unchanged.
  verification: `spec-five-paging-readiness-and-evidence-reader-deferred-items.md`; `tests/five-paging-readiness-and-evidence-readers-2026-11-10/`.

- source_spec: `_bmad-output/implementation-artifacts/spec-qualify-eventstore-4.0.4-for-mcpcli.md`
  summary: Determine the required Dapr executable archive integrity policy for diagnostic workflows.
  evidence: maybe-false (medium unverified); resumed review BH10. The workflows download exact release URLs over HTTPS without a separate pinned digest. No altered executable or failed release authenticity condition was demonstrated. Establish the owner supply-chain requirement and trusted digest source before treating this hardening proposal as a confirmed defect. Parent probes and full triage: `tests/eventstore-4.0.4-resumed-2026-11-09/receipt.json` relative to the source spec.
  status: done 2026-11-10
  resolution: Already delivered by `2849c5b4`/`4c0167b8`: the policy is digest verification against the Builds-pinned Props/dapr-toolchain-sha256.json, refusing before download or extraction. Reconciled this stale entry; no new credit.
  verification: digest verification steps in `.github/workflows/ci-lifecycle-qualification.yml` and `.github/workflows/current-owner-startup-diagnostics.yml`; refusal controls in `tests/ci-lifecycle/test_review_fixes.py` and `tests/ci-lifecycle/test_loop2_fixes.py`, run in the lifecycle lane of `tests/five-paging-readiness-and-evidence-readers-2026-11-10/`.

- source_spec: `_bmad-output/implementation-artifacts/spec-qualify-eventstore-4.0.4-for-mcpcli.md`
  summary: Reconcile ordinary public evidence-reader source expectations with current committed gitlinks.
  evidence: high; resumed review VG3. Parent probe confirms validate() refuses current Platform e39a9a2587ec150d550510763ab69db305d13fdb and Builds 27145e52ffab5623198ba5efdab5cdb71aa42d28 before artifact inspection, since it requires historical published identities. This blocks the broader public gate and belongs to separate dependency/publication reconciliation; the 4.0.4 offline job is independent. Parent probes and full triage: `tests/eventstore-4.0.4-resumed-2026-11-09/receipt.json` relative to the source spec.
  status: done 2026-11-10
  resolution: Already delivered by `a69fa179`/`0ec80012`: the public reader requires Platform 081178aa and Builds 5ec17790, which equal the committed root gitlinks, and the unchanged genuine hosted artifact passes validate(). Reconciled this stale entry; no new credit.
  verification: `spec-five-paging-readiness-and-evidence-reader-deferred-items.md`; `tests/five-paging-readiness-and-evidence-readers-2026-11-10/`.


- source_spec: `_bmad-output/implementation-artifacts/spec-sync-upgrade-and-release-2026-11-05.md`
  summary: Diagnostic workflow refuses synchronized Builds checkout (medium; pre-existing later/concurrent work).
  evidence: The snapshot initializes the root Builds gitlink 27145e52ffab5623198ba5efdab5cdb71aa42d28 but requires 3c8096180ecf2aa539ac454815efbfceb8a92822. This is a later source-adoption mismatch after the completed 50904cc4 release; reconcile measured runtime authority and checkout selection without blindly blessing a new tuple. Review findings R-B01, R-E02; durable triage in tests/sync-release-2026-11-05-closure-2026-11-09/review-triage.json.
  status: done 2026-11-10
  resolution: Already delivered by `a69fa179`/`0ec80012`: current-owner-startup-diagnostics requires the committed Builds gitlink 5ec17790 rather than the historical 3c809618 checkout. Reconciled this stale entry; no new credit.
  verification: the Builds pin in `.github/workflows/current-owner-startup-diagnostics.yml` equals `git ls-tree HEAD references/Hexalith.Builds` (5ec17790).

- source_spec: `_bmad-output/implementation-artifacts/spec-sync-upgrade-and-release-2026-11-05.md`
  summary: Mandatory public verifier refuses synchronized source tuple (high; pre-existing later/concurrent work).
  evidence: The CI caller supplies root gitlinks e39a9a2587ec150d550510763ab69db305d13fdb and 27145e52ffab5623198ba5efdab5cdb71aa42d28, while validate requires 0f4e27f1f78310bd731c10c19dc51bb1e0345d44 and 3c8096180ecf2aa539ac454815efbfceb8a92822 before reading evidence. The public gate was introduced in 71f61d89cf9a1aa3a60e2065f913b95b4b2a639b after this release. Review findings R-B02, R-E01, R-V02; durable triage in tests/sync-release-2026-11-05-closure-2026-11-09/review-triage.json.
  status: done 2026-11-10
  resolution: Already delivered by `a69fa179`/`0ec80012`: the mandatory public verifier now expects the committed Platform 081178aa / Builds 5ec17790 tuple that CI supplies. Reconciled this stale entry; no new credit.
  verification: PLATFORM/BUILDS in `scripts/verify-public-package-integration.py` equal the committed gitlinks; `artifact-compatibility` in `tests/five-paging-readiness-and-evidence-readers-2026-11-10/verification.json`.

- source_spec: `_bmad-output/implementation-artifacts/spec-sync-upgrade-and-release-2026-11-05.md`
  summary: Ownership marker initialization can leak a preparation directory (medium; pre-existing later/concurrent work).
  evidence: 18dd525c3ee80b065bb410bc639cef89f15f163a moved marker creation/write outside the cleanup try. An I/O failure can leave an occupied directory that DeleteOwnedDirectory cannot authenticate. The released 50904cc4 source retained its initialization catch; this is a later regression. Review findings R-B03; durable triage in tests/sync-release-2026-11-05-closure-2026-11-09/review-triage.json.
  status: done 2026-11-10
  resolution: Initialize markers in private sibling staging and atomically admit complete ownership. Partial initialization and admission failures clean only that staging directory; competing and foreign owners survive. Controls verify partial writes, retries, late file/directory claims, cleanup refusal and unreaped-process retention.
  verification: `spec-five-harness-and-identity-deferred-items.md`; `tests/five-harness-and-identity-2026-11-10/`.

- source_spec: `_bmad-output/implementation-artifacts/spec-sync-upgrade-and-release-2026-11-05.md`
  summary: Split private catalog source staging lacks executed GenerateAsync regression (medium; pre-existing later/concurrent work).
  evidence: Preverified: existing cleanup cases invoke RunAsync via reflection, and normal CI selects configuration/cleanup classes without executing GenerateAsync. Program.cs references PublishedCatalogArtifactCohort in another source, so reverting to Program-only staging evades the selected tests but breaks runtime generation. This is a preserved concurrent development-catalog change outside the completed release snapshot. Review findings R-V01; durable triage in tests/sync-release-2026-11-05-closure-2026-11-09/review-triage.json.
  status: done 2026-11-10
  resolution: Ordinary CI now executes actual GenerateAsync against selected split CatalogBuilder sources and coherent package owners, checking the receipt, SDK pin, source/owner bytes and hashes. Added the required root Platform checkout; isolated package children retain exact cohort checks while excluding inherited source-mapping hooks.
  verification: `spec-five-harness-and-identity-deferred-items.md`; `tests/five-harness-and-identity-2026-11-10/`.
  validation_followup_2026_11_10: The former source Debug IntegrationTests HXW006 blocker recorded by the resolving harness spec is now fixed. Actual GenerateAsync and all 13 preparation/cleanup cases pass in both source Debug and package Release; see `tests/hxw006-admin-ui-source-mapping-2026-11-10/verification.json`. Original November 10 receipts remain historical and unchanged.

- source_spec: `_bmad-output/implementation-artifacts/spec-sync-upgrade-and-release-2026-11-05.md`
  summary: Canceled asset-staging test can leave its MSBuild process running (medium; pre-existing later/concurrent work).
  evidence: NativeAdminUiAssetStagingTests StageAsync awaits WaitForExitAsync with the test token but has no kill/wait finally; Process.Dispose does not terminate the child. Outer directory deletion can race the still-running child. This test was added after the completed release, in the preserved November 9 preparation work. Review findings R-E03; durable triage in tests/sync-release-2026-11-05-closure-2026-11-09/review-triage.json.
  status: done 2026-11-10
  resolution: Staging reuses the existing exclusive process supervisor, awaits termination/reaping and drains output under a separate cleanup deadline before fixture deletion. Caller cancellation is distinguished from cleanup timeout. Real MSBuild cancellation, detached-child/parent-exit and unchanged asset controls pass.
  verification: `spec-five-evidence-and-process-safety-deferred-items.md`; `tests/five-evidence-and-process-safety-2026-11-10/`.

- source_spec: `_bmad-output/implementation-artifacts/spec-published-catalog-sdk-adoption.md`
  summary: Reject a missing identity observation when UTC moves behind its source observation during re-admission.
  evidence: medium; second resumed blind review S-B9. PartyIdentityQueryService returns Missing after the second admission on its empty-state path without the completedAt >= ObservedAt check used on its populated-state path. A clock rollback during that admission can make the source observation future-dated. This pre-existing identity authority behavior is independent of catalog SDK adoption; add a controlled TimeProvider rollback case before changing domain semantics.
  status: done 2026-11-10
  resolution: The empty-source branch compares its single completion UTC sample with the authoritative observation before returning Missing. Controlled rollback/equality/forward tick cases pass with authority valid throughout; all 325 identity handler controls pass.
  verification: `spec-five-harness-and-identity-deferred-items.md`; `tests/five-harness-and-identity-2026-11-10/`.

- source_spec: `_bmad-output/implementation-artifacts/spec-published-catalog-sdk-adoption.md`
  summary: Establish pre-Build SDK composition cleanup under a fault after successful finalization.
  evidence: maybe-false (medium unverified); final review F-B5. The live concurrent case exercises finalization and current failure paths explicitly dispose failed composition, but a fault injected between completed composition and BuildAsync completion is needed to prove or disprove an unowned private directory when no application instance is returned. Trace testing-builder disposal and the DI factory lifetime; do not claim a confirmed leak without that outcome.
  status: done 2026-11-10
  resolution: Confirmed and fixed: a BuildAsync fault after successful finalization retained the private catalog directory (red-proof), and a built but never-started application released it only through asynchronous DI disposal after fixture disposal returned. The fixture now releases the pending owned composition before builder disposal; bootstrap disposal shares one attempt and keeps the owned-process refusal. Both actual finalization facts pass.
  verification: `spec-five-cleanup-readiness-and-processing-paging-deferred-items.md`; `tests/five-cleanup-readiness-and-processing-paging-2026-11-10/`.

- source_spec: `_bmad-output/implementation-artifacts/spec-published-catalog-sdk-adoption.md`
  summary: The existing consumer JSON-download-failure browser case intermittently clicks Export before Blazor interactivity is ready.
  evidence: Unchanged tests/e2e/specs/consumer-portal-routes.spec.ts:477 passed after a configured retry, then failed once in three focused retries-disabled executions. The trace records the click during initial Blazor WebSocket connection, the initial export-ready status remains unchanged, and the operation is never retried by the test. A readiness fix should retain exactly one domain export request and all failure/retry guidance assertions.
  status: done 2026-11-10
  resolution: A shared helper waits for the FrontComposer shell interactive marker before Export in this case and the sibling export case, retaining one export request and all guidance assertions. Five retries-disabled repeats pass 125/125 consumer-portal cases, including 5/5 for this case.
  verification: `spec-five-cleanup-readiness-and-processing-paging-deferred-items.md`; `tests/five-cleanup-readiness-and-processing-paging-2026-11-10/`.

- source_spec: `spec-published-catalog-sdk-adoption.md`
  summary: Bind native loaded-assembly observations to the disk PE module identity before attributing its hash to loaded code.
  evidence: C-B6; NativeAssemblyObservations.Write records assembly.ManifestModule.ModuleVersionId but hashes assembly.Location without comparing the actual disk PE MVID; disk replacement can misattribute bytes.
  status: done 2026-11-10
  resolution: Native diagnostics compare the disk PE MVID to the loaded module before hashing the same held stream. The real loaded-copy/replacement control passes without entering the global Hexalith inventory; existing native reporter names and count remain unchanged.
  verification: `spec-five-evidence-and-process-safety-deferred-items.md`; `tests/five-evidence-and-process-safety-2026-11-10/`.

- source_spec: `spec-published-catalog-sdk-adoption.md`
  summary: Signal lifecycle tool processes through stable process handles rather than a check followed by numeric PID signalling.
  evidence: C-B7; qualify-disposable-ci.py signal_tool_processes checks /proc birth before os.kill, leaving a process-exit/reuse interval; use a stable pidfd and add real process replacement controls.
  status: done 2026-11-10
  resolution: The controller opens a pidfd before checking birth, signals only through that handle and closes it on every path. Real exit/replacement, foreign-birth, successful-delivery and failure controls pass; withdrawal-before-AppHost-stop ordering is preserved.
  verification: `spec-five-evidence-and-process-safety-deferred-items.md`; `tests/five-evidence-and-process-safety-2026-11-10/`.

- source_spec: `spec-five-cleanup-readiness-and-processing-paging-deferred-items.md`
  summary: Decide whether processing history should refuse a nonblank cursor combined with offset zero, as list/search do.
  evidence: low; review finding. IsSupportedProcessingPaging accepts Offset 0 with a cursor while list/search TryResolvePaging rejects any offset with a cursor as invalid-cursor. This pre-existing processing behavior is now documented as accepted; changing it alters the public contract and needs an owner decision.
  status: done 2026-11-10
  resolution: Owner decision 2026-11-10: a nonblank cursor with offset 0 is invalid-page before any detail or processing read, matching the EventStore gateway and the existing processing offset rule; docs/api-contracts.md updated. The new (10, 0, cursor) row reaches the store in all four states on the reverted code and now passes; a null offset with a cursor is unchanged.
  verification: `spec-five-paging-readiness-and-evidence-reader-deferred-items.md`; `tests/five-paging-readiness-and-evidence-readers-2026-11-10/`.

- source_spec: `spec-five-cleanup-readiness-and-processing-paging-deferred-items.md`
  summary: Wait for FrontComposer interactivity before the remaining consumer-portal edit, consent and erasure interactions.
  evidence: medium if real, unobserved; review finding. The /me/edit Save changes, /me/consent Marketing emails and /me/privacy Delete my data cases interact right after prerendered content appears; no flake was observed in 125 retries-disabled runs. Settle with a reproduced flake or trace, then apply tests/e2e/helpers/interactive-shell.ts at those sites.
  status: done 2026-11-10
  resolution: Settled with a reproduction. With circuit negotiation delayed, the unguarded consent and erasure cases fail on HEAD: the click is lost and no command is issued. The edit cases were incidentally protected because fill waits for the editable input. A new control holds blazor.web.js and shows a pre-interactive click issues no command on all three routes. expectInteractiveShell now precedes all four sites, keeping one domain request and the status assertions.
  verification: `spec-five-paging-readiness-and-evidence-reader-deferred-items.md`; `tests/five-paging-readiness-and-evidence-readers-2026-11-10/`.

- source_spec: `spec-five-paging-readiness-and-evidence-reader-deferred-items.md`
  summary: Apply the held-descriptor policy to qualification metadata writes and directory admission.
  evidence: medium; review finding (pre-existing). write() and private_directory() in scripts/qualify-disposable-ci.py check ancestors for links by name, then mkdir, mkstemp(dir=...) and os.replace by path. That leaves the check-then-use interval this change closed for read(). Hosted roots come from the Builds helper's real_path job roots, so hostile reachability is unproven; add a post-admission swap control before changing the writer.
  status: done 2026-11-10
  resolution: write(), private_directory() and the launch publicResult now share read()'s held O_PATH ancestor walk. Missing components are made 0o700 with mkdir(dir_fd=); the temporary file is created O_CREAT|O_EXCL|O_NOFOLLOW 0o600 in the held parent, fsynced and renamed with src_dir_fd/dst_dir_fd. A parent that no longer resolves to the held directory is refused before the rename, and a destination entry that is not the written file afterwards is removed and refused. On the reverted script, parent swaps after the check and after admission, temporary-entry swaps before the rename and a linked publicResult parent all write through the link or succeed (6 failures, 1 error); all are refused now. Destination-entry swaps were already replaced rather than followed and stay pinned.
  verification: `spec-five-admission-interactivity-and-process-containment-deferred-items.md`; `tests/five-admission-interactivity-and-process-containment-2026-11-10/`.

- source_spec: `spec-five-paging-readiness-and-evidence-reader-deferred-items.md`
  summary: Bind the CI owner receipt read to the checked path in the Builds integration helper.
  activated_by_spec: `_bmad-output/implementation-artifacts/spec-five-membership-and-admission-deferrals.md`
  status: done 2026-11-11
  implementation_2026_11_11: Builds admits private bounded receipt and metadata bytes once through held directories, rejecting links, FIFOs, directories, permissive modes and conflicting owners. Parties delegates directly to that admission. Owner and consumer controls retain path swaps; public-package publication constants stay fixed. Source adoption and exact final revision signoff remain parent work.
  verification_2026_11_11: `tests/five-membership-and-admission-final-2026-11-11/`; reviewed source at Builds 539b10ab0f884888ae4aeba0edb829dd59f707d6. Matching package/deployment and unknown-history qualification remain separate.
  resolution_2026_11_11: Independent review complete; final focused suites and committed source checks pass. Owning source is published before parent adoption; scope excludes package/deployment parity.
  evidence: low; review finding (pre-existing, Builds-owned). Qualification.issued() checks the receipt with is_symlink() by name, and the pinned Builds receipt_owner() then reads real_path(receipt).read_text(), which reopens it and resolves links. Fix in Hexalith.Builds, then adopt it; Parties must not edit the submodule.

- source_spec: `spec-five-paging-readiness-and-evidence-reader-deferred-items.md`
  summary: Add a circuit-negotiation-held consumer control, and decide the pre-interactive edit form submission.
  evidence: low; review finding plus probe. The committed control holds blazor.web.js as specified, where Fluent elements are inert. Holding _blazor/negotiate instead lets the scripts load: Save then submits the edit form natively (POST /me/edit) and reloads the page, discarding typed values without a command, while consent and erasure clicks are lost. The guarded cases now wait; a negotiation-held control and the native-submit UX need a separate decision.
  status: done 2026-11-10
  resolution: Owner decision 2026-11-10: until RendererInfo.IsInteractive, the edit fieldset and Save, both consent switches and Delete my data render disabled with aria-disabled true, matching FrontComposer's generated command forms. A new control holds POST _blazor/negotiate after Fluent's elements are defined, then presses Enter in First name and force-clicks Save, a switch and Delete my data: the controls stay disabled, no command or native POST is issued and the values are kept. On the reverted pages all three cases fail, and a probe records POST /me/edit with the typed value lost for both Enter and Save. bUnit Static and Server renderer cases pin both states. The blazor.web.js-held control remains, with forced clicks past the now-disabled buttons. The admin form is deferred separately.
  verification: `spec-five-admission-interactivity-and-process-containment-deferred-items.md`; `tests/five-admission-interactivity-and-process-containment-2026-11-10/`.

- source_spec: `spec-five-admission-interactivity-and-process-containment-deferred-items.md`
  summary: Gate the admin create/edit party form until the circuit is interactive.
  evidence: medium; owner decision 2026-11-10 recorded the same hazard without changing the admin page. src/Hexalith.Parties.AdminPortal/Components/CreateEditPartyPage.razor:35-148 renders an EditForm with a per-instance FormName whose fieldsets and Submit button are disabled only by _submitting/_detailsUnavailable, so a pre-interactive Save or Enter can submit natively, as /me/edit did. Apply the RendererInfo.IsInteractive gate with a negotiation-held admin control.
  status: done 2026-11-10
  resolution: Until RendererInfo.IsInteractive, all five fieldsets, Save and Cancel render disabled (Save and Cancel with aria-disabled true) and SubmitAsync returns without a command, as FrontComposer's generated command forms do. A new control holds POST _blazor/negotiate on /admin/parties/new and /admin/parties/ada-lovelace/edit, presses Enter in First name and force-clicks Save: the fieldsets, Save and Cancel stay disabled, no create/update command or native POST is issued and the values are kept; after release they are enabled. On the reverted page both cases fail, and a probe records POST to each route with the typed value lost for both Enter and Save. bUnit Static and Server rows for create and edit render through a new AdminPortalBunitContext (interactive default), now the base of both classes that render the page; the Static rows fail on the reverted page. The existing create, edit and validation e2e cases wait for interactivity before filling.
  verification: `spec-five-interactivity-gates-dcp-stop-timing-and-lifecycle-admission-deferred-items.md`; `tests/five-interactivity-gates-dcp-stop-timing-and-lifecycle-admission-2026-11-10/`.

- source_spec: `spec-five-admission-interactivity-and-process-containment-deferred-items.md`
  summary: Decide whether the remaining prerendered consumer actions need the interactivity gate.
  evidence: low; implementation observation. The owner decision gated only the edit fieldset and Save, the consent switches and Delete my data. Export my data, Cancel deletion request while a deletion is pending, and the load-failure Retry buttons (EditMyProfilePage.razor:51-55, MyConsentPage.razor:47-51) still accept pre-interactive clicks that are lost without a command or native POST; the e2e cases that use Export and Cancel already wait for interactivity.
  status: done 2026-11-10
  resolution: Owner decision 2026-11-10 ("Gate them"): Export my data, Download JSON, Cancel deletion request and the three load-failure Retry buttons (/me, /me/edit and /me/consent) render disabled with aria-disabled true until RendererInfo.IsInteractive. New negotiation-held rows for Export and for Cancel deletion (pending erasure fixture) keep the control disabled with no command or native POST and leave the export idle and the request pending; both fail on the reverted pages, where the controls are enabled. bUnit Static and Server rows cover Export, Download (reached through the export callback), Cancel deletion and all three Retry buttons (MyProfilePageTests now renders through ConsumerPortalBunitContext); every Static row fails on the reverted pages, as do the three Retry Server rows (no aria-disabled). The download-cancellation helper and the privacy accordion case now wait for interactivity before Export. The equally ungated admin command panels are a new deferral.
  verification: `spec-five-interactivity-gates-dcp-stop-timing-and-lifecycle-admission-deferred-items.md`; `tests/five-interactivity-gates-dcp-stop-timing-and-lifecycle-admission-2026-11-10/`.

- source_spec: `spec-five-admission-interactivity-and-process-containment-deferred-items.md`
  summary: Exercise the ordinary-profile subreaper launcher's stop timing under live DCP.
  evidence: medium; remaining gate of the closed CLI wrapper quiescence entry. The dapr-subreaper launcher is proved by process-only controls (adoption, forwarded SIGTERM, post-grace SIGKILL, launcher identity) and a direct real-CLI probe, but no unskipped test starts the ordinary profile under DCP: local health E2E cases are statically skipped and CI ordinary runs select the dapr-session mTLS launcher. Run an ordinary-profile topology through the launcher and record DCP stop timing against the 10 s grace and the 30 s quiescence budget, including whether DCP escalates to SIGKILL before the launcher has reaped its children.
  evidence_2026_11_10: A new opt-in test (Topology/PartiesOrdinaryLauncherStopTimingTests, gated by PARTIES_ORDINARY_TOPOLOGY_TESTS=true and never set in CI) starts the default ordinary fixture, asserts the launcher DaprPath, stops the fixture and records each *-dapr-cli worker's exit time, the DCP-reported launcher exit status (143 vs 137), whether daprd outlived the launcher and the total stop time against the 10 s and 30 s budgets; a readiness failure still times the owned teardown. The local run (Docker 29.8.2, dapr 1.19.1, package-mode Release on a freshly prepared 4.2.0 runtime cohort) never reaches a DCP stop: the ordinary profile fails before Build in finalize-package-catalog, where PartiesDevelopmentCatalogBootstrap.CompleteCoreAsync (:360-361) finds no modeled project for the receiver invocation CallerAppId sample-blazor-ui (InvalidOperationException: Sequence contains no matching element). No launcher started, so no stop timing exists and the entry stays open behind the new ordinary catalog entry; an earlier attempt stopped on the stale 4.1.0 prepared cohort. Before a retry, refresh the prepared runtime cohort with `scripts/prepare-aspire-runtime-hosts.sh --configuration Release` and run the test without rebuilding the hosts. Evidence: `tests/five-interactivity-gates-dcp-stop-timing-and-lifecycle-admission-2026-11-10/ordinary-launcher-stop-timing.json`.
  status: done 2026-11-10
  resolution: The freshly prepared package Release 4.2.0 ordinary topology reaches readiness and its opt-in live DCP timing test passes 1/1 with zero skips. All five captured launchers finish with status 143, none is skipped, no worker survives and no daprd outlives its launcher. Last worker exit is 9638.2 ms, observed quiescence 10070.6 ms (30 s budget), total stop 13608.6 ms; launchers exit 111.7–140.3 ms after their DCP stopping observations. The test now requires a ready topology, so partial-startup teardown can retain diagnostics without qualifying the gate. No CI opt-in or launcher grace changed. Retained JSON: ordinary-launcher-stop-timing.json in the verification packet.
  verification: `spec-five-ordinary-topology-admin-actions-and-state-checks-deferred-items.md`; `tests/five-ordinary-topology-admin-actions-and-state-checks-2026-11-10/`.

- source_spec: `spec-five-admission-interactivity-and-process-containment-deferred-items.md`
  summary: Check owner and mode when qualification directory admission accepts an existing component, and bind a freshly made component to the directory it created.
  evidence: low; review finding D1 (pre-existing). held_directory(create=True) refuses links but admits any existing component regardless of owner or permission bits, as baseline mkdir(parents=True, exist_ok=True) did; a component it creates is then reopened by name, so a same-user writer could substitute a different real directory between mkdir and open. Settle with a leaf-level fstat owner/mode check (shared ancestors such as /tmp must stay admissible) and a swap control.
  status: done 2026-11-10
  resolution: private_directory() requires its target, existing or just made, to be owned by geteuid() with no 0o077 bits, and refuses with a ValueError naming the path; pre-existing shared ancestors are admitted as before. held_directory(create=True) reopens each component it made O_RDONLY|O_DIRECTORY|O_NOFOLLOW in its held parent and admits it only as an empty directory with those properties, checked through that descriptor; a component made concurrently by another caller is admitted as an existing one. On the reverted script, the foreign-owner, group-bit and other-bit leaves and a mkdir-then-swap to a 0o755 or a non-empty directory (intermediate and leaf) are all admitted (7 failures on Python 3.14 and 3.12); all are refused now. Residual: Linux has no mkdir that returns a descriptor, so an empty 0o700 directory of the same user substituted between the mkdir and the reopen is still admitted.
  verification: `spec-five-interactivity-gates-dcp-stop-timing-and-lifecycle-admission-deferred-items.md`; `tests/five-interactivity-gates-dcp-stop-timing-and-lifecycle-admission-2026-11-10/`.

- source_spec: `spec-five-admission-interactivity-and-process-containment-deferred-items.md`
  summary: Apply the held-descriptor policy to the qualification lock files and the launch-record existence check.
  evidence: low; review finding D2 (pre-existing, outside the write()/private_directory() entry). scripts/qualify-disposable-ci.py:1001 opens attachments.lock and provisioning.lock with Path.open('a+') by path, following links and using the umask mode, and launch() checks Path(item['launchRecord']).exists() by name (:695) before the held publicResult create. Hosted reachability is unproven; add a link/swap control before changing them.
  status: done 2026-11-10
  resolution: attachments.lock and provisioning.lock are opened O_RDWR|O_CREAT|O_NOFOLLOW|O_CLOEXEC 0o600 in the held diagnostics directory and must be single-link regular files before flock; there is no O_EXCL, so an existing lock is reused on the inode the tool locks. launch() requires launchRecord to share publicResult's parent and refuses any lstat-visible entry at the record name in the held parent, including a dangling link. On the reverted script, symlinked (live or dangling), FIFO, directory and hard-linked locks are followed or used (8 failures, 2 errors), an ordinary lock is created 0o664, and a dangling or separate-parent launchRecord is launched (2 failures); all are refused or private now.
  verification: `spec-five-interactivity-gates-dcp-stop-timing-and-lifecycle-admission-deferred-items.md`; `tests/five-interactivity-gates-dcp-stop-timing-and-lifecycle-admission-2026-11-10/`.

- source_spec: `spec-five-interactivity-gates-dcp-stop-timing-and-lifecycle-admission-deferred-items.md`
  summary: Let the ordinary package profile finalize its development route catalog so the default topology fixture can start.
  evidence: medium; implementation observation (pre-existing). The default PartiesAspireTopologyFixture (ordinary profile) fails before Build in finalize-package-catalog: PartiesDevelopmentCatalogBootstrap.CompleteCoreAsync (:360-361) resolves each receiver invocation's CallerAppId with Single over modeled projects. The eventstore gateway's DaprComponents/accesscontrol.yaml grants CallerAppId sample-blazor-ui, but the ordinary model (EnableEventStoreSampleUi=false) has sidecar projects only for eventstore, eventstore-admin, eventstore-admin-ui, parties and tenants (InvalidOperationException: Sequence contains no matching element; derived by a focused model probe, not committed). The selector-binding path is compiled for source mode and the 4.1.0/4.2.0 packages; the complete mTLS profile is not exercised here (CI aspire-tests run the complete mTLS profile). A retry first needs a fresh prepared runtime cohort from `scripts/prepare-aspire-runtime-hosts.sh --configuration Release`. The live-DCP ordinary launcher stop-timing entry depends on this. Trace: `tests/five-interactivity-gates-dcp-stop-timing-and-lifecycle-admission-2026-11-10/ordinary-launcher-stop-timing.json`; probe: `tests/five-interactivity-gates-dcp-stop-timing-and-lifecycle-admission-2026-11-10/ordinary-catalog-caller-probe.log.gz`.
  status: done 2026-11-10
  resolution: Receiver() filters both the private ACL and its invocation observations against selected Dapr identity values, after deny-bearing input validation. Ordinary and suffixed ordinary regression rows fail before the fix by retaining absent sample-blazor-ui; complete rows retain their grants. All 16 final catalog configuration controls pass in source Debug and package Release, including an omitted caller's deny refusal and unchanged original ACL bytes. Package model/cleanup controls pass 91 cases (four separate mTLS live opt-ins remain skipped), and the default ordinary live topology reaches readiness without enabling sample UI or optional services.
  verification: `spec-five-ordinary-topology-admin-actions-and-state-checks-deferred-items.md`; `tests/five-ordinary-topology-admin-actions-and-state-checks-2026-11-10/`.

- source_spec: `spec-five-interactivity-gates-dcp-stop-timing-and-lifecycle-admission-deferred-items.md`
  summary: Decide whether the admin command panels need the interactivity gate.
  evidence: low; owner decision 2026-11-10 ("Gate them") kept them out of scope. PartiesAdminPortal, ConsentManagementPanel, RestrictionActionsPanel, PartyGdprOperationsPanel, PortabilityExportPanel and ProcessingRecordsPanel render FluentButton actions with no RendererInfo.IsInteractive condition. None hosts an EditForm, so a pre-interactive click is lost rather than submitted natively. Apply the consumer pattern (disabled plus aria-disabled) with negotiation-held controls, or record why they stay ungated.
  status: done 2026-11-10
  resolution: All six admin action surfaces require RendererInfo.IsInteractive in addition to their existing capability, busy and party-state guards. Standalone consent, restriction, export and processing panels also guard callbacks. Static/Server controls reproduce enabled prerender actions before the fix; all 339 AdminPortal tests pass in both prepared source Debug and package Release. A held-negotiation browser control covers parent navigation, GDPR actions, restrictions, a seeded active consent's revoke, export and processing records; together with the two form cases it passes 15/15 across five repeats with retries disabled. The full browser UI lane passes 79/79.
  verification: `spec-five-ordinary-topology-admin-actions-and-state-checks-deferred-items.md`; `tests/five-ordinary-topology-admin-actions-and-state-checks-2026-11-10/`.

- source_spec: `spec-five-interactivity-gates-dcp-stop-timing-and-lifecycle-admission-deferred-items.md`
  summary: Re-derive the committed source selections and the current-owner reader binding after the 5e006a14 gitlink bump.
  evidence: medium; verification observation (pre-existing at 5e006a14, which moved eight root gitlinks). scripts/test_current_owner_integration.py test_reader_schema_constants_are_bound_to_the_committed_builds_gitlink fails on Python 3.14 and 3.12 because RESULT_SCHEMA_BUILDS_COMMIT (scripts/verify-current-owner-integration.py:38) still names Builds 5ec17790 while HEAD records 11f8534f; the schema-hash sibling still passes against the checkout. PlatformApiPrerequisitesTests CommittedSourceSelections_RecordOverridesAndRefuseInvalidImmutableConsumption (McpCli, Platform) and CommittedSelectionObservations_PreservePackageGraphAndImmutableConsumptionRefusals (AI.Tools) fail because CurrentSelectedGitlinks and the recorded selection predate the bump. None of these files changed here.
  status: done 2026-11-10
  resolution: Explicit user delegation ("fix", 2026-11-10). CI build-and-test also failed at Prepare module build: the advanced Platform d7c74e8a had no release tag (HXW011) and pinned Builds da4e896b against the advanced Builds 11f8534f (HXW009), and verify-public-package-integration accepts only the published Platform 081178aa with Builds 5ec17790. Builds and Platform are reset to that v4.47.0 / v1.9.0 pair, so RESULT_SCHEMA_BUILDS_COMMIT binds again unchanged, and prepare-build reports Success. AI.Tools, EventStore, FrontComposer, McpCli, Memories and Tenants keep their forward origin/main advances, signed in .gitlink-signoff.tsv by claude-agent. The matrix gains a 2026-11-10 current source observation, the 2026-11-09 one becomes history, and PlatformApiPrerequisitesTests binds dated rows to the identities current when they were written.

- source_spec: `spec-five-interactivity-gates-dcp-stop-timing-and-lifecycle-admission-deferred-items.md`
  summary: Apply the held-descriptor policy to the remaining by-path qualification state checks, starting with recover_launch's launch-record poll.
  evidence: low; review finding D1 (BH11, pre-existing). launch() now refuses any lstat-visible launchRecord entry in the held parent, but recover_launch (scripts/qualify-disposable-ci.py:739-741) still polls Path(expected).exists() on the same record, following links. Other qualification state is also checked by path with exists() (journal :578, receipt :796/:892/:1014, markers :835, terminal :864, attachments :907/:910). Hosted reachability is unproven; add a link/swap control per site before changing it.
  status: done 2026-11-10
  resolution: Optional qualification reads now catch only FileNotFoundError around held byte admission; present JSON must be an object. Journal/inputs, current-to-archived state fallback, receipt presence/admission, launch recovery, execution markers, cancellation terminals, attachments and public-result emptiness decisions refuse unsafe entries instead of following absence/poll branches. recover_launch validates its held record without reopening it. Terminal refusal is caught before cleanup_owned so exact owner cleanup still executes. A replay against the frozen baseline preserves 29 passing controller controls and exposes 16 failed assertions plus two incorrect error outcomes in new per-site controls. All 137 lifecycle tests pass afterward, including actual-process recovery. The separate Builds-owned receipt reopen remains deferred.
  verification: `spec-five-ordinary-topology-admin-actions-and-state-checks-deferred-items.md`; `tests/five-ordinary-topology-admin-actions-and-state-checks-2026-11-10/`.

- source_spec: `spec-five-interactivity-gates-dcp-stop-timing-and-lifecycle-admission-deferred-items.md`
  summary: Re-anchor the shared portal display formatter e2e spec on the accordion markup the /me and admin detail pages now render.
  evidence: low; post-review verification observation (pre-existing). tests/e2e/specs/shared-portal-display-formatters.spec.ts waits for a section[dl] headed 'Record dates' on /me and 'Summary' on the admin party detail, but MyProfilePage.razor:149 renders Record dates as a FluentAccordionItem Header; both cases time out with element(s) not found on package-mode Release (this change edits neither block). The spec is outside CI's npm run test:ui set, so nothing gates it. Evidence: `tests/five-interactivity-gates-dcp-stop-timing-and-lifecycle-admission-2026-11-10/post-review/e2e-a11y-formatters.log.gz`.
  status: done 2026-11-10
  resolution: The formatter spec selects a unique Fluent accordion item by its header and a direct dl, requires a unique definition list and term, and supports the consumer's nested definition wrappers. It waits for shell interactivity before actions and explicitly expands GDPR operations before nested assertions. Both browser cases pass with retries disabled, preserving compact admin dates, plain consumer dates, No-to-Yes restriction transitions and an empty date of birth. Missing or duplicate items fail instead of being masked by first().
  verification: `spec-five-ordinary-topology-admin-actions-and-state-checks-deferred-items.md`; `tests/five-ordinary-topology-admin-actions-and-state-checks-2026-11-10/`.

- source_spec: `spec-five-ordinary-topology-admin-actions-and-state-checks-deferred-items.md`
  summary: Enroll the shared portal formatter browser controls in the maintained CI UI scripts.
  evidence: low; review finding BH3, pre-existing. tests/e2e/package.json test:ui and test:portals omit shared-portal-display-formatters.spec.ts, although both repaired cases pass when selected directly. CI calls test:ui, so those cases can become stale independently again. Add the file to the intended maintained gate and qualify its CI execution.
  status: done 2026-11-10
  implementation_2026_11_10: Both test:ui and test:portals include the formatter spec. Pinned-toolchain CI UI gate passes 81/81 with retries disabled; both formatter cases execute. Temporary formatter assertion injections produce exit 1 in both maintained commands, and the original file is restored before final green. Workflow review remains pending. Evidence: `tests/five-lifecycle-and-qualification-2026-11-10/verification.json`; spec `spec-five-lifecycle-and-qualification-deferred-items.md`.
  resolution_2026_11_10: Both maintained commands discover and execute both formatter cases. Pinned Node 24.22.1/npm 11.19.1 local CI-shaped UI gate passes 81/81 without retries; injected formatter failures make both commands exit 1. Review is complete; original formatter bytes are restored.
  verification: `spec-five-lifecycle-and-qualification-deferred-items.md`; `tests/five-lifecycle-and-qualification-2026-11-10/final-verification.json`.

- source_spec: `spec-five-ordinary-topology-admin-actions-and-state-checks-deferred-items.md`
  summary: Refuse incomplete CLI and runtime capture in ordinary launcher timing qualification.
  evidence: medium; review finding BH7, pre-existing observer behavior. CaptureDescendants tolerates per-process I/O failures and the test does not require both cli and daprd roles for each launcher. The executed current packet has both roles for all five resources and all exits are observed, so its qualification stands. Add a controlled descendant-read failure and require incomplete observations to refuse qualification before a future run can count.
  status: done 2026-11-10
  implementation_2026_11_10: Hardened observer records read/identity/role failures, continues siblings, and requires CLI plus daprd for every launcher before timing qualifies after cleanup. Eleven focused controls pass; ten fail against an extracted copy of original suppression behavior. The separate fresh live ordinary timing rerun and review remain pending. Evidence: `tests/five-lifecycle-and-qualification-2026-11-10/verification.json`; spec `spec-five-lifecycle-and-qualification-deferred-items.md`.
  resolution_2026_11_10: Read/identity/role refusals are retained and every launcher requires CLI plus daprd capture. Twelve focused controls pass, including same-traversal children and empty-role rows. Actual live runner controls pass 2/2: complete capture qualifies and injected incomplete capture refuses after owned quiescence, exit-143 launchers and application disposal, with distinct retained diagnostics. Two pre-existing observer concerns remain separately deferred.
  verification: `spec-five-lifecycle-and-qualification-deferred-items.md`; `tests/five-lifecycle-and-qualification-2026-11-10/final-verification.json`.

- source_spec: `spec-five-lifecycle-and-qualification-deferred-items.md`
  summary: Determine whether a real ordinary-launcher procfs task enumeration can return an empty set while omitted descendants remain relevant.
  evidence: Review BH1, medium unverified and pre-existing: both the original traversal and extracted helper accept an empty task-directory array without a refusal. Other branches can supply the required roles. No real procfs empty-task observation was demonstrated; settle with an owned Linux process/task-exit reproducer before changing the guard.
  implementation_2026_11_11: Confirmed on real Linux procfs: an iterator opened before owned parent exit returns an empty task set while the owned child survives. Capture refuses empty enumeration, and the reproducer awaits owned child cleanup. The original observer fails the new empty-task controls; the final41-control aggregate and2/2 ordinary live controls pass. Independent review remains pending.
  verification_2026_11_11: `spec-five-memories-proof-and-process-observation-deferred-items.md`; `tests/five-memories-proof-and-process-observation-2026-11-11/`.
  status: done 2026-11-11
  resolution_2026_11_11: Real procfs parent exit produces empty enumeration while the owned child survives. Capture refuses; early cancellation/malformed acquisition controls retain bounded cleanup. Final model53/53 and ordinary live2/2 pass, with no surviving owned workers.
  final_verification: `tests/five-memories-proof-and-process-observation-final-2026-11-11/verification.json`.


- source_spec: `spec-five-lifecycle-and-qualification-deferred-items.md`
  summary: Revalidate process lifetimes across ordinary-launcher identity, role and descendant observations.
  evidence: Review BH2/E1, pre-existing medium: a controlled reflection harness changes simulated start identities during comm reads, and the unchanged traversal records stale identities for CLI/daprd without capture refusal; exit checks then regard replacements as gone. This ordering predates extraction. Qualify an actual process-lifetime-change boundary and retain fail-closed reread coverage without weakening cleanup ownership. Current complete live evidence observed no such churn.
  implementation_2026_11_11: An owned Linux user/PID namespace reproduces reuse of one numeric PID with different kernel start identities during a role read. Parent/child lifetime rereads refuse mixed observations while preserving independent siblings and owned cleanup. The final41-control aggregate and2/2 ordinary live controls pass, including complete-tree eligibility and post-cleanup refusal. Independent review remains pending.
  verification_2026_11_11: `spec-five-memories-proof-and-process-observation-deferred-items.md`; `tests/five-memories-proof-and-process-observation-2026-11-11/`.
  status: done 2026-11-11
  resolution_2026_11_11: Real PID reuse in a verified owned user/PID namespace refuses mixed lifetimes; direct/inherited markers refuse before mutation. Retained-root identity mismatch and independent-sibling controls pass. Final model53/53 and ordinary live2/2 retain cleanup and complete-tree eligibility.
  final_verification: `tests/five-memories-proof-and-process-observation-final-2026-11-11/verification.json`.


- source_spec: `spec-five-memories-proof-and-process-observation-deferred-items.md`
  summary: Establish whether fresh producer admission can reuse an identity having only unregistered historical chunk/NL artifacts.
  activated_by_spec: `_bmad-output/implementation-artifacts/spec-five-membership-and-admission-deferrals.md`
  status: open
  implementation_2026_11_11: Real authenticated Dapr scheduling reuses a completed workflow whose real chunk activity left an unregistered historical vector. Scheduler and annotation admission now refuse unregistered existing histories while matching tracked lost-ack admissions remain recoverable. The two owner classes pass 64/64; unknown purged/unavailable histories remain unqualified because bounded current metadata cannot distinguish a never-used identity from a purged historical one.
  verification_2026_11_11: `tests/five-membership-and-admission-final-2026-11-11/`; reviewed source at Memories c4addf98c6a4017d54e0c3aaeb3b57a52f82bffa. Matching package/deployment and unknown-history qualification remain separate.
  remaining_gate_2026_11_11: Retained-history reuse and one-schedule lost-ack recovery are corrected and independently reviewed; purged/unavailable history and unproved concurrent historical creation remain open. No completeness or writer-drain attestation is supplied.
  evidence: Review BH1/EC1; medium unverified. Current normal callers generate fresh GUID/ULID identities and failed retry admission is excluded. Reproduce a real scheduler/workflow identity reuse with no checked base hashes, then test whether modern provenance leaves historical vectors after cleanup. Do not add scans or grant legacy completeness from a synthetic collision alone.

  activated_by_snapshot_spec_2026_11_11: `_bmad-output/implementation-artifacts/spec-five-snapshot-history-and-publish-deferrals.md`
  implementation_snapshot_2026_11_11: Actual Dapr workflow purge leaves real historical chunks and NL artifacts. Negative workflow metadata no longer creates modern per-unit completeness: existing independently reconciled source coverage is required, and the legacy NL base key joins the atomic collision check. Unknown-source deletion refuses and preserves historical/foreign bytes. Fresh reconciled sources and tracked lost acknowledgements remain covered; source correction awaits independent review/publication.
  verification_snapshot_2026_11_11: `tests/five-snapshot-history-and-publish-2026-11-11/`
  review_resolution_snapshot_2026_11_11: The proposed source-wide prerequisite was rejected and removed: it blocks ordinary production cleanup and source-B reconciliation still grants false completeness to source-A historical chunks. Production fresh behavior is preserved. Only the legacy-NL base-key collision is corrected here; purged/concurrent/cross-source identity safety stays open pending per-unit authority or old-writer exclusion.
  final_verification_snapshot_2026_11_11: `tests/five-snapshot-history-and-publish-2026-11-11/final-verification.json`; independent false-success proof in `review-cross-source/`.
  implementation_2026_11_15: The configured Memories issuer now reserves immutable generation-qualified tenant/unit authority atomically before writes; purged history and bare markers grant no completeness. Real Dapr purge/reuse retains complete chunk/NL hashes on refusal, while tracked lost-ack recovery remains covered.
  verification_2026_11_15: `tests/five-publisher-catalog-authority-2026-11-15/final-verification.json`; reviewed final source lanes pass with zero targeted skips.
  remaining_gate_2026_11_15: Matching package publication/adoption and a real operator-established generation/writer cutover remain external; disposable source evidence does not attest production exclusion.

  qualification_process_2026_11_16: Real chunk and NL activities complete historical workflows before actual history purge and worker replacement. Same-source and independently complete source-B reuse cannot acquire missing exact-unit authority; actual cleanup refuses with every historical/survivor field hash retained. Production inventory, package/adoption and writer exclusion remain open.
  verification_process_2026_11_16: `tests/five-process-erasure-boundaries-2026-11-16/`.

  qualification_2026_11_22: Two Memories 4.1.0 producer cases purged actual Dapr workflow history and retried with the same or a different source URI. Both refused publication and complete cleanup while preserving the historical and survivor hashes. Production inventory and writer exclusion remain open. See `spec-five-backfill-and-released-memories-deferrals.md`.
  followup_repeatable_2026_11_22: The maintained runner executes both actual Dapr purge and reuse variants with a private scheduler and placement service. Production inventory and writer exclusion remain open. See `spec-repeat-backfill-and-memories-deferrals.md`.
  recovery_batch_2026_11_23: The maintained producer check requires both same-source and changed-source reuse after real workflow purge. Both cases passed at the package revision. Production inventory and writer exclusion remain open. See `spec-ten-deferred-recovery-and-runtime-checks.md`.

- source_spec: `spec-five-memories-proof-and-process-observation-deferred-items.md`
  summary: Qualify child-parent membership when a listed PID is reused before the first child birth-identity read.
  activated_by_spec: `_bmad-output/implementation-artifacts/spec-five-membership-and-admission-deferrals.md`
  status: done 2026-11-11
  implementation_2026_11_11: Real owned-namespace foreign-parent PID reuse now refuses attribution before role retention. Child/parent lifetimes bracket the PPid read; malformed/missing relationships and independent siblings are covered. Strict Release/package process classes pass 37/37; isolated reversed capture passes 30/37 with seven expected regressions and owned cleanup.
  verification_2026_11_11: `tests/five-membership-and-admission-final-2026-11-11/`; reviewed source at Parties code 22592d671259699f073666ed59d18480bdc9df13. Matching package/deployment and unknown-history qualification remain separate.
  resolution_2026_11_11: Independent review complete; final focused suites and committed source checks pass. Owning source is published before parent adoption; scope excludes package/deployment parity.
  evidence: Review BH5; medium unverified and pre-existing ordering. Current rereads bind observations after the first identity sample; they do not bind the original children-list membership to that sampled lifetime. Retain an owned Linux foreign-parent PID-reuse boundary and cleanup outcome before introducing a new relationship check.

- source_spec: `spec-five-memories-proof-and-process-observation-deferred-items.md`
  summary: Audit namespace prerequisites for the maintained CI/default lane that collects the Linux PID-reuse reproducer.
  activated_by_spec: `_bmad-output/implementation-artifacts/spec-five-membership-and-admission-deferrals.md`
  status: done 2026-11-11
  implementation_2026_11_11: The local topology/all lane collects the complete IntegrationTests project; focused CI selectors omit the namespace class. Real child-scoped unshare EPERM and missing-executable controls distinguish ordinary unsupported skips from strict failures. Successful entry followed by child failure cannot pass. Strict process classes pass 37/37 with no skips; docs retain the explicit qualification selector.
  verification_2026_11_11: `tests/five-membership-and-admission-final-2026-11-11/`; reviewed source at Parties code 22592d671259699f073666ed59d18480bdc9df13. Matching package/deployment and unknown-history qualification remain separate.
  resolution_2026_11_11: Independent review complete; final focused suites and committed source checks pass. Owning source is published before parent adoption; scope excludes package/deployment parity.
  evidence: Review BH9; medium unverified. The qualified local host supports user/PID namespaces and passes, and tests/README.md declares those prerequisites. Determine whether the actual maintained lane runs this fact on an unsupported host; retain a concrete namespace-start refusal before changing selection or capability handling.

- source_spec: `_bmad-output/implementation-artifacts/spec-five-membership-and-admission-deferrals.md`
  summary: Qualify concurrent historical workflow creation between an absent history read and fresh admission.
  evidence: Review B2/E1; high unverified and pre-existing exclusion gap. Existing/running history is refused, but an older untracked producer could theoretically create and complete the same identity after an absent read. Demonstrate a real owned two-producer interleaving and retained-artifact cleanup outcome before adding an exclusion protocol. Current retained-history proof does not establish writer drain, purged history or production completeness.
  activated_by_snapshot_spec_2026_11_11: `_bmad-output/implementation-artifacts/spec-five-snapshot-history-and-publish-deferrals.md`
  implementation_snapshot_2026_11_11: Two actual Dapr producers complete older history after the captured absent lookup and before modern admission. Unknown-source candidate provenance remains incomplete and actual cleanup refuses while chunk/NL and survivor bytes remain. This corrects the reproduced false-completeness outcome; it introduces no exclusion contract and proves no older-writer drain after an independent attestation.
  verification_snapshot_2026_11_11: `tests/five-snapshot-history-and-publish-2026-11-11/`
  review_resolution_snapshot_2026_11_11: The proposed source-wide prerequisite was rejected and removed: it blocks ordinary production cleanup and source-B reconciliation still grants false completeness to source-A historical chunks. Production fresh behavior is preserved. Only the legacy-NL base-key collision is corrected here; purged/concurrent/cross-source identity safety stays open pending per-unit authority or old-writer exclusion.
  final_verification_snapshot_2026_11_11: `tests/five-snapshot-history-and-publish-2026-11-11/final-verification.json`; independent false-success proof in `review-cross-source/`.
  implementation_2026_11_15: Actual older Dapr producers complete between a real absent lookup and ordinary/annotation admission. Missing exact-unit authority refuses complete erasure and discovery no longer mutates historical hashes before refusal. Configured generation issuance uses the same Redis boundary for ordinary, annotation, directory and event paths.
  verification_2026_11_15: `tests/five-publisher-catalog-authority-2026-11-15/final-verification.json`; reviewed final source lanes pass with zero targeted skips.
  remaining_gate_2026_11_15: Production writer exclusion is an operator-owned external prerequisite; this batch attests only its owned synthetic writers and units.

  qualification_process_2026_11_16: An actual absent lookup precedes completion of the actual older chunk/NL producer. Its observed exit and a distinct replacement precede ordinary/annotation admission. Missing exact-unit authority still blocks complete erasure while all historical and survivor hashes remain unchanged. No production older-writer exclusion is attested.
  verification_process_2026_11_16: `tests/five-process-erasure-boundaries-2026-11-16/` retains the ordered checkpoints and process/backing identities.
  qualification_2026_11_22: Both ordinary and annotation admission passed the deterministic Redis/Dapr interleaving at the source revision of the Memories 4.1.0 packages. Each case preserved the existing chunk bytes after reconnection and refused historical cleanup authority. Production writer exclusion remains open. See `spec-read-model-and-memories-recovery-qualification.md`.
  recovery_batch_2026_11_23: The maintained nightly selection now exercises ordinary and annotation admission both within a process and across producer replacement after the absent-history read. All four cases passed against the released producer source. Production older-writer exclusion remains open. See `spec-ten-deferred-recovery-and-runtime-checks.md`.

- source_spec: `_bmad-output/implementation-artifacts/spec-five-snapshot-history-and-publish-deferrals.md`
  summary: Establish per-unit historical identity authority across source changes without blocking ordinary fresh production cleanup.
  evidence: Review E1/D1, high verified and pre-existing. Actual historical source-A workflow purge, independently reconciled empty source B, and reused tenant/unit identity grant modern provenance; real deletion returns true while chunk7 survives with the same complete persisted hash. Source coverage is not unit authority. The rejected blanket prerequisite also breaks ordinary cleanup because qualification endpoints are non-Production. A new owner-approved per-unit freshness or old-writer exclusion protocol is required; no negative scan or synthetic source attestation supplies it. Evidence: `tests/five-snapshot-history-and-publish-2026-11-11/review-cross-source/`.
  status: open
  implementation_2026_11_15: Source-B coverage cannot authorize source-A unit erasure. Exact-unit records retain tenant/unit/generation, original producer binding and external exclusion evidence across source changes, purge and deletion. Missing configuration cannot borrow another producer receipt. Historical cleanup requires exact-unit inventory/evidence and conditional authority replacement.
  verification_2026_11_15: `tests/five-publisher-catalog-authority-2026-11-15/final-verification.json`; reviewed final source lanes pass with zero targeted skips.
  remaining_gate_2026_11_15: A real historical inventory and verified writer exclusion remain open for existing deployments; no production mutation, attestation or deployment was performed.

  qualification_producer_restart_2026_11_16: An isolated owner-component tenant/case captures source-A/source-B exact key hashes, original provenance, both settled inventories and bare historical artifacts before producer replacement. The exact running owner assembly then receives the persisted same-tenant/unit workflow input with only SourceUri changed and refuses admission with unit-ownership-producer-conflict; original authority and both sources' hashes survive. Independently, complete source B cannot grant a bare historical source-A unit exact authority or cleanup completeness. Real owner admission/discovery seams retain that unknown obligation until verified owned backing disposal; this direct contract evidence is distinct from the main lane's live HTTP cleanup.
  remaining_gate_producer_restart_2026_11_16: Legitimately qualified same-unit cleanup remains allowed under the existing per-unit contract. Real historical inventory, verified old-writer exclusion, source contract publication/adoption, owner acceptance and deployed qualification remain open. The isolated expected refusal does not mask either main-party or unrelated-survivor API teardown.
  verification_producer_restart_2026_11_16: `tests/five-producer-restart-deferred-items-2026-11-15/review-final/` retains independent original/source-B artifact hashes, exact Server/shared dependency identities and successful main/survivor API teardown plus owned backing disposal.
  runner_interruption_goal_2026_11_16: `_bmad-output/implementation-artifacts/spec-five-runner-interruption-deferred-items.md`.
  implementation_runner_interruption_2026_11_16: The cross-source checkpoint retains original/source-B authority and field-hash evidence across actual runner SIGINT without granting historical completeness. Fixture worker custody includes direct consumer/bootstrap launches and teardown-discovered marked orphans; cleanup permanently closes late SDK startup admission. External recovery authority is issued before creation; inherited runner/consumer lineage and exact labels retain incremental and failure custody. After live backing/attachment and byte audits, final held-pidfd authorization requires the current owned stopped producer, fresh persisted state and phase expiry. Independent closure includes anonymous volumes while preserving named/unrelated volumes and a foreign sentinel. Emergency reconciliation cannot qualify success.
  remaining_gate_runner_interruption_2026_11_16: Status remains open for publication/adoption, real historical inventory, older-writer exclusion, deployment and owner acceptance. Disposable backing removal supplies no physical business-erasure claim.
  verification_runner_interruption_2026_11_16: Historical review-loop 2/source 39: `tests/five-runner-interruption-2026-11-16/review-2/` binds one unchanged isolated current-layout Release wrapper/prepared/actual Runtime.IntegrationTests child cohort. Six actual SIGINT cases, 32 process, 88 cleanup, 38+ 22 exact consumer, 5 startup, 7 configuration and 5 queue controls, real persisted-state refusal/restoration, ordinary six-restart wrapper/actual child, coordination cancellation and all four live modes pass with zero targeted skips or main emergency recoveries. Independent exact readback confirms 325 captured lifetimes, 36 containers, 6 networks and 12 anonymous volumes absent. All final jobs were awaited/their scratch removed; semantic false-closure/wrong-session controls pass. Prior v1/review-1/source 27/nativeDebug/intermediate failures remain historical; original 47/49/51 authenticated SDK custody remains unestablished. Observed native MSB4018/readiness refusal justifies the retained explicit Release fallback; old NU1109 is historical. Interrupted business work and all existing production/publication/historical-inventory/writer-exclusion/deployment/owner-acceptance gates remain OPEN. Superseded by final qualification below.
  verification_runner_interruption_final_2026_11_17: Final qualification: `tests/five-runner-interruption-2026-11-16/review-final/` binds isolated d0/source 39 and one unchanged explicit Release wrapper/prepared/Runtime.IntegrationTests child cohort. All six actual SIGINT cases, 32 process, 101 cleanup, 38+22 consumer, 5 startup, 7 configuration and 5 queue controls, real state refusal/restoration, ordinary six-replacement wrapper/actual child, controlled cancellation and four live modes pass. Independent closure finds 320 lifetimes, 36 containers, 6 networks and 12 anonymous volumes absent; full input/helper pre/post readback is unchanged, final jobs are awaited and scratch removed. Native d0 writer-lease/disposal failure and 41/105880 drifts, both earlier100/101 suites and all prior outcomes remain unqualified or historical. Explicit invocation pins do not adopt current defaults. Original47/49/51 authenticated SDK custody stays unestablished. Interrupted business work and every existing publication/adoption, historical-inventory, older-writer-exclusion, deployment/workload/key/trust-custody and owner-acceptance gate remain OPEN.

  qualification_2026_11_22: Five Memories 4.1.0 producer cases verified that legitimate issued authority survives source and lifecycle changes, while source-only coverage, bare markers and invalid reconciliation evidence cannot establish exact-unit authority. Deployed historical inventory and writer exclusion remain open. See `spec-five-backfill-and-released-memories-deferrals.md`.
  followup_repeatable_2026_11_22: The maintained runner verifies the five cross-source authority cases, including all three historical marker variants. Deployed historical inventory and writer exclusion remain open. See `spec-repeat-backfill-and-memories-deferrals.md`.
  recovery_batch_2026_11_23: The runner checks all three historical-marker variants and rejects borrowed authority from an unconfigured producer. Six authority cases passed against the released producer source. Existing deployments still require historical inventory and verified writer exclusion. See `spec-ten-deferred-recovery-and-runtime-checks.md`.

- source_spec: `_bmad-output/implementation-artifacts/spec-sync-release-2026-11-13.md`
  summary: Qualify the exact EventStore 5.0.0 catalog/host/selector capabilities before admitting that current catalog family to Parties runtime gates.
  status: done 2026-11-15
  disposition_2026_11_15: Superseded by the approved retirement of 5.0 support. Fallback selects the qualified 5.1/8/4/6 cohort; no 5.0 capability qualification or admission is claimed.
  evidence: Directory.Build.targets intentionally closes unknown cohorts; upstream Builds 00d91d526ec54c0269a9abdfff7c9c8a5f7f80da now supplies exact retained SDK4.2 Parties/Platform views while shared defaults remain SDK5. Real native/protocol qualification is required before changing those guards.
  implementation_2026_11_15: Approved support decision selects exact 5.1.0 as the standalone fallback and preserves caller/catalog precedence. Explicit 5.0.0 remains refused. Exact positive/negative cohort controls pass and the explicitly selected 5.1.0 Release/package native runtime control passes.
  verification_2026_11_15: `tests/five-publisher-catalog-authority-2026-11-15/final-verification.json`; reviewed final source lanes pass with zero targeted skips.
  remaining_gate_2026_11_15: No 5.0.0 admission or deployment is authorized. Source, package and production evidence remain distinct.


- source_spec: `_bmad-output/implementation-artifacts/spec-sync-release-2026-11-13.md`
  summary: Preserve evaluated AssemblyName support when generalizing the owner publisher helper.
  status: done 2026-11-15
  resolution_2026_11_15: Reviewed evaluated identity fix passes all 14 publisher controls and an actual custom-name SDK executable build/resolution/run.
  evidence: Pre-existing `scripts/verify-eventstore-publish.py:owner_assembly` requires the TargetPath basename to match the project stem; custom AssemblyName is unsupported. All currently selected fixed owner projects use default names, so no current release failure depends on this limitation.
  implementation_2026_11_15: One bounded MSBuild JSON evaluation binds TargetPath to evaluated AssemblyName using the build configuration/properties. Real default/custom identities pass; malformed, mismatched, missing and symlinked outputs refuse with bounded private diagnostics.
  verification_2026_11_15: `tests/five-publisher-catalog-authority-2026-11-15/final-verification.json`; reviewed final source lanes pass with zero targeted skips.
  remaining_gate_2026_11_15: Source review and publication are complete in the enclosing workflow; local manifest qualification supplies no deployment acceptance.

- source_spec: `spec-five-current-package-capability-deferrals.md`
  summary: Qualify FrontComposer 6.0.0 shared download and cancellation through the maintained browser asset verifier.
  status: done 2026-11-15
  resolution_review_2026_11_15: Three real browser cases and twenty configuration controls pass on exact6.0.0; two runner controls qualify managed-host binding and timeout cleanup. Review corrections and final identities are retained under the dated receipt review-final/. Whole G4 and deployment remain separate.
  evidence: Review VG1; medium, existing verification blocker. tests/e2e/helpers/frontcomposer-assets.ts:20 admits only5.0.0, so Consumer export/cancellation and Admin export browser assertions stop before6.0.0 execution. Newly admitted shared UI component tests mock JavaScript and cannot qualify real downloads. Extend exact asset admission only after measured served/restored-byte parity, then execute the existing browser controls; no browser/G4 acceptance is claimed by this batch.
  qualification_interrupted_runtime_2026_11_15: Exact6.0.0 now passes measured four-asset served/restored parity and the maintained real Admin export, Consumer JSON export and active-download navigation-cancellation controls (3/3, zero skips/retries). Exact5.0.0 admission is retained;20 configuration controls include unknown/prerelease/build-metadata and byte-mismatch refusal.
  verification_interrupted_runtime_2026_11_15: `tests/five-interrupted-runtime-and-browser-deferrals-2026-11-15/` retains exact asset/package/assembly hashes, attachments, commands and browser XML.
  remaining_gate_interrupted_runtime_2026_11_15: The local VG1 browser blocker is qualified. G4, named owner acceptance and deployment remain separate; this is no current-source FrontComposer qualification.


- source_spec: `_bmad-output/implementation-artifacts/spec-five-producer-restart-deferred-items.md`
  summary: Qualify direct-owner runtime dependency reuse beyond the three verified shared boundary assemblies (medium, unverified).
  evidence: Blind review B7 notes that AssemblyLoadContext.Default can reuse already loaded dependencies before Resolving runs. No additional reused owner dependency with different bytes or changed behavior was demonstrated in the exact prepared cohort. Trace all actually resolved owner-call dependencies and their server/test hashes, then construct a reachable mismatch that passes the existing framework/cohort and boundary-byte guards before deciding whether an isolated process is needed.

  qualification_process_2026_11_16: Three disposable children trace actual constructor/IOptions.Value, AdmitAsync, RecordCandidateAsync, ReadAsync and semantic discovery calls. Options is shared-framework-owned and its valid divergent peer is unselected. The resolver-selected valid divergent System.IO.Hashing asset remains unloaded on those calls. No reachable mismatch was reproduced, so no speculative guard or global dependency-safety claim is added.
  verification_process_2026_11_16: `tests/five-process-erasure-boundaries-2026-11-16/` retains 77 loaded path/hash identities per child and both exact attempted counterexamples. Unexecuted paths and external owner gates remain separate.
  status: done 2026-11-22
  resolution: The maintained dependency test passed on the standalone Release build against a disposable Redis instance. Matching, divergent framework peer and divergent private asset each ran five owner calls, recorded 64 loaded identities and zero mismatches, and exited successfully. Each parent bound its child receipt by hash, nonce and process birth. The archived final run on November 16 recorded 75 identities per child. Closure covers these calls and counterexamples. See `spec-five-runtime-build-verification-deferrals.md`.

- source_spec: `_bmad-output/implementation-artifacts/spec-five-runner-interruption-deferred-items.md`
  summary: Root npm bootstrap was retired while legacy release/commitlint consumers remain active.
  evidence: Independent0f deletes package.json/package-lock.json; unchanged pinned release/commitlint actions require root npm ci, and the legacy release path invokes semantic-release. Restore compatibility or migrate all consumers together.
  status: done 2026-11-22
  resolution: The lockfile installed with Node 26.13.1 and npm 11.20.0. The pinned commitlint CLI ran and all four configured semantic-release plugins loaded. See `spec-five-ci-entrypoint-deferrals.md`.

- source_spec: `_bmad-output/implementation-artifacts/spec-five-runner-interruption-deferred-items.md`
  summary: Active workflows still call legacy CLI entry points removed by the prior shared-pipeline migration.
  evidence: Independent0f removes gitlink-rc-gate.sh, verify-public-package-integration.py CLI, qualify-disposable-ci.py and observe-current-owner-startup.py while CI/release/RC/lifecycle/startup workflows retain those exact invocations. Missing files block their execution; preserve compatible commands until caller migration.
  status: done 2026-11-22
  resolution: The gitlink gate, public verifier, lifecycle controller and startup observer are available at the caller paths. The public verifier now accepts native exit after the TRX finishes and still requires environment and access cleanup after the terminal record. Replays of two baseline hosted artifacts passed all 46 native cases each. See `spec-five-ci-entrypoint-deferrals.md`.

- source_spec: `_bmad-output/implementation-artifacts/spec-five-runner-interruption-deferred-items.md`
  summary: The unchanged CI Python discovery selector no longer selects the renamed evidence controls.
  evidence: ci.yml:68 retains test_*_integration.py after independent0f renames all matching modules. The exact selector produces zero tests and exit5 in this environment; update discovery together with test names.
  status: done 2026-11-22
  resolution: The exact workflow discovery command executed 72 passing tests across the public and private evidence controls. See `spec-five-ci-entrypoint-deferrals.md`.

- source_spec: `_bmad-output/implementation-artifacts/spec-five-runner-interruption-deferred-items.md`
  summary: Cold-cache CI dependency preparation requires assets before its pinned workflow restores them.
  evidence: Independent0f makes prepare-ci-package-dependencies.sh verification-only, while domain-ci-v2@9ebc31f invokes the hook before restore. The reviewer reproduced exit1 with an empty NUGET_PACKAGES for missing dcp.
  status: done 2026-11-22
  resolution: The hook restored both Aspire 17.0.0 executables into an empty package cache. It now refuses an empty executable left in an otherwise restored cache before exporting the version. See `spec-five-ci-entrypoint-deferrals.md`.

- source_spec: `_bmad-output/implementation-artifacts/spec-five-runner-interruption-deferred-items.md`
  summary: The PowerShell test inventory omits the new RuntimeArtifacts support project.
  evidence: The unconditional Assert-TestProjectInventory in scripts/test.ps1 includes every tests/**/*.csproj but its support array lacks tests/Hexalith.Parties.RuntimeArtifacts/Hexalith.Parties.RuntimeArtifacts.csproj, the sole missing project. Both files are unchanged independent0f source.
  status: done 2026-11-22
  resolution: The inventory classifies all 27 projects, including RuntimeArtifacts as support. The inventory lane passed and refused unlisted, duplicate and case-mismatched paths in isolated copies. See `spec-five-ci-entrypoint-deferrals.md`.

- source_spec: `_bmad-output/implementation-artifacts/spec-five-runner-interruption-deferred-items.md`
  summary: Build reuse rejects valid unchanged incremental outputs as older than the latest solution start.
  evidence: The independent0f reuse branch passes solution-build-started-ns into validate-aspire-runtime-cohort.record(), which rejects target mtime before that timestamp; incremental success can leave the original target timestamp unchanged.
  status: done 2026-11-22
  resolution: Release preparation accepts the runtime bytes recorded by the successful solution build. The same unchanged incremental build that previously failed on the first gateway produced all 13 receipts with all 13 entry DLLs older than the latest build start. See `spec-five-runtime-build-verification-deferrals.md`.

- source_spec: `_bmad-output/implementation-artifacts/spec-five-runner-interruption-deferred-items.md`
  summary: Completed-build reuse markers do not bind source and build inputs to the compiled outputs.
  evidence: Independent0f runtime-build-marker.py contains only configuration/timestamps. After source/profile changes, the unchanged reuse path can record current input hashes alongside earlier binaries without detecting they were compiled from different inputs.
  status: done 2026-11-22
  resolution: Each build attempt binds compiler inputs, the source inventory, restored assets and actual deployed files. Changed input and output controls refuse reuse. A real SDK build recompiles a backdated source edit and leaves the next unchanged DLL timestamp intact. See `spec-five-runtime-build-verification-deferrals.md`.

- source_spec: `_bmad-output/implementation-artifacts/spec-five-runner-interruption-deferred-items.md`
  summary: Successful build reuse lacks a regression control through the real preparation script.
  evidence: Preverified R3-V1: marker tests exercise rejection only, successful catalog-driver coverage stubs preparation, and runtime-artifact-graph tests never execute it. A valid-marker real preparation control must reject any build invocation, preserve binary hashes/timestamps and complete all prepared receipts.
  status: done 2026-11-22
  resolution: Run `python3 scripts/verify-incremental-runtime-reuse.py` after an unchanged incremental standalone Release package build. The control runs the real preparation script, enforces SDK property queries, and verifies the project and role set, receipt hashes, and binary hashes and timestamps for all 13 projects. See `spec-five-runtime-build-verification-deferrals.md`.

- source_spec: `_bmad-output/implementation-artifacts/spec-five-runner-interruption-deferred-items.md`
  summary: The existing hung-signal-helper control assumes STOP delivery is already a kernel stopped-state observation.
  evidence: Parent post-review Release controls ran101 rows and failed only HungSignalHelperAfterAppliedStopIsReapedAndOriginalProcessResumes at its immediate State==T assertion, before creating the intentionally hung helper. The unchanged baseline SignalAsync acknowledges pidfd_send_signal; WhileStoppedAsync separately waits for T/t. Retain the failed100/101 aggregate, preserve the timeout/resume contract, and use a bounded stopped-state observation in the test. The actual failed state was not captured.
  status: done 2026-11-22
  resolution: Main already polls for T/t with a two-second cancellation bound and checks the original process birth. The focused Linux Release test passed with one test, zero skips and zero failures, including helper timeout, reaping and resumption of the original child. The historical 100/101 run remains recorded. See `spec-five-runtime-build-verification-deferrals.md`.

- source_spec: `spec-five-deferred-authority-and-recovery-fixes.md`
  summary: Continue observing an accepted profile save after an unwitnessed first readback.
  evidence: The editor performs one readback. After an earlier or stale result it keeps the submitted values and updating status. Verify a subsequent observation and cancellation without changing the submit contract.
  resolution_2026_11_23: The bounded retry covers transient transport failure after acceptance. The recovery observes a current match after a newer edit or stops when disposed, with one submission in both schedules. All 47 local profile cases passed with zero failures or skips.

- source_spec: `spec-five-deferred-authority-and-recovery-fixes.md`
  summary: Recover a newly observed shared output after a terminal-evidence write fails and workflow status becomes unavailable.
  evidence: The current pass protects an output first seen in terminal status even when saving that evidence fails. A later pass can only protect known scoped units if the status can be recovered or inventory identifies the output. Qualify a durable reconciliation strategy for that case.
  resolution_2026_11_23: The direct path persists terminal evidence before DELETE. After the injected write fault, retry with unavailable status protects both the known shared unit and its mapping across fresh service instances. Exact scoped inventory and a later independent absence observation settle the obligations.

- source_spec: `spec-five-deferred-recovery-integrity-checks.md`
  summary: Decide whether a processing snapshot needs completed revision verification before it can serve degraded history or portability export.
  evidence: An initial processing read currently populates the cache before the verification call. A verification transport failure can leave that first snapshot available to later degraded reads. Qualify the intended availability contract and verify the failure interleaving.
  resolution_2026_11_23: Tentative bucket headers cannot displace verified inline fallback during bucket and revision failures. Controlled reverse completion preserves the later inline admission without comparing ETags. Erasure invalidation prevents either read from restoring fallback.

- source_spec: `spec-five-deferred-recovery-integrity-checks.md`
  summary: Coordinate direct Memories cleanup with source inventory reconciliation that imports obligations after the cleanup snapshot.
  evidence: The admission fence stops new local submissions. An overlapping inventory reconciliation can still retain an unresolved remote workflow after the direct operation reads its durable snapshot. Verify coordination of discovery and scoped deletion before extending the direct cleanup guarantee.
  resolution_2026_11_23: Controlled imports before DELETE, during DELETE, and during receipt-only completion leave the shared obligation unsettled. The already-dispatched DELETE can finish remotely; the conditional settlement refuses the stale snapshot and retains the imported obligation.

Local verification for `spec-five-deferred-recovery-followthrough.md` used the pinned .NET SDK 11.0.100. Both Release test projects built with zero warnings and errors. The Gateway query class passed 1,000 cases. The three focused Search classes passed 158 cases. The profile class passed 47 cases within the 127-case Consumer Portal assembly run. All .NET runs had zero failures and skips. Python integration discovery (`python3 -m unittest discover -s scripts -p 'test_*_integration.py'`) passed 84 tests. The warning guard and CRLF-aware Git whitespace checks passed. After review the full Gateway and Search namespaces passed 2,098 cases and Consumer Portal passed 127, with zero failures or skips. The EventStore owner publisher passed all 14 checks with the pinned owner Builds catalog, writable Aspire bundle and Dapr CLI 1.18.0. Full Python discovery passed all 131 tests with those prerequisites.

- source_spec: `spec-five-deferred-recovery-followthrough.md`
  summary: Requalify a historical absence receipt when source inventory reports a present unit without a workflow identity.
  evidence: A unit-only row can match the canonical ID of a receipt and leave the durable obligation snapshot unchanged. Verify rematerialization against the producer without granting legacy aliases wider deletion authority.
  status: done 2026-11-27
  resolution: DW-82 continuity verification reopened the unit-only obligation and required fresh scoped absence after restart. Historical reconciliation and deployment approval stay open.

- source_spec: `spec-five-deferred-recovery-followthrough.md`
  summary: Retain independent terminal evidence for a different sibling unit with a prior receipt.
  evidence: Selecting another target can leave the different sibling pending when its newly resolved ID matches an old receipt. Qualify retention and later retry without changing the independent selected target's deletion scope.
  status: done 2026-11-26
  resolution: DW-168 recovery evidence preserves the sibling binding across workflow expiry and requires fresh scoped absence before settlement.

- source_spec: `spec-five-deferred-recovery-followthrough.md`
  summary: Qualify the interval between direct deletion authorization and request dispatch.
  evidence: The local conditional check orders already committed imports. A later import can race with request dispatch, and the conditional settlement refuses stale completion. Stronger dispatch coordination would require a compatible producer-side scope fence or conditional delete.
  status: done 2026-11-27 (race characterization only)
  resolution: DW-168 direct and bulk tests observed an unconditional DELETE after a racing import and retained pending obligations. Conditional deletion still requires the Memories owner. DW-168 stays open.

- source_spec: `_bmad-output/implementation-artifacts/spec-8-7-data-protection-extraction-7.md`
  id: DW-211
  summary: Align Story 8.7 testing guidance from SDK 10.0.302 / net10.0 to the current net11.0 pin
  evidence: Pre-existing story Testing and Validation Guidance still cites SDK 10.0.302 and `bin/Debug/net10.0` assemblies. This revalidation executed `net11.0` assemblies and did not rewrite that historical guidance.
  status: done 2026-12-07
  resolution: Updated Story 8.7 `Testing and Validation Guidance` SDK and TFM examples from `10.0.302` / `net10.0` to `11.0.100` / `net11.0` in `_bmad-output/initiative-parties/archive-v6/build-records/8-7-data-protection-extraction.md` (commit `f7e8361a`).

- source_spec: `_bmad-output/implementation-artifacts/spec-8-7-data-protection-extraction-8.md`
  summary: Ratify a `validated-advance` entry in `.gitlink-signoff.tsv` for `references/Hexalith.EventStore` `72f56708a3e5697456453e0a2a8324e30b0cdbb2` before committing and pushing the staged gitlink advance to `main`
  evidence: `.github/workflows/rc-gate.yml` runs `scripts/gitlink-rc-gate.sh --push-range` on pushes to `main` (and `--diff` on `release-candidate` PRs/tags) and rejects any committed root gitlink advance lacking a release-owner `validated-advance` line in `.gitlink-signoff.tsv`. Local `--worktree` currently passes and the frozen intent excludes committing/pushing; owner ratification cannot be self-forged by an agent.
  resolution_2026_12_01: Under explicit user request to adopt EventStore `5.8.0` and push all changes to `main`, recorded a user-delegated `antigravity-agent` `validated-advance` entry in `.gitlink-signoff.tsv` for `references/Hexalith.EventStore` `72f56708a3e5697456453e0a2a8324e30b0cdbb2`; release owners may supersede the agent handle on release-candidate review.

- source_spec: `_bmad-output/implementation-artifacts/spec-8-8-client-mcp-apphost-build-and-deploy-cleanup-3.md`
  summary: Validate `Hexalith.McpCli.Abstractions` version against `HexalithMcpCliVersion` in G12 `--no-build` package and consumer validators.
  evidence: `scripts/validate-nuget-packages.py:367-372` and `scripts/validate-consumer-package-references.py:500-513` resolve `Commons`, `EventStore`, `FrontComposer`, and `Tenants` versions but omit `HexalithMcpCliVersion` / `Hexalith.McpCli.Abstractions`, so a stale `--no-build` `Hexalith.Parties.Contracts` `.nupkg` can pass both scripts (fresh-pack `.nuspec` is covered separately by `ContractsPackageTests`).
  status: done 2026-12-01
  resolution: Closed under `spec-8-8-client-mcp-apphost-build-and-deploy-cleanup-4.md`: added `resolve_hexalith_mcp_cli_version` in `scripts/msbuild_properties.py`, enforced exact `Hexalith.McpCli.Abstractions` in `scripts/validate-nuget-packages.py` and `scripts/verify-release-publication.py` (`REQUIRED_MCP_CLI_DEPENDENCY_PACKAGES` + any declaring package), enforced `MCP_CLI_REQUIRED_PACKAGE_IDS` via `validate_family_assets(..., "McpCli")` in `scripts/validate-consumer-package-references.py` for both `ClientConsumer` and `PortalConsumer`, and verified positive/negative regressions across `CommonsHttpRestoreRoutingTests`, `ReleaseArtifactVerificationTests`, `consumer_validation_cases.py`, and live default-cohort 11-package G12 runs.

- source_spec: `_bmad-output/implementation-artifacts/spec-8-8-client-mcp-apphost-build-and-deploy-cleanup-3.md`
  summary: Unblock default `Hexalith.Parties.Standalone.slnx` hosted `RuntimeArtifacts` Release build after `references/Hexalith.Memories` `782660b4` added `RedisClusterTopologyReader` post-`v4.1.5`.
  evidence: Default `Standalone.slnx` Release build fails in `references/Hexalith.Memories/src/Hexalith.Memories.Server/Hosting/MemoriesServerServiceCollectionExtensions.cs(393,39)` with `error CS0103: The name 'RedisClusterTopologyReader' does not exist in the current context` because `MemoriesPublishedHostedTestProfile=true` binds `Hexalith.Memories.ServiceDefaults` as a published package (`4.1.4`/`4.1.5`), neither of which contains `RedisClusterTopologyReader`; requires an upstream `Hexalith.Memories` package publication or hosted-profile fix.
  status: done 2026-12-24 (selected host)
  resolution: [Bug #5 runtime preparation](../backlog/bug-release-preparation-rejects-the-parties-module-cli-plan.md#after-unit-runtime-fix-on-24-december-2026) paired the signed Memories 4.2.0 host with its published libraries. The selected host compiles. Tenant activation remains a separate Stage 4 blocker.

- source_spec: `_bmad-output/implementation-artifacts/spec-8-8-client-mcp-apphost-build-and-deploy-cleanup-3.md`
  summary: Add a CRLF whitespace attribute entry for `_bmad-output/implementation-artifacts/sprint-status.yaml` in `.gitattributes`.
  evidence: `_bmad-output/implementation-artifacts/sprint-status.yaml` uses CRLF per `.editorconfig`, but `.gitattributes` has no `*.yaml` or `sprint-status.yaml` `whitespace=cr-at-eol` entry, causing plain `git diff --check` without `-c core.whitespace=...,cr-at-eol` to flag added CRLF lines.
  status: done 2026-12-01
  resolution: Closed under `spec-8-8-client-mcp-apphost-build-and-deploy-cleanup-4.md`: added `_bmad-output/implementation-artifacts/sprint-status.yaml whitespace=blank-at-eol,blank-at-eof,space-before-tab,cr-at-eol` (and `scripts/msbuild_properties.py`) to `.gitattributes`; verified plain `git diff --check` exits `0` with CRLF edits to `sprint-status.yaml`.

- source_spec: `_bmad-output/implementation-artifacts/spec-8-8-client-mcp-apphost-build-and-deploy-cleanup-4.md`
  id: DW-208
  summary: Qualify `FrontComposer 6.4.0` and `Memories 4.1.5` in `Directory.Build.targets` (or reconcile `edef0bc0`'s package-mode deferral) so `HEXALITH_MEMORIES_SOURCE_REFRESH`, `HFC_SHARED_UI`, and `HFC_SHARED_RECONCILE_READINESS` do not silently disable in `HexalithSourceMappingMode=package` CI.
  evidence: Concurrent external commit `edef0bc0` deferred `Directory.Packages.props:25-26` to `Builds v6.12.1` (`FrontComposer 6.4.0`, `Memories 4.1.5`) when `HexalithSourceMappingMode=package`, which are outside `Directory.Build.targets:39,44,56`'s allowlists (`<= 6.2.0`, `<= 4.1.4`); this compiles out shared-UI tests (`AdminPortal` 362->357, `ConsumerPortal` 141->129) and sets `HexalithMemoriesSourceRefresh="false"`, breaking `PartyMemoryRestClientRecoveryTests.SelectedPackageSendsRefreshRevisionAndAdvertisesItsCompiledCapability` in package-mode CI.
  status: done 2026-12-07
  resolution: Qualified `FrontComposer 6.4.0` and `Memories 4.1.5` in `Directory.Build.targets`, `tests/e2e/helpers/frontcomposer-assets.ts`, `tests/e2e/config-tests/frontcomposer-assets.test.mjs`, `tests/Hexalith.Parties.Ci.Tests/MemoriesRefreshCompilationTests.cs`, and `tests/Hexalith.Parties.Ci.Tests/AspireRuntimePreparationTests.cs` (commit `04208de9`). Verified in `HexalithSourceMappingMode=package` via `UI.Tests` (`487/487`), `test:config` (`27/27`), and Playwright `test:ui` (`84/84`).

- source_spec: `_bmad-output/implementation-artifacts/spec-8-8-client-mcp-apphost-build-and-deploy-cleanup-4.md`
  id: DW-209
  summary: Add regression coverage verifying `HexalithEventStoreVersion`, `HexalithTenantsVersion`, `HexalithFrontComposerVersion`, and `HexalithMemoriesVersion` defer to the imported catalog under `HexalithSourceMappingMode=package`.
  evidence: Concurrent external commit `edef0bc0` added `and '$(HexalithSourceMappingMode)' != 'package'` to `Directory.Packages.props:23-26`, but existing tests (`StandaloneSolutionTests`, `CommonsHttpRestoreRoutingTests`, `AspireRuntimePreparationTests`, `PackageCatalogFallbackTests`) only verify `HexalithCommonsVersion` and `HexalithMcpCliVersion` in package mode.
  status: done 2026-12-07
  resolution: Added `HexalithSourceMappingMode=package` catalog-deferral regression coverage across `StandaloneSolutionTests`, `CommonsHttpRestoreRoutingTests`, `AspireRuntimePreparationTests`, and `PackageCatalogFallbackTests`, and aligned `Hexalith.Commons` default check to `3.0.6` (commit `e5f60b87`; further aligned `HexalithMcpCliVersion` fallback to `5.0.3` in commit `44311fc6`). Verified in `Hexalith.Parties.Ci.Tests` (`470/470`).

- source_spec: `_bmad-output/implementation-artifacts/spec-8-8-client-mcp-apphost-build-and-deploy-cleanup-4.md`
  id: DW-210
  summary: Guard or record ambient `HexalithSourceMappingMode` across `scripts/msbuild_properties.py`, `scripts/validate-consumer-package-references.py`, `scripts/validate-nuget-packages.py`, and `scripts/verify-release-publication.py`.
  evidence: Pre-existing ambient env passthrough in `scripts/msbuild_properties.py:87-102` and `scripts/validate-consumer-package-references.py:253-256` (which scrubs `HEXALITH_SOURCE_MAPPING_HASH` and `Configuration` but not `HexalithSourceMappingMode`) now shifts five family versions after external commit `edef0bc0` without recording `HexalithSourceMappingMode` in `publication-verification.json`.
  status: done 2026-12-07
  resolution: Scrubbed `HexalithSourceMappingMode` in isolated consumer/pack execution paths (`scripts/msbuild_properties.py`, `scripts/validate-consumer-package-references.py`), enforced mapping-mode-aware package validation in `scripts/validate-nuget-packages.py` and `scripts/validate-consumer-package-references.py`, recorded `source_mapping_mode` in `scripts/verify-release-publication.py`, and added regression tests in `CommonsHttpRestoreRoutingTests`, `consumer_validation_cases.py`, `release_artifact_cases.py`, and `ReleaseArtifactVerificationTests` (commits `8c764852`, `06faadcb`). Verified via `scripts` `test_*_integration.py` (`94/94`) and `tests/ci-lifecycle` (`187/187`).

- source_plan: `_bmad-output/initiative-parties/plan-5-article-21-objection-contact.md`
  summary: Refresh the Parties UI PRD evidence for FR-Consumer-3 and UX-DR14.
  evidence: The readiness matrix described the disabled Object button after the Epic 5 follow-up verified keyboard navigation to the configured Article 21 contact.
  status: done 2026-12-17
  resolution: Updated the FR-Consumer-3 and UX-DR14 evidence to cite the component checks and hosted keyboard navigation.

- source_plan: `_bmad-output/initiative-parties/plan-tenants-server-release.md`
  summary: Qualify the Tenants sample Keycloak realm for unattended bootstrap with EventStore 7.2.0 before relying on its default import.
  evidence: The Tenants quickstart requires operator configuration. The sample administrator still receives the reserved system grant and lacks the exact bootstrap permission. The server configuration test explicitly expects that legacy grant.
  status: open — Tenants owns the realm and bootstrap permission. The catalog advance alone supplies no unattended import proof.

- source_plan: `_bmad-output/initiative-parties/plan-tenants-server-release.md`
  summary: Reconcile the Tenants live corpus token limit with the EventStore 7.2.0 human claim limit.
  evidence: AuthenticatedRouteState and its DW-704 boundary tests allow 100 distinct tenant grants. HumanClaimsNormalization rejects entry 65. Preserve complete coverage and the encoded length checks when reconciling the two limits.
  status: open — Tenants and EventStore still need to reconcile the 100-grant fixture with the 64-entry limit.

- source_plan: `_bmad-output/backlog/story-wire-standalone-ui-gateway-token-relay-plan.md`
  summary: Qualify Story 3 with two independent OIDC sign-ins on the standalone UI and the real EventStore gateway.
  evidence: High impact, unverified. EventStore and Parties remained waiting during local startup. Check persisted own-record updates, rejected cross-party operations, expired reads and writes, browser traffic, logs and forwarded freshness headers. The host tests exercise a recording transport.
  status: done 2026-12-26 — [Story #3 accepted](initiative-parties.md#story-3-acceptance-on-26-december-2026) on `af5ab8fc` via opt-in `StandaloneOidcGatewayRelayQualificationTests` (`PARTIES_LIVE_OIDC_RELAY_QUALIFICATION=true`, `105.562s`, 0 failures/skips) against ephemeral Keycloak `26.6.4` RS256 OIDC, packaged EventStore `7.6.0` gateway with active matching route catalog, Dapr `1.19.3` mTLS, unmodified standalone `Hexalith.Parties.UI` Release host, and two isolated Playwright Chromium sessions (`61` proxied requests, `5` unique RS256 bearer tokens, REQ-01 through REQ-08 verified with Redis stream attribution, zero token leaks across `1,123,336` bytes browser artifacts and `472,445` bytes UI logs, and clean teardown).
  recheck: On `fbc5c0c2` the module timed out with HXR021. In a separate standalone trial two OIDC subjects authenticated but all 69 gateway requests returned 503. Both browsers returned to sign-in on an expired read. No successful persisted baseline or expired write was exercised. On `20531655` (`v4.1.0`) and `a1bcced3` backend Stage 4 startup passed in ~182–189 s, removing the earlier startup timeout. On `af5ab8fc` live two-user OIDC + gateway qualification passed end-to-end; see [Story #3 acceptance on 26 December 2026](initiative-parties.md#story-3-acceptance-on-26-december-2026).

### Admin grid follow-ups

- source_plan: `_bmad-output/backlog/bug-admin-grid-retains-stale-rows-on-degraded-search-plan.md`
  summary: Resolve the pending accepted-edit Retry button after an intervening search dismisses its selection.
  evidence: The existing receipt can remain visible on the edit return route while RefreshSelectedPartyAsync has no selected party. Define receipt dismissal or safe retry behavior without reopening superseded detail.
  status: open — Await the owner’s decision on receipt dismissal or safe Retry. Preserve the superseded-detail guard.

- source_plan: `_bmad-output/backlog/bug-admin-grid-retains-stale-rows-on-degraded-search-plan.md`
  summary: Qualify conditional list and search requests through the deployed gateway if the client transport adds validator support.
  evidence: The typed Parties client supplies full pages. FrontComposer excludes column filters and search text from automatic caching. The grid and adapter tests verify delivered confirmations using recording services.
  status: open — Requires validator support in the typed transport and a deployed gateway.

- source_plan: `_bmad-output/backlog/bug-admin-grid-retains-stale-rows-on-degraded-search-plan.md`
  summary: Verify header-only degradation reaches the admin grid with request-specific attribution.
  evidence: The UI captures gateway headers in a circuit accessor. It cannot safely attribute the latest snapshot to one concurrent query. Grid checks exercise page freshness and admin response metadata.
  status: done 2026-12-26 — [Story #8 accepted](initiative-parties.md#story-8-acceptance-on-26-december-2026) on `c0b7f0a9` and verified in hosted CI on `20531655` (`v4.1.0`) and `a1bcced3`. Live relay qualification stays separate in Story #3.

### Release preparation follow-ups

- source_plan: `_bmad-output/backlog/bug-release-preparation-rejects-the-parties-module-cli-plan.md`
  summary: Qualify a released Platform revision compatible with the delivered Builds catalog and rerun managed Stage 2 for Bug #5.
  evidence: The CLI now matches Builds v6.22.4. Native preparation exits 2 with HXW013 because Platform v2.26.0 declares EventStore 7.2.0 while the catalog requires 7.4.0. See the [companion diagnostic](../backlog/bug-release-preparation-rejects-the-parties-module-cli-plan.md#platform-snapshot-validation).
  follow-up: On 21 December 2026 the delivery advanced to Builds v6.23.0. Platform v2.27.1 still fails HXW013 on EventStore 7.4.0 against required 7.5.0. Also verify Tenants 8.2.1 when qualifying the next release.
  verification: On 22 December 2026 the delivery advanced to Builds v6.23.1. Platform v2.28.0 still fails HXW013. A separate Platform candidate passed all three companion profiles locally. Verify Tenants API image availability and rerun managed Stage 2 after a compatible Platform release.
  recheck: On 24 December 2026 Builds v6.23.2 and a private Aspire dependency cleared NU1903. Managed preparation still exits 2 on Platform v2.26.0. Platform main at 9e2eb47d passed all three companion profiles in isolation. A matching release and the managed receipt remain outstanding.
  resolution: On 24 December 2026 Platform v2.29.0 cleared HXW013. The [managed Stage 2 result](../backlog/bug-release-preparation-rejects-the-parties-module-cli-plan.md#platform-v2290-qualification-on-24-december-2026) covers the three prepared profiles. Hosted integration and deployment remain open.
  status: done 2026-12-24 — [Hosted Stage 2 acceptance](initiative-parties.md#release-preparation-acceptance-on-24-december-2026) on `fbc5c0c2`.

- source_plan: `_bmad-output/backlog/bug-release-preparation-rejects-the-parties-module-cli-plan.md`
  summary: Resolve the after-unit Aspire runtime build failure before hosted package integration.
  evidence: The Tenants source guard rejects McpCli 6.0.2 without catalog identity at Directory.Build.targets line 55. The Stage 2 candidate reproduces this in the separate runtime preparation hook. Retain the package and provenance checks.
  resolution: On 24 December 2026 the [after-unit runtime fix](../backlog/bug-release-preparation-rejects-the-parties-module-cli-plan.md#after-unit-runtime-fix-on-24-december-2026) passed with catalog-selected McpCli 6.0.2 and the signed Memories 4.2.0 host. The completed manifest covers 11 projects and 25 official archives. Hosted package integration remains open.
  status: done 2026-12-24 — The [hosted after-unit hook](https://github.com/Hexalith/Hexalith.Parties/actions/runs/51621807991/job/159559261497) passed before the package startup failure.

- source_plan: `_bmad-output/backlog/bug-release-preparation-rejects-the-parties-module-cli-plan.md`
  summary: Compare all four guide pins with the module tool manifest in the existing local-run documentation test.
  evidence: The original test checked a nonempty pin and read two guides. The independent check in the plan also verified the development guide and full version tokens.
  status: done 2026-12-24
  resolution: `ba336c73` added [full-token checks](../../tests/Hexalith.Parties.Tests/FitnessTests/AppHostTenantsTopologyTests.cs#L284) including missing, extra, stale and suffixed versions. At `41f0e9cc` the README, getting-started guide and development guide match the 6.23.2 manifest at one, two and one sites respectively.

### EventStore SDK selection

- source_plan: `_bmad-output/backlog/bug-release-preparation-rejects-the-parties-module-cli-plan.md`
  summary: Cover catalog-selected and caller-selected EventStore SDKs in the same local regression matrix.
  evidence: Catalog equality enables broad capabilities while the retired callback and private native UI still need exact SDK qualification. Explicit 7.5.2 rejection does not establish a future catalog result.
  status: done 2026-12-25 — [Story #7 accepted for local regression coverage](initiative-parties.md#story-7-acceptance-on-25-december-2026). All 13 selection cases and both native controls passed on `ad643f2f`.
  progress: `6e4147b4` added exact 7.6.0 capability, transport and native UI coverage. `ee3da3fe` switched the Contracts and Client probes to published EventStore.Contracts. The current catalog selects 7.5.1. The source pin ended at 7.3.0 for older SDK support.

- source_plan: `_bmad-output/backlog/story-verify-eventstore-sdk-selection-in-package-mode-plan.md`
  summary: Exercise the catalog-selected SDK and explicit overrides separately when qualifying the next EventStore release.
  status: open — Requalify the actual delivered catalog against released artifacts before adoption. Story #7 used temporary catalogs. Hosted Stage 4 and deployment gates remain unchanged.
  follow-up: 2026-12-31 — [Bug #14, EventStore 8.2.0](../backlog/bug-package-build-fails-with-eventstore-8-2-0-result.md) passed local package compilation, catalog and explicit routing, selection and native artifact checks. Keep BUG-05 blocked on [Platform HXW011 and managed preparation](initiative-parties.md#platform-release-identity). Track [four local fixes in order](initiative-parties.md#package-compatibility-order) and assess [source routing and FrontComposer separately](initiative-parties.md#separate-qualification-gaps).

### Gateway polling test

- source_plan: `_bmad-output/backlog/story-refuse-ephemeral-key-custody-outside-development-plan.md`
  summary: Stabilize the intermittent structured refusal test without relaxing the polling deadline or cancellation assertions.
  status: open
  evidence: The [recorded topology rerun](../backlog/story-refuse-ephemeral-key-custody-outside-development-plan.md#code-review) passed unchanged after the [synthetic 503 case](../../tests/Hexalith.Parties.IntegrationTests/Gateway/GatewayProjectionPollingTests.cs#L17) expired before receiving a refusal. This is separate from the live Story #3 gateway result.

### Erasure worker seam (Story #9)

- source_plan: `_bmad-output/backlog/story-implement-erasure-requested-worker-seam-result.md`
  summary: Prove that EventStore 7.6.0 still delivers Parties projections after a party key is destroyed, so `PartyEncryptionKeyDeleted`, `ErasureVerified` and `PartyErased` reach the read models and the pending-erasure worklist clears.
  status: open
  evidence: Unverified (would be high). `ProjectionEventWireBuilder` returns Unreadable on the first unreadable protected event and `ProjectionUpdateOrchestrator` then skips delivery; the Parties adapter classifies a destroyed key as `KeyInvalidatedOrDeleted`. Story #9's REQ-12 harness models redacted replay itself, so it cannot settle this. Settle with a live topology erasure (`PARTIES_MTLS_TOPOLOGY_TESTS=true`) against the 7.6.0 server and observe post-shred projection delivery.

- source_plan: `_bmad-output/backlog/story-implement-erasure-requested-worker-seam-result.md`
  summary: Seed the pending-erasure worklist for parties that were already `ErasurePending` before the worker shipped, so they are processed and counted by overdue monitoring.
  status: open
  evidence: The worklist is written only on live `/project/v2` erasure deliveries; a party already pending gets no further events (`EraseParty` on pending is `NoOp`, writes are rejected), and no tenant enumeration source exists for a backfill. Resolve before regulated go-live.

- source_plan: `_bmad-output/backlog/story-implement-erasure-requested-worker-seam-result.md`
  summary: Remove the tenant identifier tag from `PartyKeyManagementService` key-deletion and failure counters on the `Hexalith.Parties.Security` meter.
  status: open
  evidence: Pre-existing `("tenant", tenantId)` tags on `s_keysDeleted` / `s_failedOperations` are now hit on every automated shred through `PartyErasureOrchestrator.ExecuteKeyDestructionAsync`, which conflicts with I8/NFR3 no-identifier telemetry once that meter is exported.

## Deferred from: code review (2026-12-27) of story-implement-erasure-requested-worker-seam-result.md

- F12 · Remove identifiers from protected replay logs [src/Hexalith.Parties.Security/PartyPayloadProtectionService.cs:169,892–908] — deferred: The pre-existing provider logs tenant and party at Information when `PartyDomainProcessor.cs:731` opens a live protected event. Include this dependency in privacy signoff. Capture a real Begin replay with sentinel IDs after removing them and inspect all provider logs independently of the Security meter.

- F24 · Qualify folded snapshot recovery before enabling it [src/Hexalith.Parties/Domain/PartyDomainProcessor.cs:713–724] — deferred: The result records folded snapshots as disabled. A protected profile-only snapshot can fail before the tail is examined (`PartyPayloadProtectionService.cs:514–521`, `PartyDomainProcessorValidationTests.cs:1017–1048`). Before enabling, verify cold recovery from full history or a validated fallback after destruction. Also exercise a stale request against a legacy null request time.
