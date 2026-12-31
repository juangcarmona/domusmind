---
id: SB-MACHINE-WORK-SHOWS-CHANGE
type: structured-behaviour
title: "Open work changes nothing before the confirmation"
status: active
illustrates:
  - UC-ASK-FOR-MACHINE-WORK
  - BR-OPEN-MACHINE-WORK
given:
  - "the operator asks their agent why a disk of a machine is filling"
  - "a log there grows without limit"
when: "The agent finds the cause"
then:
  - "the operator sees the exact change, what it affects and how to undo it"
  - "the machine has not changed"
  - "after one confirmation that change is made, and no other"
uses-terms:
  - TERM-MAINTENANCE-RECIPE
---

## Intent

The agent does the work and the operator decides.

## Boundaries

None.
