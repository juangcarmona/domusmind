---
id: SB-LISTS-REPEAT-WITHOUT-DUE-DATE
type: structured-behaviour
title: "A repeat without a due date starts on the day it was set"
status: active
illustrates:
  - UC-LISTS-SCHEDULE-ITEM
  - BR-LISTS-REPEAT-DAYS
given:
  - A list item has no due date
when: a person sets it to repeat every month
then:
  - The item appears in the Agenda on that day, and on the same day of the next month
  - It appears on no day before that one
uses-terms:
  - TERM-ITEM-REPEAT-RULE
  - TERM-AGENDA
---

## Intent

Accept a repeat without asking for a date.

## Boundaries

None.
