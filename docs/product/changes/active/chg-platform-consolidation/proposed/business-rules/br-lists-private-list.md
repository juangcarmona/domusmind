---
id: BR-LISTS-PRIVATE-LIST
type: business-rule
title: "A list can optionally be private to one person"
status: active
applies-to:
  - BC-LISTS
uses-terms:
  - TERM-LIST
  - TERM-LIST-ITEM
  - TERM-AGENDA
provenance:
  source: "docs/_legacy/00_product/surfaces/lists.md (Purpose: shared by default, optionally private); interview: product owner decision Q-0027 (E-0158)"
  confidence: "medium"
  recovered-from: "interview"
---

## Rule

A list is shared with the household by default. A list can optionally be private to one person; a private list is not shared with the other people of the household (decided: Q-0027). The current code stores whether a list is private, but members have no way to make one private (observed: src/backend/DomusMind.Domain/Lists/ListVisibility.cs), so the implementation does not yet meet this obligation.

Not settled by the decision or the sources (inferred: gap): who may make a list private and to whom, whether a private list can be made shared again, and whether dated items of a private list appear in the Agenda only in that person's member scope or not at all.

## Rationale

Some lists are personal (for example a personal gift idea list) while living in the same household product (observed: docs/_legacy/00_product/surfaces/lists.md, Purpose).

## Examples

- A person keeps a private list of gift ideas; the rest of the household does not see it.
- A new grocery list, created without choosing privacy, is shared with everyone.

## Exceptions

Household managers can read the private list of a member with the Child role (BR-CHILD-INFORMATION-OPEN-TO-MANAGERS).
