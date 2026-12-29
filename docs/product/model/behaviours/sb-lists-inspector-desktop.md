---
id: SB-LISTS-INSPECTOR-DESKTOP
type: structured-behaviour
title: "On a desktop an item opens beside its list"
status: active
illustrates:
  - UC-LISTS-OPEN-LIST
  - UC-LISTS-BROWSE-LISTS
given:
  - A person has a list open on a desktop screen
when: they select an item
then:
  - The lists of the household, the open list and the item are visible at the same time
  - The item shows its status, title, importance, time, quantity and note, and lets them remove it
  - No dialog or other page opens
uses-terms:
  - TERM-LIST
  - TERM-LIST-ITEM
---

## Intent

Change any part of an item without losing sight of the list.

## Boundaries

None.
