---
id: BR-AREAS-ARCHIVED-LEAVES-WORK
type: business-rule
title: "Plans and lists lose an archived Area"
status: active
applies-to:
  - BC-RESPONSIBILITIES
  - BC-CALENDAR
  - BC-LISTS
uses-terms:
  - TERM-AREA
  - TERM-PLAN
  - TERM-LIST
  - TERM-LIST-ITEM
---

## Rule

When an Area is archived, the plans, lists and list items that reference it MUST lose their Area reference, and keep the rest. Archived lists lose it too. Restoring the Area MUST NOT give the reference back.

A plan, a list or a list item MUST only take an active Area of its own household.

For tasks and routines, see BR-TASKS-ARCHIVED-AREA-CLEARED and BR-TASKS-AREA-CATEGORISES-ONLY.

## Rationale

All the work of the household behaves in the same way. The owner decided it on 29 December 2026.

## Examples

- The list "Seeds" and the plan "Buy a mower" belong to Garden. When Garden is archived, both stay, without an Area.

## Exceptions

None.
