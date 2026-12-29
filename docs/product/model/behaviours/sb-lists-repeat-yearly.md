---
id: SB-LISTS-REPEAT-YEARLY
type: structured-behaviour
title: "A yearly item appears once a year"
status: active
illustrates:
  - UC-LISTS-SCHEDULE-ITEM
  - BR-LISTS-REPEAT-DAYS
given:
  - A list item is due on 10 March 2027 and repeats every year
when: a person looks at the Agenda of March 2027 and March 2028
then:
  - The item appears on 10 March of each year
  - It appears on no other day
uses-terms:
  - TERM-ITEM-REPEAT-RULE
  - TERM-AGENDA
---

## Intent

Remember what happens once a year.

## Boundaries

None.
