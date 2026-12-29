---
id: SB-TASKS-ROUTINE-NOT-BEFORE-CREATION
type: structured-behaviour
title: "A routine does not appear before the day it was created"
status: active
illustrates:
  - UC-TASKS-CREATE-ROUTINE
  - BR-TASKS-ROUTINE-HISTORY
given:
  - "a person creates a daily routine today"
when: "the person views the Agenda of the days before"
then:
  - "the routine does not appear on them"
  - "the routine appears from today on"
uses-terms:
  - TERM-ROUTINE
  - TERM-ROUTINE-OCCURRENCE
  - TERM-AGENDA
---

## Intent

A new routine does not claim that the household already had it.

## Boundaries

None.
