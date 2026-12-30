---
id: SB-AGENDA-MONTH-SHOWS-A-DAY
type: structured-behaviour
title: "The month shows the load of each day and the entries of one"
status: active
illustrates:
  - UC-AGENDA-NAVIGATE
  - UC-AGENDA-VIEW-HOUSEHOLD-AGENDA
  - UC-AGENDA-VIEW-MEMBER-AGENDA
given:
  - "the last day of the month has two plans"
when: "a person opens the month, for the household or for somebody, and chooses that day"
then:
  - "each day is under its day of the week, and that day shows that it has entries"
  - "its entries appear below the month"
  - "the mode is still Month"
uses-terms:
  - TERM-AGENDA
  - TERM-AGENDA-MODE
  - TERM-AGENDA-SCOPE
---

## Intent

A person goes from one day to another without losing the month.

## Boundaries

None.
