---
id: SB-TASKS-FOREIGN-AREA-REJECTED
type: structured-behaviour
title: "Work does not take an Area that the household does not use"
status: active
illustrates:
  - UC-TASKS-CHANGE-DETAILS
  - UC-TASKS-CREATE-TASK
  - UC-TASKS-CREATE-ROUTINE
  - BR-TASKS-AREA-CATEGORISES-ONLY
given:
  - "an archived Area, and an Area of another household"
when: "a person gives one of them to a task or to a routine"
then:
  - "the change is refused"
  - "the task or the routine stays as it was, or is not created"
uses-terms:
  - TERM-TASK
  - TERM-ROUTINE
  - TERM-AREA
---

## Intent

An Area groups the work of its own household.

## Boundaries

None.
