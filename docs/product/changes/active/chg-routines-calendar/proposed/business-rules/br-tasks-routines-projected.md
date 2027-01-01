---
id: BR-TASKS-ROUTINES-PROJECTED
type: business-rule
title: Routines are projected, not turned into tasks
status: active
applies-to:
  - BC-TASKS
uses-terms:
  - TERM-ROUTINE
  - TERM-ROUTINE-OCCURRENCE
  - TERM-AGENDA
  - TERM-TASK
provenance:
  source: openspec/specs/tasks/spec.md (Purpose, Notes 1); docs/_legacy/04_contexts/tasks.md (Routine Projection Model)
  confidence: high
  recovered-from: documentation
---

## Rule

A routine MUST NOT produce tasks or stored occurrences. Views compute the schedule for each household date under BR-TASKS-ROUTINE-HISTORY.

- Start with the dates of the active routine’s recurrence. With an end date, the schedule includes that date and stops afterwards. Without one, the pattern continues.
- Skipping a day removes only that occurrence.
- Changing one occurrence replaces its date, time or both. Show it once at the new slot, even on a day outside the usual pattern. Leave the other occurrences as they were. If two occurrences fall on the same day, show both.

## Rationale

Views follow the definition of the routine without background scheduling or persisted occurrences (observed: docs/_legacy/04_contexts/tasks.md, Routine Projection Model; openspec/specs/tasks/spec.md, Purpose).

## Examples

- "Weekly Trash, every Tuesday, household scope" appears on each Tuesday in the Agenda and no task is created (observed: docs/_legacy/04_contexts/tasks.md, Routine Projection Model).

## Exceptions

None.
