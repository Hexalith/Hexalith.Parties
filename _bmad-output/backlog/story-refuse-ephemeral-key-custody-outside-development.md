---
id: 1
type: story
title: "Refuse ephemeral key custody outside Development"
okrs: []
invariants: []
context:
  - "_bmad-output/initiative-parties/parties-ui-prd/parties-ui-prd.md"
  - "_bmad-output/initiative-parties/sprint-change-proposal-2026-11-20/sprint-change-proposal-2026-11-20.md"
  - "_bmad-output/initiative-parties/architecture/epic-8-domain-focus-2026-07-06/epic-8-domain-focus-2026-07-06.md"
after: []
refined: true
hitl: false
risk: high
---

# Refuse ephemeral key custody outside Development

## Description

Prevent the Parties domain host from silently running with in-memory development key storage in non-Development environments so regulated personal data cannot be encrypted with ephemeral keys. This delivers the Parties-owned startup guard slice of `audit-key-custody` (`GATE-KMS`) without replacing or modifying the retained local crypto engine.

## Requirements

- **REQ-01 — Non-Development startup refusal:** IF the Parties host starts outside Development with crypto-shredding enabled using the in-memory key backend, THEN the host shall fail startup.
- **REQ-02 — Actionable failure diagnostic:** WHEN startup fails for ephemeral key custody, the Parties host shall log a secret-free diagnostic naming the production key-backend requirement.
- **REQ-03 — Development startup preserved:** WHEN the Parties host starts in Development with default configuration, the host shall permit the in-memory key backend for local workflows.
- **REQ-04 — Crypto-shredding disabled startup:** WHEN the Parties host starts outside Development with crypto-shredding explicitly disabled, the host shall start without requiring a durable key backend.
- **REQ-05 — Durable provider admission:** WHEN the Parties host starts outside Development with crypto-shredding enabled using a non-ephemeral key backend, the host shall complete startup.
- **REQ-06 — Compliance flag separation:** WHEN the compliance warning suppression flag changes outside Development, the Parties host shall keep the ephemeral key-custody refusal active.

## Invariants & Boundaries

- Governing constraints: `GATE-KMS` (production key custody gate), Epic 8 `I8` (no-leak diagnostics and startup refusal outside Development), and the separation between `Parties:CryptoShredding:IsEnabled` (default `true`) and `Parties:Compliance:GdprFeaturesActive` (default `false`).
- Must not change: Existing Development/Aspire local workflows, the retained `Hexalith.Parties.Security` crypto implementation (Story 8.7 rollback surface), or public `IKeyStorageBackend` contracts. Does not implement a production KMS vendor adapter or close the deployment-owned restart and second-replica replay portion of `GATE-KMS`.

## Verification

| Case / ID | Input / Condition | Expected Observable Output | Check Method |
| --- | --- | --- | --- |
| REQ-01 | Host starts with environment `Production` or `Staging`, crypto-shredding enabled, default in-memory backend | Startup fails immediately with configuration exception | Automated host startup test |
| REQ-02 | Same non-Development startup failure | Diagnostic names production key-backend requirement; contains no key material, tenant ID, or PII | Automated negative log/exception test |
| REQ-03 | Host starts with environment `Development`, default configuration | Host boots and serves health/domain readiness normally | Automated host startup test |
| REQ-04 | Host starts with environment `Production`, `Parties:CryptoShredding:IsEnabled=false`, default backend | Host boots without throwing startup refusal | Automated host startup test |
| REQ-05 | Host starts with environment `Production`, crypto-shredding enabled, custom non-ephemeral `IKeyStorageBackend` registered | Host boots without throwing startup refusal | Automated host startup test |
| REQ-06 | Host starts with environment `Production`, `Parties:Compliance:GdprFeaturesActive=true`, default in-memory backend | Startup still fails with the same ephemeral custody refusal | Automated negative startup test |

Verify: Boot the Parties host with `ASPNETCORE_ENVIRONMENT=Production` and default configuration and confirm startup terminates immediately with a clear, secret-free error explaining that a durable key backend is required, while `ASPNETCORE_ENVIRONMENT=Development` still starts normally.

## References

- initiative — _bmad-output/initiative-parties/initiative-parties.md, section Notes (`audit-key-custody`)
- prd — _bmad-output/initiative-parties/parties-ui-prd/parties-ui-prd.md, section Deployment Gates (`GATE-KMS`)
- change-proposal — _bmad-output/initiative-parties/sprint-change-proposal-2026-11-20/sprint-change-proposal-2026-11-20.md, section Implementation handoff (`audit-key-custody`)
- architecture — _bmad-output/initiative-parties/architecture/epic-8-domain-focus-2026-07-06/epic-8-domain-focus-2026-07-06.md, section 3. Invariants (`I8`)

## Notes

- Risk rationale (high): Getting this guard wrong either silently loses production encryption keys on restart (regulatory data loss) or breaks existing Development/test/Staging topologies unexpectedly.
- Extra high-risk check beyond criteria: Run the full unit and integration test suites (including any test host overriding environment names) to verify no existing automated test host boots outside Development with the default in-memory key backend unless intended.
- Decision: 2026-12-19 — Non-Development means `!IHostEnvironment.IsDevelopment()` (so `Staging`, `Production`, and custom non-Development environment names fail closed unless a durable `IKeyStorageBackend` is registered or crypto-shredding is explicitly disabled); `risk: high` confirmed.
