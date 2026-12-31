---
id: SB-MACHINE-WORK-CONNECTION-RETURNS
type: structured-behaviour
title: "A change that cuts the connection undoes itself"
status: active
illustrates:
  - UC-ASK-FOR-MACHINE-WORK
  - BR-OPEN-MACHINE-WORK
given:
  - "the operator confirmed a network change on a machine"
  - "the change leaves the machine unreachable"
when: "The stated time passes and the connection has not returned"
then:
  - "the machine returns to its earlier configuration"
  - "the operator is told that the change was undone"
uses-terms:
  - TERM-MAINTENANCE-RECIPE
---

## Intent

A mistake does not leave the household without its machine.

## Boundaries

None.
