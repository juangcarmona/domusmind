---
id: SB-AGENDA-ENTRIES-IN-ORDER
type: structured-behaviour
title: "What needs attention comes first and each kind is told apart"
status: active
illustrates:
  - UC-AGENDA-VIEW-HOUSEHOLD-AGENDA
  - BR-AGENDA-ENTRY-PRIORITY-ORDER
given:
  - "a day has a task, an important list item, a plan at 09:00, a plan without a time and another list item"
when: "a person looks at that day in Day mode and in Week mode"
then:
  - "the entries appear in that order in both"
  - "tasks, plans, important list items and the other list items have different marks"
  - "a list item says that it comes from a list"
uses-terms:
  - TERM-AGENDA
  - TERM-PLAN
  - TERM-TASK
  - TERM-LIST-ITEM
---

## Intent

Nobody needs a legend to know what is what.

## Boundaries

None.
