---
id: SB-AREAS-ARCHIVED-LEAVES-WORK
type: structured-behaviour
title: "Plans and lists lose an archived Area"
status: active
illustrates:
  - UC-AREAS-ARCHIVE-AREA
  - BR-AREAS-ARCHIVED-LEAVES-WORK
given:
  - "a plan, a list and an item of another list belong to the Area Garden"
when: "a person archives Garden, and later restores it"
then:
  - "the plan, the list and the item have no Area"
  - "the rest of them stays the same"
  - "they have no Area after Garden is restored"
uses-terms:
  - TERM-AREA
  - TERM-PLAN
  - TERM-LIST
  - TERM-LIST-ITEM
---

## Intent

Work does not depend on an Area that was put away.

## Boundaries

None.
