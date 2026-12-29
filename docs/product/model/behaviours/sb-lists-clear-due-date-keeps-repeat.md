---
id: SB-LISTS-CLEAR-DUE-DATE-KEEPS-REPEAT
type: structured-behaviour
title: "Removing only the due date keeps the repeat"
status: active
illustrates:
  - UC-LISTS-SCHEDULE-ITEM
  - BR-LISTS-TEMPORAL-FIELDS-INDEPENDENT
given:
  - A list item is due on a Wednesday and repeats every Monday
when: a person removes only the due date
then:
  - The item has no due date and still repeats every Monday
  - The Agenda no longer shows it on that Wednesday
  - The Agenda still shows it on Mondays
uses-terms:
  - TERM-ITEM-TEMPORAL-FIELDS
  - TERM-ITEM-REPEAT-RULE
---

## Intent

Each part of the timing of an item can be removed alone.

## Boundaries

None.
