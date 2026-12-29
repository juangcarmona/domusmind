---
id: SB-LISTS-ARCHIVED-OPEN
type: structured-behaviour
title: "An open archived list says so and offers no change to its items"
status: active
illustrates:
  - UC-LISTS-BROWSE-LISTS
  - BR-LISTS-ARCHIVED-READ-ONLY
given:
  - "an archived list has items"
when: "a person opens it"
then:
  - "the person sees its items"
  - "the person sees that the list is archived"
  - "no way to add, check, edit, reorder or remove an item is offered"
  - "restoring the list is offered"
uses-terms:
  - TERM-ARCHIVED-LIST
  - TERM-LIST-ITEM
---

## Intent

A person can read what was put away without trying a change that is refused.

## Boundaries

Changes to the list itself are in SB-LISTS-ARCHIVED-CHANGE-REFUSED.
