---
id: BR-TASKS-DISTINCT-EXECUTION-MODELS
type: business-rule
title: Tasks, list items and plans stay distinct
status: active
applies-to:
  - BC-TASKS
uses-terms:
  - TERM-TASK
  - TERM-ROUTINE
  - TERM-LIST-ITEM
  - TERM-PLAN
provenance:
  source: openspec/specs/tasks/spec.md (Purpose); docs/_legacy/04_contexts/tasks.md (Tasks Is Not the Only Execution Model; Routine)
  confidence: high
  recovered-from: documentation
---

## Rule

A list item with a due date MUST NOT be treated as a task, and a routine MUST NOT create tasks (BR-TASKS-TASKS-CREATED-EXPLICITLY).

## Rationale

A person can track preparation separately from the activity itself.

## Examples

- “Dance class every Thursday” is a routine. “Pack the shoes for this Thursday” is a task. “Saturday’s recital” is a Plan.

## Exceptions

None.
