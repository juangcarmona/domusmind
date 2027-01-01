---
id: FR-LISTS-PRIVATE-LIST
type: functional-requirement
title: "Lists are shared by default and can be private to one person"
status: active
derived-from:
  - UC-LISTS-MAKE-LIST-PRIVATE
  - BR-LISTS-PRIVATE-LIST
verification:
  - scenario-ref: SB-LISTS-EXISTING-STAY-SHARED
  - scenario-ref: SB-LISTS-PRIVATE-AT-CREATION
  - scenario-ref: SB-LISTS-SHARED-BY-DEFAULT
  - scenario-ref: SB-LISTS-CREATOR-PRIVACY-ROUNDTRIP
  - scenario-ref: SB-LISTS-PRIVATE-DIRECT-AND-LINKED-READS
  - scenario-ref: SB-LISTS-PRIVATE-WRITES
  - scenario-ref: SB-LISTS-PRIVATE-AGENDA
  - scenario-ref: SB-LISTS-PRIVATE-CHILD-MANAGER
  - scenario-ref: SB-LISTS-PRIVATE-CONVERSATIONS
  - scenario-ref: SB-LISTS-PRIVACY-CHANGED-PENDING-WORK
uses-terms:
  - TERM-LIST
provenance:
  source: "docs/_legacy/00_product/surfaces/lists.md (Purpose: shared by default, optionally private); interview: product owner decision Q-0027 (E-0158)"
  confidence: "medium"
  recovered-from: "interview"
---

## Requirement

The product MUST provide the web visibility choice in UC-LISTS-MAKE-LIST-PRIVATE and enforce BR-LISTS-PRIVATE-LIST across reads, writes and disclosures. The Structured Behaviours below make that boundary observable.

## Rationale

Households share most lists, but some lists are personal.
