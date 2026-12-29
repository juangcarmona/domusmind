---
id: SB-TASKS-DUE-AT-A-TIME
type: structured-behaviour
title: "A task due at a time shows the time in the Agenda"
status: active
illustrates:
  - UC-TASKS-CREATE-TASK
  - UC-TASKS-SEE-WORK-IN-AGENDA
given:
  - "a task is due on a date at 18:30"
when: "a person views the Agenda of that date, and changes the title of the task"
then:
  - "the task appears on that date with that time"
  - "the task keeps its time after the change"
uses-terms:
  - TERM-TASK
  - TERM-AGENDA
---

## Intent

Some work has its hour.

## Boundaries

None.
