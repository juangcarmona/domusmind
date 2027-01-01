---
id: FR-LISTS-ARCHIVE-LIST
type: functional-requirement
title: Archive a list without losing data
status: active
derived-from:
  - BR-CHILD-LIMITS
  - UC-LISTS-ARCHIVE-LIST
  - BR-LISTS-ARCHIVE-STATE
  - BR-LISTS-ARCHIVED-READ-ONLY
verification:
  - scenario: A child tries to archive an entry they did not create. It stays active.
  - scenario-ref: SB-LISTS-ARCHIVE
  - scenario-ref: SB-LISTS-ARCHIVE-TWICE-REJECTED
  - scenario-ref: SB-LISTS-ARCHIVED-ITEM-ADD-REFUSED
  - scenario-ref: SB-LISTS-ARCHIVED-ITEM-CHECK-REFUSED
  - scenario-ref: SB-LISTS-ARCHIVED-CHANGE-REFUSED
  - scenario-ref: SB-LISTS-ARCHIVED-PLAN-CUE
uses-terms:
  - TERM-ARCHIVED-LIST
provenance:
  source: "openspec/specs/lists/spec.md (Requirement: List Archive); interview: product owner decision Q-0031 (E-0158)"
  confidence: high
  recovered-from: documentation
---

## Requirement

The product MUST let a household archive an active list, removing it from the active collection while preserving every item's name, quantity, note and checked state, and without changing a linked Area or Plan. Archiving an already archived list MUST be rejected. While archived, the list MUST be read-only: any change to its items, or to its name, kind, colour, Area or linked Plan, MUST be rejected until it is restored (decided: Q-0031, and by the owner on 2026-12-29). Its Plan MUST NOT show the cue of the list while it is archived.

## Rationale

Households put lists away between uses without losing them.
