---
id: SB-TASKS-AGENDA-KEEPS-COMPLETED-TASK
type: structured-behaviour
title: "A completed task stays on its day in the Agenda"
status: active
illustrates:
  - UC-TASKS-SEE-WORK-IN-AGENDA
given:
  - "a task is due on a date"
when: "a person completes it and views the Agenda of that date"
then:
  - "the task appears with less emphasis"
  - "the task cannot be edited"
uses-terms:
  - TERM-TASK
  - TERM-AGENDA
---

## Intent

The day shows what was done, not only what is left.

## Boundaries

A cancelled task does not appear.
