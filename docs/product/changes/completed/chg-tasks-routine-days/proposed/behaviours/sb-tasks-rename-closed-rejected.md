---
id: SB-TASKS-RENAME-CLOSED-REJECTED
type: structured-behaviour
title: "A closed task is not renamed"
status: active
illustrates:
  - UC-TASKS-RENAME-TASK
  - BR-TASKS-CLOSED-TASK-FINAL
given:
  - "a completed or cancelled task"
when: "a person tries to change its title"
then:
  - "the change is refused"
  - "the task keeps its title"
uses-terms:
  - TERM-TASK
  - TERM-TASK-STATUS
---

## Intent

Closed tasks are history.

## Boundaries

None.
