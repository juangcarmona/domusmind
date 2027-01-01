---
id: UC-TASKS-DELETE-ROUTINE
type: use-case
title: Delete a routine
status: active
primary-actor: ACT-HOUSEHOLD-MEMBER
supporting-actors: []
bounded-context: BC-TASKS
governed-by:
  - BR-CHILD-LIMITS
uses-terms:
  - TERM-ROUTINE
provenance:
  source: "docs/_legacy/04_contexts/tasks.md (Commands, Domain Events Emitted); openspec/specs/tasks/spec.md (Notes 5); src/backend/DomusMind.Domain/Tasks/Routine.cs; src/backend/DomusMind.Application/Features/Tasks/DeleteRoutine/DeleteRoutineCommandHandler.cs; interview: product owner decision Q-0009 (E-0158)"
  confidence: medium
  recovered-from: documentation
---

## Goal

Remove a routine that no longer applies (observed: docs/_legacy/04_contexts/tasks.md, Commands, DeleteRoutine; Domain Events Emitted, RoutineDeleted). Deleting a routine is current product (decided: Q-0009).

## Trigger

The household stops doing the recurring work for good.

## Preconditions

The routine exists.

## Main Flow

1. The person deletes the routine.
2. The product removes it; it no longer appears anywhere.

## Alternative Flows

None stated.

## Failure Conditions

- The product refuses the request under BR-CHILD-LIMITS. Nothing changes.

## Postconditions

The routine no longer exists.
