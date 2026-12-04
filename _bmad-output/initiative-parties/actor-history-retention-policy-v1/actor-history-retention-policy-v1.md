---
type: "report"
title: "Minimal opaque actor-history retention policy"
created: "2026-10-07"
---

# Minimal opaque actor-history retention policy

Engineering approach accepted by the user’s “apply recommendation” instruction on 2026-10-06. The concrete 365-day policy was accepted by “do recommended” on 2026-10-07 after the [duration/custody comparison](../../../../agents/_bmad-output/implementation-artifacts/story-5-4-retention-custody-proposal-2026-10-06.md). **Policy scope and duration: user-approved. Production history: disabled pending qualified custody/restore and complete owner compatibility acceptance.** User acceptance is not a fabricated provider qualification or owner deployment receipt.

Accepted policy reference: `party-actor-retention-v1`. Purpose: `party-actor-history-v1`. Product/Governance approves scope and duration; Parties owns the binding contract; Platform owns independent identity authority and custody; EventStore supplies the protected source seam.

## Reuse assessment and selected approach

Before this specific user approval, no located pre-existing policy explicitly covered the tenant/Party-to-stable-human-actor relationship after profile erasure. Agents' 365-day rule starts at interaction terminal state and covers sensitive interaction content ([Agents specification](../../../../agents/_bmad-output/specs/spec-agents/SPEC.md)). Parties' crypto/projection “retention” proposals retain implementation code during migration, rather than defining a data lifetime. The invoice retention examples in [integration guidance](../../../docs/event-handler-patterns.md) do not authorize actor-history retention. None supplies this record's exact scope, duration, expiry, cleanup and restore rules.

Use one narrow policy through the existing Party aggregate, EventStore `IdentityHistoryPolicy` and purpose-specific custody seam. Reuse an existing policy later only when its recorded approval explicitly covers these same requirements. The accepted policy is now populated in the [Parties host configuration](../../../src/Hexalith.Parties/appsettings.json). Options library defaults remain unset and the existing custody/source/authorization guards remain mandatory; no new database, service or general policy engine is needed.

## Data and access

Retain only the exact tenant and Party IDs, opaque stable human ActorId, immutable binding version and actor-authority revision, effective interval, original establishment/rebind source position, and the minimal opaque provenance/logical-intent digest and custody references required to authenticate that lifecycle. Revoke/rebind boundaries are part of that lifecycle. Source certificates contain the exact head, observation/revision and excluded original positions needed to prove completeness.

Exclude names, contact details, birth dates, login issuer/subject mappings, role claims, credentials, decoded tokens, message content and general Party profile payloads. Treat the opaque relationship as protected identity data. Ordinary logs and cleanup receipts must not duplicate the relationship; use opaque custody references and content-free counts/status.

Only independently admitted, tenant/Party-scoped attribution queries may read it. Historical success identifies the recorded actor for a past action; it never grants present authority. Current human eligibility still requires active Party and current actor authority. Organization Branch B has no human binding and does not depend on this policy.

## Lifetime and profile erasure

The accepted duration `D` is **365 fixed days**, configured as `365.00:00:00` (31,536,000 seconds). This is an explicit user-approved engineering period, not the Agents terminal-content policy or a statutory period. Library defaults remain unset. The selected v1 trigger is `binding-effective-at`, already supported by the contract: `ExpiresAt = ValidFrom + D`. Arithmetic overflow denies admission. Expiry is exclusive: no release at or after ExpiresAt.

Closing, revoking, rebinding, erasing the profile, restarting, restoring or retrying does not restart this clock. Every successor derives its own expiry from its own effective instant. No configuration change extends or relabels a retained record. A new duration requires a new approved versioned policy reference; this minimal implementation supports one configured version and returns Unavailable for another version. Serving several approved versions concurrently requires an explicit later extension.

Binding validity is bounded by its custody expiry. A long-lived current binding therefore needs an explicit authorized new version before expiry; it cannot silently renew. Erasure immediately blocks current eligibility and destroys profile protection independently. Past attribution may remain readable only until its original expiry under the approved policy and fresh independent custody. A duration measured from profile erasure is a different, unsupported contract and remains disabled.

## Cleanup and restore contract

At expiry, custody denies reads immediately, even if asynchronous cleanup has not finished. `DestroyExpiredAsync` must idempotently destroy the retention unit's ability to decrypt source events, snapshots and every derived copy, including caches, read models, replicas and lifecycle-covered backups/exports. Profile and actor-history protection must be independent. Cleanup success requires authenticated evidence covering the exact unit and all copies; outage or unknown acknowledgement is pending, never success. Immutable ciphertext may remain only when its decryption capability is irreversibly destroyed and no identity-bearing derived plaintext survives.

Restore consults the fresh, independently durable lifecycle before decrypting anything. Old keys, snapshots or lifecycle revisions cannot roll back expiry/destruction or make a destroyed binding readable. Reject unavailable, revoked, expired or stale lifecycle evidence. Replayed events keep original actor/version/times/positions; restoring cannot substitute today's binding or recreate an expired identity relationship. Complete historical proof must remain demonstrable without recovering expired predecessors; the existing strict fold returns Unavailable if it cannot reconstruct a complete lifecycle. This limitation requires owner qualification, not fabricated missing events.

These are required provider behaviors. Platform now provides `IdentityHistoryCleanup.ProcessAsync` for one owner-inventoried retention unit through the existing custody contract. It validates the original policy/effective time/evidence, never destroys before exclusive expiry, bounds each provider wait to five seconds, and reports only a content-free outcome. Missing providers, failures, unknown acknowledgements and fresh checks that still allow reads remain Pending; a retry passes the same immutable evidence. Provider-confirmed destruction requires both the provider’s irreversible-destruction result and a fresh read denial. The provider still owns authenticated receipts, all-copy coverage, idempotent outcome lookup and independent lifecycle durability. This operation supplies no inventory, scheduler, production backend, backup destruction or independent restore qualification.

## Runtime gate and activation record

`Parties:Identity` must contain the exact approved versioned PolicyId, approved finite Retention and supported ExpiryTrigger. An unset/invalid policy returns Unavailable for binding reads and denies binding writes. A readable custody response alone is insufficient: policy ID, purpose, lifecycle flags and recorded expiry must match. Each read snapshots configuration and checks it again after awaits and before releasing evidence; changed/withdrawn configuration denies the result. Independent source authority, fresh custody, expiry and cancellation checks still apply.

The policy reference/version, 365-day duration, explicit post-profile-erasure scope, supported trigger and user approval are recorded above and in the [application spec](../../../../agents/_bmad-output/implementation-artifacts/spec-5-4-apply-365-day-lifecycle.md). Before production activation, the owners still need an exact custody/source target and copy inventory, independently authenticated cleanup/recovery/restore evidence and complete owner compatibility acceptance. The host now loads the accepted numeric policy; this does not enable history without custody. The older query fixture’s ten-day duration and the cleanup fixture’s receipts are synthetic and do not qualify a deployment.
