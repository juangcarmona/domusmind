---
id: SB-LISTS-INSPECTOR-MOBILE
type: structured-behaviour
title: "On a phone an item opens over its list"
status: active
illustrates:
  - UC-LISTS-OPEN-LIST
  - UC-LISTS-BROWSE-LISTS
given:
  - A person has a list open on a phone
when: they open the other lists, go back and select an item
then:
  - The lists of the household open in a drawer
  - The item opens in a sheet at the bottom, with the same commands as on a desktop
uses-terms:
  - TERM-LIST
  - TERM-LIST-ITEM
---

## Intent

Give a phone the same commands in the space it has.

## Boundaries

None.
