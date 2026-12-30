---
id: SB-WEB-CAPTURE-STAYS-LOCAL
type: structured-behaviour
title: "Adding something does not leave the surface"
status: active
illustrates:
  - UC-WEB-MOVE-BETWEEN-SURFACES
  - UC-AGENDA-CREATE-FROM-AGENDA
given:
  - "a person is looking at an Area, and then at a list"
when: "they add a plan from the Area and an item in the list"
then:
  - "the plan is created and the Areas are still there"
  - "the item appears in the list that was open"
uses-terms:
  - TERM-PLAN
  - TERM-AREA
  - TERM-LIST
---

## Intent

Writing something down does not interrupt what a person was doing.

## Boundaries

None.
