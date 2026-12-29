---
id: SB-MEALS-OPEN-CURRENT-WEEK
type: structured-behaviour
title: "Meals opens on the current week"
status: active
illustrates:
  - UC-MEALS-VIEW-PLAN
given:
  - "the household has a plan for this week and none for the next one"
when: "a person opens Meals, and then goes to the next week"
then:
  - "this week shows its full grid, with today marked"
  - "the next week shows the actions to start a plan"
uses-terms:
  - TERM-MEAL-PLAN
  - TERM-MEAL-SLOT
---

## Intent

The answer to what we eat this week needs no search.

## Boundaries

None.
