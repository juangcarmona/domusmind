---
id: SB-TASKS-RENAME-TASK
type: structured-behaviour
title: "A pending task is renamed"
status: active
illustrates:
  - UC-TASKS-RENAME-TASK
given:
  - "a pending task with an assignee and a due date"
when: "a person changes its title"
then:
  - "the task shows the new title"
  - "its assignee, its due date and its state stay the same"
uses-terms:
  - TERM-TASK
---

## Intent

A title written in a hurry can be corrected.

## Boundaries

None.
