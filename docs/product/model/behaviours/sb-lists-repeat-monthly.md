---
id: SB-LISTS-REPEAT-MONTHLY
type: structured-behaviour
title: "A monthly item appears once a month from its due date"
status: active
illustrates:
  - UC-LISTS-SCHEDULE-ITEM
  - BR-LISTS-REPEAT-DAYS
given:
  - A list item is due on 10 March and repeats every month
when: a person looks at the Agenda from February to April
then:
  - The item appears on 10 March and on 10 April
  - It appears on no other day
uses-terms:
  - TERM-ITEM-REPEAT-RULE
  - TERM-AGENDA
---

## Intent

Show a monthly item when it matters, and only then.

## Boundaries

None.
