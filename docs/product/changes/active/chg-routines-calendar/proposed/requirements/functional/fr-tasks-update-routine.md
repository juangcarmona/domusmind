---
id: FR-TASKS-UPDATE-ROUTINE
type: functional-requirement
title: Update a routine going forward
status: active
derived-from:
  - UC-TASKS-UPDATE-ROUTINE
  - BR-TASKS-VALID-ROUTINE-RECURRENCE
  - BR-TASKS-ROUTINE-HISTORY
  - BR-TASKS-ROUTINES-PROJECTED
  - BR-REMINDER-DELIVERY
verification:
  - scenario-ref: "SB-TASKS-UPDATE-ROUTINE"
  - scenario-ref: "SB-TASKS-ROUTINE-CHANGE-FROM-ITS-DAY"
  - scenario: "Mira skips this Thursday’s dance class. It disappears from the household Agenda and Mira’s Agenda. Next Thursday still shows it."
  - scenario: "Leo sets 30 June as the end date for weekly lessons. A lesson on 30 June stays visible and the first lesson after that date disappears. Clearing the date restores the pattern."
  - scenario: "Mira ticks Remind me for Thursday classes at 17:00 and chooses one hour before. The group gets a reminder at 16:00 each week except on a skipped Thursday."
  - scenario: "For an untimed routine Leo can choose 18:00 the day before or 09:00 on the day. No lead time is offered."
  - scenario: "Leo unticks Remind me. The next lesson stays in the Agenda and the group receives no reminder."
  - scenario: "Mira moves one Thursday class to Friday at 18:00. Thursday is clear, Friday shows the class once and the group hears at 17:00 on Friday. The following Thursday stays at 17:00."
  - scenario: "Leo moves only this Saturday’s rehearsal from 10:00 to 11:00. Its fixed 09:00 reminder stays at 09:00."
  - scenario: "Mira moves a Thursday lesson to a Saturday that already has another lesson. Saturday shows both occurrences."
  - scenario: "Mira moves a lesson to 15:00 while its reminder is fixed at 16:00. Saving asks her to choose another reminder time."
uses-terms:
  - TERM-ROUTINE
  - TERM-ROUTINE-OCCURRENCE
  - TERM-REMINDER
provenance:
  source: "openspec/specs/tasks/spec.md (Requirement: Routine Update)"
  confidence: high
  recovered-from: documentation
---

## Requirement

The product MUST let a person update a routine's name, recurrence, colour, scope and target people while keeping its identity; only future projections change and the routine's history stays unchanged (observed: openspec/specs/tasks/spec.md, Requirement Routine Update).

The product MUST let a person set or clear the routine’s end date and reminder, skip one occurrence or change its date or time under UC-TASKS-UPDATE-ROUTINE.

## Rationale

Routines evolve with the household.
