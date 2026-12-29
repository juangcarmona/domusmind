---
id: SB-LISTS-OPEN-FROM-AGENDA
type: structured-behaviour
title: "A list item in the Agenda opens in its list"
status: active
illustrates:
  - UC-LISTS-SEE-ITEMS-IN-AGENDA
  - BR-AGENDA-PROJECTION-READ-ONLY
given:
  - The Agenda shows an item of the Shopping list that is due today
when: a person selects the item and then chooses Open in Lists
then:
  - The Agenda first shows the title, the due date, the checked state and the name of the list
  - It offers no way to edit the item there
  - The Shopping list opens and shows the item
uses-terms:
  - TERM-PROJECTED-LIST-ITEM
  - TERM-AGENDA
---

## Intent

Editing only in Lists keeps one owner for the item.

## Boundaries

None.
