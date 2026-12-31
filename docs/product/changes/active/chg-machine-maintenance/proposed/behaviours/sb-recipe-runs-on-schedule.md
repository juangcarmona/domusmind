---
id: SB-RECIPE-RUNS-ON-SCHEDULE
type: structured-behaviour
title: "An approved recipe runs again without asking"
status: active
illustrates:
  - UC-MAINTAIN-MACHINE-WITH-RECIPE
  - BR-MAINTENANCE-RECIPES
given:
  - "the operator approved version 2 of the clean-up recipe for every night on one machine"
  - "one finished work folder is there"
when: "The night run arrives"
then:
  - "the folder is removed and nobody is asked"
  - "the operator is told in private what was removed and what was kept"
  - "the other machines are not touched"
uses-terms:
  - TERM-MAINTENANCE-RECIPE
---

## Intent

Maintenance happens without the operator.

## Boundaries

A run with nothing to do is recorded and not announced.
