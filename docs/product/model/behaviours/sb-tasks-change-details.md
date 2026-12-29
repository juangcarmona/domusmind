---
id: SB-TASKS-CHANGE-DETAILS
type: structured-behaviour
title: "The description and the Area of a pending task change"
status: active
illustrates:
  - UC-TASKS-CHANGE-DETAILS
  - BR-TASKS-CLOSED-TASK-FINAL
given:
  - "a pending task with a description, an assignee and a due date"
when: "a person changes its description and its Area"
then:
  - "the task shows the new description and the new Area"
  - "the rest of the task stays the same"
  - "the same change is refused when the task is closed"
uses-terms:
  - TERM-TASK
  - TERM-AREA
---

## Intent

What was written in a hurry can be completed later.

## Boundaries

None.
