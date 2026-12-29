---
id: SB-TASKS-ROUTINE-SHORT-MONTH-SKIPPED
type: structured-behaviour
title: "A routine on day 31 does not appear in a shorter month"
status: active
illustrates:
  - UC-TASKS-CREATE-ROUTINE
  - BR-TASKS-VALID-ROUTINE-RECURRENCE
given:
  - "a monthly routine on day 31"
when: "a person views the Agenda at the end of March, April and May"
then:
  - "the routine appears on 31 March and on 31 May"
  - "the routine does not appear in April"
uses-terms:
  - TERM-ROUTINE
  - TERM-ROUTINE-RECURRENCE
---

## Intent

The product does not move a routine by itself.

## Boundaries

None.
