---
id: SB-FAMILY-PET-JOINS-PLANS
type: structured-behaviour
title: "A pet joins plans and does not coordinate work"
status: active
illustrates:
  - UC-FAMILY-REGISTER-PET
  - BR-FAMILY-PET-RESTRICTIONS
given:
  - "a household has a pet"
when: "a person makes a plan only for the pet, and gives it a task and an Area"
then:
  - "the plan is created, and the Agenda shows it with the shared ones"
  - "the task and the Area are refused"
  - "the pet has no row in the Agenda"
uses-terms:
  - TERM-PET
  - TERM-PLAN
  - TERM-TASK
  - TERM-AREA
---

## Intent

Pets take part in the life of the household without being asked to do anything.

## Boundaries

None.
