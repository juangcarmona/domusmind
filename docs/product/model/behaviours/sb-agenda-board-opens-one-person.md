---
id: SB-AGENDA-BOARD-OPENS-ONE-PERSON
type: structured-behaviour
title: "The board shows two entries of each person and opens the rest in place"
status: active
illustrates:
  - UC-AGENDA-VIEW-HOUSEHOLD-AGENDA
given:
  - "Marta and Luis have five entries each today"
  - "a list item is due today"
when: "a person opens the rest of Marta, and then the rest of Luis"
then:
  - "before that, each one shows two entries and +3"
  - "the five entries of Luis are visible, and Marta shows two again"
  - "the list item is in the row of the household, which comes first"
uses-terms:
  - TERM-AGENDA
  - TERM-AGENDA-SCOPE
---

## Intent

The whole household fits in one look.

## Boundaries

None.
