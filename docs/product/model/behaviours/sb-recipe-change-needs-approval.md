---
id: SB-RECIPE-CHANGE-NEEDS-APPROVAL
type: structured-behaviour
title: "A changed recipe waits for a new approval"
status: active
illustrates:
  - UC-MAINTAIN-MACHINE-WITH-RECIPE
  - BR-MAINTENANCE-RECIPES
given:
  - "version 2 of a recipe is approved and scheduled"
  - "version 3 removes more kinds of things"
when: "The next run arrives"
then:
  - "version 2 runs"
  - "version 3 waits for the operator, with its difference"
uses-terms:
  - TERM-MAINTENANCE-RECIPE
---

## Intent

An approval covers what the operator read.

## Boundaries

None.
