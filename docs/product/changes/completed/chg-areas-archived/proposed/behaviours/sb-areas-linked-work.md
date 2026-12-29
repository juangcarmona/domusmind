---
id: SB-AREAS-LINKED-WORK
type: structured-behaviour
title: "An Area shows its work and its lists"
status: active
illustrates:
  - UC-AREAS-REVIEW-OWNERSHIP
given:
  - "an Area has a pending task and a list"
when: "a person views the Areas and opens that one"
then:
  - "its row counts the task, and not the list"
  - "its detail shows the task and the list"
  - "the list opens from there"
uses-terms:
  - TERM-AREA
  - TERM-TASK
  - TERM-LIST
---

## Intent

Accountability is connected to the work that it covers.

## Boundaries

None.
