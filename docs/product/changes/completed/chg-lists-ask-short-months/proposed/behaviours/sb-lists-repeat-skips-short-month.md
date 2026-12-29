---
id: SB-LISTS-REPEAT-SKIPS-SHORT-MONTH
type: structured-behaviour
title: "An item that repeats only on day 31 does not appear in a shorter month"
status: active
illustrates:
  - UC-LISTS-SCHEDULE-ITEM
  - BR-LISTS-REPEAT-DAYS
given:
  - "a list item is due on 31 January"
  - "the person answered that it repeats only on that day"
when: "a person looks at the Agenda of February, March and April"
then:
  - "the item appears on 31 March"
  - "it does not appear in February or April"
uses-terms:
  - TERM-ITEM-REPEAT-RULE
  - TERM-ITEM-TEMPORAL-FIELDS
---

## Intent

Some things only make sense on their own day.

## Boundaries

None.
