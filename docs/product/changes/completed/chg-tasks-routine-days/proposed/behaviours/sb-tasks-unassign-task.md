---
id: SB-TASKS-UNASSIGN-TASK
type: structured-behaviour
title: "A task loses its assignee"
status: active
illustrates:
  - UC-TASKS-UNASSIGN-TASK
given:
  - "a pending task with an assignee and a due date"
when: "a person removes the assignee"
then:
  - "the task has no assignee"
  - "its title, its due date and its state stay the same"
uses-terms:
  - TERM-TASK
  - TERM-TASK-ASSIGNEE
---

## Intent

A task can go back to the whole household.

## Boundaries

None.
