---
id: SB-LISTS-REPEAT-ASKS-SHORT-MONTH
type: structured-behaviour
title: "The product asks what to do with a repeat on a day that does not come every month"
status: active
illustrates:
  - UC-LISTS-SCHEDULE-ITEM
  - BR-LISTS-REPEAT-DAYS
given:
  - "a list item is due on 31 January"
when: "a person makes it repeat every month"
then:
  - "the product asks whether to use the last day of the month or only day 31"
  - "the repeat is not saved without an answer"
  - "the question goes away when the due date moves to a day that every month has"
uses-terms:
  - TERM-ITEM-REPEAT-RULE
  - TERM-ITEM-TEMPORAL-FIELDS
---

## Intent

The person decides, and is not surprised in February.

## Boundaries

The question also comes with 29 and 30, and with a yearly repeat on 29 February.
