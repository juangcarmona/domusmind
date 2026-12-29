---
id: SB-TASKS-ROUTINE-LAST-DAY-OF-MONTH
type: structured-behaviour
title: "A routine on the last day of the month appears every month"
status: active
illustrates:
  - UC-TASKS-CREATE-ROUTINE
  - BR-TASKS-VALID-ROUTINE-RECURRENCE
given:
  - "a monthly routine on the last day of the month"
when: "a person views the Agenda at the end of February, March and April"
then:
  - "the routine appears on the last day of each one, also in a leap year"
uses-terms:
  - TERM-ROUTINE
  - TERM-ROUTINE-RECURRENCE
---

## Intent

A person can ask for the end of the month, whichever its length.

## Boundaries

None.
