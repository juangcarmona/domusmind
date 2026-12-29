---
id: SB-LISTS-CHECKED-ROW
type: structured-behaviour
title: "A checked item is struck through"
status: active
illustrates:
  - UC-LISTS-OPEN-LIST
given:
  - A list has a checked item
when: a person looks at its checked items
then:
  - The title of the item is struck through
  - Its row stands out less than the row of an unchecked item
uses-terms:
  - TERM-CHECKED-ITEM
---

## Intent

Separate what is done from what is left.

## Boundaries

None.
