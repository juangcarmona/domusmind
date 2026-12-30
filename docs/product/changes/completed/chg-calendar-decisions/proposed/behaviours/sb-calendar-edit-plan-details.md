---
id: SB-CALENDAR-EDIT-PLAN-DETAILS
type: structured-behaviour
title: "Editing a plan changes only what was edited"
status: active
illustrates:
  - UC-CALENDAR-EDIT-PLAN-DETAILS
given:
  - "a plan has a description, a participant and a reminder"
when: "a person renames it"
then:
  - "the plan has the new title"
  - "its description, time, participants and reminders are the same"
  - "its description disappears only when the person empties it"
uses-terms:
  - TERM-PLAN
  - TERM-PLAN-PARTICIPANT
  - TERM-REMINDER
---

## Intent

A quick correction never loses what somebody wrote before.

## Boundaries

None.
