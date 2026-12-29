---
id: SB-TASKS-ROUTINE-CHANGE-FROM-ITS-DAY
type: structured-behaviour
title: "A change of a routine counts from its day"
status: active
illustrates:
  - UC-TASKS-UPDATE-ROUTINE
  - BR-TASKS-ROUTINE-HISTORY
given:
  - "a daily routine was created three days ago"
when: "a person changes its name, colour and days today"
then:
  - "the three past days show the routine as it was"
  - "from today on, the Agenda shows the new definition"
uses-terms:
  - TERM-ROUTINE
  - TERM-ROUTINE-OCCURRENCE
  - TERM-AGENDA
---

## Intent

The past does not change when the routine does.

## Boundaries

None.
