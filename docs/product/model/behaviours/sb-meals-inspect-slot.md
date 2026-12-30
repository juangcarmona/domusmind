---
id: SB-MEALS-INSPECT-SLOT
type: structured-behaviour
title: "A selected meal shows its details and can be cleared or copied"
status: active
illustrates:
  - UC-MEALS-UPDATE-SLOT
  - UC-MEALS-VIEW-PLAN
given:
  - "a meal of Monday has a source and notes, and the same meal of Tuesday is Unplanned"
when: "a person selects the meal of Tuesday, copies the one of the previous day, and then clears it"
then:
  - "the inspector shows its source, notes and flags"
  - "after the copy, Tuesday has the same meal as Monday"
  - "after it is cleared, it is Unplanned again"
uses-terms:
  - TERM-MEAL-SLOT
---

## Intent

A repeated meal takes one action.

## Boundaries

A meal of the first day of the plan has no previous day to copy from. A copy does not lock the meal.
