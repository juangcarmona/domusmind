---
id: SB-AGENDA-PHONE-SAME-PRODUCT
type: structured-behaviour
title: "The Agenda does the same on a phone"
status: active
illustrates:
  - UC-AGENDA-NAVIGATE
  - UC-AGENDA-CREATE-FROM-AGENDA
given:
  - "a person uses a phone"
when: "they change the scope, the mode and the day, and add a plan"
then:
  - "the scope and the mode are visible without another tap"
  - "a swipe goes to the next or the previous day"
  - "nothing scrolls sideways"
  - "the plan appears in the Agenda"
uses-terms:
  - TERM-AGENDA
  - TERM-AGENDA-SCOPE
  - TERM-AGENDA-MODE
---

## Intent

A phone is the same product in less space.

## Boundaries

None.
