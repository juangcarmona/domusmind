---
id: SB-CALENDAR-CHILD-READS-OTHER-PLANS
type: structured-behaviour
title: "A child reads the plans that they did not create"
status: active
illustrates:
  - UC-CALENDAR-RESCHEDULE-PLAN
  - UC-CALENDAR-CANCEL-PLAN
  - UC-CALENDAR-EDIT-PLAN-DETAILS
  - UC-CALENDAR-MANAGE-PLAN-PARTICIPANTS
  - UC-CALENDAR-MANAGE-PLAN-REMINDERS
  - BR-CALENDAR-WHO-PLANS-FOR-WHOM
given:
  - "a parent created a dentist plan for Vera, who is a child"
  - "there is an old plan for Vera, and nobody knows who created it"
when: "she opens each one and tries to change it"
then:
  - "she sees both plans"
  - "the product says that only an adult can change them"
  - "every change is refused, and an adult can still make it"
uses-terms:
  - TERM-PLAN
  - TERM-PLAN-PARTICIPANT
---

## Intent

The decisions of the parents stay with the parents, also when nobody recorded who made them.

## Boundaries

None.
