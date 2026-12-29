---
id: SB-TASKS-ROUTINE-END-TIME-REJECTED
type: structured-behaviour
title: "A routine that ends without a start, or before it, is rejected"
status: active
illustrates:
  - UC-TASKS-CREATE-ROUTINE
  - BR-TASKS-VALID-ROUTINE-RECURRENCE
given:
  - "a routine without a time of day, or with one at 18:00"
when: "a person gives it an end time, or the end time 17:00"
then:
  - "the routine is not created"
uses-terms:
  - TERM-ROUTINE
  - TERM-ROUTINE-RECURRENCE
---

## Intent

A time span has a start and a later end.

## Boundaries

None.
