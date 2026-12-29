---
id: SB-AREAS-NEW-TASK-FROM-AREA
type: structured-behaviour
title: "A new task starts in the Area with its Owner"
status: active
illustrates:
  - UC-AREAS-CREATE-WORK-FROM-AREA
given:
  - "an Area has an Owner"
when: "a person chooses a new task in its detail"
then:
  - "the form of the task has that Area"
  - "the Owner is already its assignee"
uses-terms:
  - TERM-AREA
  - TERM-AREA-OWNER
  - TERM-TASK
---

## Intent

New work stays linked to its Area.

## Boundaries

None.
