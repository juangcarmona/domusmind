---
id: FR-TASKS-TASK-DETAILS
type: functional-requirement
title: Give a task a description, a colour and a timed due date
status: active
derived-from:
  - UC-TASKS-CREATE-TASK
verification:
  - scenario-ref: "SB-TASKS-DESCRIPTION-AND-COLOUR"
  - scenario-ref: "SB-TASKS-DUE-AT-A-TIME"
uses-terms:
  - TERM-TASK
  - TERM-AGENDA
provenance:
  source: "src/backend/DomusMind.Domain/Tasks/HouseholdTask.cs; src/backend/DomusMind.Domain/Tasks/ValueObjects/TaskSchedule.cs; interview: product owner decision Q-0058 (E-0158)"
  confidence: medium
  recovered-from: observation
---

## Requirement

The product MUST let a person give a task an optional description and an optional colour, and a due date that is either a date only or a date and a time to the minute (decided: Q-0058; observed: src/backend/DomusMind.Domain/Tasks/HouseholdTask.cs; src/backend/DomusMind.Domain/Tasks/ValueObjects/TaskSchedule.cs).

## Rationale

Some work needs more than a title to be understood, a colour to be recognised, or a specific time to be done at.
