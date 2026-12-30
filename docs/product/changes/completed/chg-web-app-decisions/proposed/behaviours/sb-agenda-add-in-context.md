---
id: SB-AGENDA-ADD-IN-CONTEXT
type: structured-behaviour
title: "Something new starts with the person, the day and the time where it was asked for"
status: active
illustrates:
  - UC-AGENDA-CREATE-FROM-AGENDA
given:
  - "the day of Marta is open"
when: "a person chooses her free hour at 15:00 and adds a plan"
then:
  - "the plan starts with Marta, that day and 15:00"
  - "the person can change them"
  - "the Agenda stays open"
uses-terms:
  - TERM-AGENDA
  - TERM-PLAN
---

## Intent

What is already on the screen is not typed again.

## Boundaries

None.
