---
id: FR-PLATFORM-LIVING-MEMORY
type: functional-requirement
title: Implement living knowledge and restore-safe agent memory
status: draft
derived-from:
- UC-CONTINUE-PLATFORM-AGENT-WORK
- CON-PRODUCT-CURRENT-SCOPE
verification:
- id: CASE-1
  scenario: Memory types define ownership, lifetime, provenance, scope, sharing and current evidence dependencies;
    operational database changes and human corrections have explicit refresh semantics.
- id: CASE-2
  scenario: Complete exact finite handoffs across two sessions/models without sharing the sender's private notes;
    acknowledgement is neither approval nor execution.
- id: CASE-3
  scenario: Expiry, withdrawal, revocation and retired sources stay denied after rebuilding indexes or restoring
    an older database.
- id: CASE-4
  scenario: Reuse and integrate the synthetic candidate with current restricted retrieval/permanent retirement;
    agree retention, approval authority and backup obligations before real content.
---

## Requirement

Memory types MUST declare ownership, provenance, scope, sharing, validity and lifetime. Changes/corrections in authoritative data MUST have explicit refresh and invalidation semantics. Exact handoffs MUST be complete finite manifests, not a claim based on semantic top-k recall. Stored proposals, accepted decisions, results, receipts and execution permissions MUST remain distinct across restart and older restoration.

## Rationale

Keep operational data, derived evidence, summaries, private memory, shared handoffs and accepted decisions distinct within the integrated knowledge subsystem. Tracking: [#448](https://github.com/juangcarmona/domusmind/issues/448)
