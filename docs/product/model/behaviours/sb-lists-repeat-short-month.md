---
id: SB-LISTS-REPEAT-SHORT-MONTH
type: structured-behaviour
title: "An item on the last day of the month appears every month"
status: active
illustrates:
  - UC-LISTS-SCHEDULE-ITEM
  - BR-LISTS-REPEAT-DAYS
given:
  - A list item is due on 31 January and repeats every month
  - The person answered that it repeats on the last day of the month
  - That year has no 29 February
when: a person looks at the Agenda of February and March
then:
  - The item appears on 28 February
  - It appears on 31 March and on no other day of that month
uses-terms:
  - TERM-ITEM-REPEAT-RULE
  - TERM-AGENDA
---

## Intent

Lose no month, because the family asked for the end of each one.

## Boundaries

None.
