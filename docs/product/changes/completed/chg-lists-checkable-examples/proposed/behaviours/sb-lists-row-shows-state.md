---
id: SB-LISTS-ROW-SHOWS-STATE
type: structured-behaviour
title: "A row shows the state of its item without growing"
status: active
illustrates:
  - UC-LISTS-OPEN-LIST
given:
  - An unchecked item is important, overdue and has a reminder
  - Another item of the list has only a name
when: a person opens the list
then:
  - The first row shows a filled star, the date in a warning colour and a bell
  - The row of the second item shows an empty star, and no date or bell
  - Both rows have the same height
uses-terms:
  - TERM-ITEM-IMPORTANCE
  - TERM-ITEM-TEMPORAL-FIELDS
---

## Intent

Recognise the state of an item at a glance in a dense list.

## Boundaries

None.
