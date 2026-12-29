---
id: SB-TASKS-ROUTINE-ASKS-ABOUT-SHORT-MONTHS
type: structured-behaviour
title: "The product asks what to do with a day that does not come every month"
status: active
illustrates:
  - UC-TASKS-CREATE-ROUTINE
  - BR-TASKS-VALID-ROUTINE-RECURRENCE
given:
  - "a person defines a monthly routine"
when: "the person chooses day 31"
then:
  - "the product asks whether to use the last day of the month or only day 31"
  - "the routine is not saved without an answer"
  - "the routine is saved as the person answers"
uses-terms:
  - TERM-ROUTINE
  - TERM-ROUTINE-RECURRENCE
---

## Intent

The person decides, and is not surprised in April.

## Boundaries

The question also comes with 29 and 30, and with a yearly routine on 29 February.
