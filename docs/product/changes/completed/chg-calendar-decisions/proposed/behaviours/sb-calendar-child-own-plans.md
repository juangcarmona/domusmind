---
id: SB-CALENDAR-CHILD-OWN-PLANS
type: structured-behaviour
title: "A child plans for themselves"
status: active
illustrates:
  - UC-CALENDAR-SCHEDULE-PLAN
  - UC-CALENDAR-RESCHEDULE-PLAN
  - UC-CALENDAR-CANCEL-PLAN
  - BR-CALENDAR-WHO-PLANS-FOR-WHOM
given:
  - "Vera is a child of the household"
when: "she creates a plan for herself, and then others that include her mother or nobody"
then:
  - "the plan for herself is created, and she can move it, edit it, change its reminders and cancel it"
  - "the other plans are not created"
  - "she cannot add her mother to her plan, or leave it herself"
uses-terms:
  - TERM-PLAN
  - TERM-PLAN-PARTICIPANT
---

## Intent

A child organises their own time and nobody else's.

## Boundaries

None.
