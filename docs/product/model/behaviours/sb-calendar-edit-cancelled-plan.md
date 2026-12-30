---
id: SB-CALENDAR-EDIT-CANCELLED-PLAN
type: structured-behaviour
title: "A cancelled plan cannot be edited"
status: active
illustrates:
  - UC-CALENDAR-EDIT-PLAN-DETAILS
  - BR-CALENDAR-CANCELLED-PLAN-IS-CLOSED
given:
  - "a plan is cancelled"
when: "a person tries to change its title"
then:
  - "the change is rejected"
  - "the plan is the same"
uses-terms:
  - TERM-PLAN
---

## Intent

What was cancelled stays as it was.

## Boundaries

None.
