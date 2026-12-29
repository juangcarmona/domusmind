---
id: SB-TASKS-ROUTINE-TIME-SPAN-AND-AREA
type: structured-behaviour
title: "A routine shows its time span and its Area"
status: active
illustrates:
  - UC-TASKS-CREATE-ROUTINE
given:
  - "the household has the Area Pets"
when: "a person creates a routine from 18:00 to 19:00 in Pets"
then:
  - "the routine has that time span and that Area"
  - "the Agenda shows it from 18:00 to 19:00"
uses-terms:
  - TERM-ROUTINE
  - TERM-AREA
---

## Intent

Recurring work often takes a known part of the day.

## Boundaries

None.
