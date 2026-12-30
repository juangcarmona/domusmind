---
id: SB-AGENDA-ADD-FROM-WEEK
type: structured-behaviour
title: "A day of the week starts something new for that person"
status: active
illustrates:
  - UC-AGENDA-CREATE-FROM-AGENDA
given:
  - "the week of the household is open"
when: "a person chooses the free space of Marta on Wednesday, adds a plan and saves it"
then:
  - "the plan starts with Marta and Wednesday"
  - "it appears in the row of Marta"
  - "the free space of the household starts a plan for everyone"
uses-terms:
  - TERM-AGENDA
  - TERM-PLAN
  - TERM-AGENDA-MODE
---

## Intent

The gap that a person sees is the place where they fill it.

## Boundaries

None.
