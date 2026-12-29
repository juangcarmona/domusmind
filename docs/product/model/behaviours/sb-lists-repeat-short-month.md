---
id: SB-LISTS-REPEAT-SHORT-MONTH
type: structured-behaviour
title: "A monthly item of the 31st uses the last day of a shorter month"
status: active
illustrates:
  - UC-LISTS-SCHEDULE-ITEM
  - BR-LISTS-REPEAT-DAYS
given:
  - A list item is due on 31 January and repeats every month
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

Lose no month, and keep the day that the family chose.

## Boundaries

None.
