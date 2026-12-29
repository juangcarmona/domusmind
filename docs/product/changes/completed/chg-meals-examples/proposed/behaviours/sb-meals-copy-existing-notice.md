---
id: SB-MEALS-COPY-EXISTING-NOTICE
type: structured-behaviour
title: "A plan that somebody else started is shown with a notice"
status: active
illustrates:
  - UC-MEALS-COPY-PREVIOUS-WEEK
  - BR-MEALS-ONE-PLAN-PER-WEEK
given:
  - "a person has an empty week open"
  - "another person has just created its plan"
when: "the first person copies the previous week"
then:
  - "the existing plan is shown"
  - "a notice says that the week already has a meal plan"
uses-terms:
  - TERM-MEAL-PLAN
---

## Intent

Two people can plan at the same time without losing work.

## Boundaries

None.
