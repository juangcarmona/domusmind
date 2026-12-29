---
id: SB-MEALS-WEEK-START-REFUSED
type: structured-behaviour
title: "A plan does not start in the middle of the week of the household"
status: active
illustrates:
  - UC-MEALS-CREATE-PLAN
  - BR-MEALS-WEEK-DEFINITION
given:
  - "the week of the household starts on Sunday"
when: "a person creates, copies or fills from a template a plan that starts on Monday"
then:
  - "the plan is refused"
  - "that week still has no plan"
uses-terms:
  - TERM-MEAL-PLAN
---

## Intent

All the plans of a household follow its own week.

## Boundaries

None.
