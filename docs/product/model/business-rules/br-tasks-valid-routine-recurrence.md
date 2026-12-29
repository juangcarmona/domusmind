---
id: BR-TASKS-VALID-ROUTINE-RECURRENCE
type: business-rule
title: A routine needs a valid recurrence
status: active
uses-terms:
  - TERM-ROUTINE
  - TERM-ROUTINE-RECURRENCE
provenance:
  source: openspec/specs/tasks/spec.md (Routine Creation); docs/_legacy/04_contexts/tasks.md (Routine Integrity); src/backend/DomusMind.Domain/Tasks/ValueObjects/RoutineSchedule.cs
  confidence: high
  recovered-from: observation
---

## Rule

A routine MUST have a recurrence with a frequency of Daily, Weekly, Monthly or Yearly; Weekly MUST select at least one day of the week, Monthly at least one day of the month, and Yearly a month of the year and at least one day of the month. "The last day of the month" counts as a day of the month. A Yearly routine MUST NOT name a day that its month never has.

When a day does not come in every month or year, such as 31, the routine does not appear when the day does not come. The product MUST NOT move it to another day by itself. When a person chooses such a day, the product MUST ask whether to use the last day of the month instead.

## Rationale

A routine without a resolvable set of dates could never be shown (observed: openspec/specs/tasks/spec.md, Routine Creation; docs/_legacy/04_contexts/tasks.md, Invariants, Routine Integrity).

## Examples

- A monthly routine on day 31 appears in March and May, and not in April. On the last day of the month, it appears on 31 March, 30 April and 31 May (decided by the owner on 2026-12-29).
- A yearly routine on 31 April is rejected.
- A weekly routine with no days selected is rejected (observed: openspec/specs/tasks/spec.md, scenario Routine with invalid recurrence is rejected).
- Days of the month must be 1 to 31 and the month 1 to 12 (observed: src/backend/DomusMind.Domain/Tasks/ValueObjects/RoutineSchedule.cs).
- If an end time is given, a time must be given too and the end time must be later (observed: src/backend/DomusMind.Domain/Tasks/ValueObjects/RoutineSchedule.cs).

## Exceptions

None.
