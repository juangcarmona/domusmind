---
id: UC-TASKS-UPDATE-ROUTINE
type: use-case
title: Update a routine
status: active
primary-actor: ACT-HOUSEHOLD-MEMBER
supporting-actors: []
bounded-context: BC-TASKS
governed-by:
  - BR-TASKS-VALID-ROUTINE-RECURRENCE
  - BR-TASKS-PEOPLE-SCOPE-NEEDS-TARGETS
  - BR-TASKS-ROUTINES-PROJECTED
  - BR-TASKS-ROUTINE-HISTORY
  - BR-REMINDER-DELIVERY
uses-terms:
  - TERM-ROUTINE
  - TERM-ROUTINE-RECURRENCE
  - TERM-ROUTINE-SCOPE
  - TERM-ROUTINE-OCCURRENCE
  - TERM-REMINDER
provenance:
  source: "openspec/specs/tasks/spec.md (Routine Update); src/backend/DomusMind.Domain/Tasks/Routine.cs; interview: product owner decision Q-0006 (E-0158); interview: product owner decision Q-0058 (E-0158)"
  confidence: high
  recovered-from: documentation
---

## Goal

Change the usual schedule or just one day.

## Trigger

The household's routine changes.

## Preconditions

The routine exists.

## Main Flow

1. The person changes the routine's name, recurrence, colour, scope or target people (and its end time and Area, decided: Q-0058; observed: src/backend/DomusMind.Domain/Tasks/Routine.cs, Update). Routine kind is not part of the product (decided: Q-0006).
2. The person may set, change or clear an end date. The end time still describes the time of day.
3. The person can tick “Remind me” (“Avisar”) and choose how long before the start to be reminded (a positive interval), or a fixed time on the day itself or the day before. Without a start time only the fixed choices are available. Unticking the box turns reminders off.
4. The product updates the definition; the routine keeps its identity.

## Alternative Flows

- For a single occurrence, the person selects its date and chooses to skip it or change its date or time. The resulting schedule follows BR-TASKS-ROUTINES-PROJECTED.

## Failure Conditions

- If a reminder would arrive after the activity has started, saving asks the person to choose another reminder time.

- The new recurrence is invalid, or people scope has no target people: the update is rejected (observed: same rules as creation; code enforces scope on update).

## Postconditions

Future Agenda projections reflect the new definition; the routine's history is unchanged (observed: openspec/specs/tasks/spec.md, Routine Update).
