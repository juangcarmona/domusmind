---
id: SB-CALENDAR-DATED-NOTE
type: structured-behaviour
title: "A note is kept on its day"
status: active
illustrates:
  - UC-CALENDAR-ADD-DATED-NOTE
given:
  - "the household has a plan on Wednesday"
when: "a child writes a note on Wednesday"
then:
  - "everyone sees the note on Wednesday and not on Thursday"
  - "the plan is the same"
  - "a note without text is rejected"
uses-terms:
  - TERM-HOUSEHOLD-TIMELINE
  - TERM-PLAN
---

## Intent

A family can remember what happened on a day without making a plan of it.

## Boundaries

None.
