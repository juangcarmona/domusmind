---
id: FR-TASKS-CREATE-ROUTINE
type: functional-requirement
title: Define a recurring routine
status: active
derived-from:
  - UC-TASKS-CREATE-ROUTINE
  - BR-TASKS-VALID-ROUTINE-RECURRENCE
  - BR-TASKS-PEOPLE-SCOPE-NEEDS-TARGETS
verification:
  - scenario-ref: "SB-TASKS-CREATE-WEEKLY-ROUTINE"
  - scenario-ref: "SB-TASKS-ROUTINE-INVALID-RECURRENCE-REJECTED"
  - scenario-ref: "SB-TASKS-ROUTINE-PEOPLE-SCOPE-NEEDS-TARGETS"
  - scenario-ref: "SB-TASKS-ROUTINE-NOT-BEFORE-CREATION"
  - scenario-ref: "SB-TASKS-ROUTINE-SHORT-MONTH-SKIPPED"
  - scenario-ref: "SB-TASKS-ROUTINE-LAST-DAY-OF-MONTH"
  - scenario-ref: "SB-TASKS-ROUTINE-ASKS-ABOUT-SHORT-MONTHS"
  - scenario: "Mira creates a Thursday class with an end date and a fixed reminder for Wednesday at 18:00. Both choices are present when she reopens it."
uses-terms:
  - TERM-ROUTINE
  - TERM-ROUTINE-RECURRENCE
  - TERM-ROUTINE-SCOPE
provenance:
  source: "openspec/specs/tasks/spec.md (Requirement: Routine Creation); interview: product owner decision Q-0006 (E-0158)"
  confidence: high
  recovered-from: documentation
---

## Requirement

The product MUST let a person define a routine with a name, a scope (household or specific people), a colour and a recurrence (Daily, Weekly, Monthly or Yearly with its day selectors), optionally with a time of day. The person MUST be able to choose the last day of the month, and the product MUST ask about it when a chosen day does not come in every month. A new routine MUST start active and MUST NOT produce tasks. Invalid recurrences and people scopes without target people MUST be rejected (observed: openspec/specs/tasks/spec.md, Requirement Routine Creation). The openspec also names a routine kind; routine kind is not part of the product (decided: Q-0006).

The person MUST also be able to set the optional end date and reminder in UC-TASKS-CREATE-ROUTINE.

## Rationale

A family can enter the usual schedule once.
