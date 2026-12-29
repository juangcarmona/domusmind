---
id: SB-MEALS-COPY-NOTHING-NOTICE
type: structured-behaviour
title: "Without a previous plan, the page says so and keeps its actions"
status: active
illustrates:
  - UC-MEALS-COPY-PREVIOUS-WEEK
  - UC-MEALS-VIEW-PLAN
given:
  - "neither this week nor the previous one has a plan"
when: "a person copies the previous week on the page"
then:
  - "a notice says that no meal plan was found for the previous week"
  - "the person can still start from scratch"
uses-terms:
  - TERM-MEAL-PLAN
---

## Intent

A small failure does not stop the planning.

## Boundaries

None.
