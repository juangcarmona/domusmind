---
id: SB-LISTS-COMPLETED-COLLAPSED
type: structured-behaviour
title: "Checked items are collapsed and can be expanded"
status: active
illustrates:
  - UC-LISTS-OPEN-LIST
given:
  - A list has three unchecked items and two checked ones
when: a person opens the list and then expands Completed
then:
  - At first the list shows the three unchecked items and Completed (2)
  - After that it also shows the two checked items
uses-terms:
  - TERM-CHECKED-ITEM
  - TERM-LIST
---

## Intent

Keep what is left in sight and what is done within reach.

## Boundaries

None.
