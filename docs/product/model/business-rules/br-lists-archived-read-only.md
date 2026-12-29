---
id: BR-LISTS-ARCHIVED-READ-ONLY
type: business-rule
title: "Archived lists are read-only until restored"
status: active
uses-terms:
  - TERM-ARCHIVED-LIST
  - TERM-LIST-ITEM
  - TERM-CHECKED-ITEM
provenance:
  source: "openspec/specs/lists/spec.md (Requirement: Item Addition, 'add a new item to an active list'); src/backend/DomusMind.Domain/Lists/SharedList.cs (no archived check on item operations); interview: product owner decision Q-0031 (E-0158); owner decision of 2026-12-29 (#620)"
  confidence: "high"
  recovered-from: "interview"
---

## Rule

An archived list is read-only: no item can be added, checked or unchecked, edited, reordered or removed until the list is restored (decided: Q-0031; observed: openspec/specs/lists/spec.md, Item Addition, adding only to an active list). Once restored, the list accepts item changes again like any other active list.

The list itself does not change either: its name, kind, colour, Area and linked Plan stay as they were until it is restored.

An archived list can be restored, and it can be deleted permanently (BR-LISTS-DELETE-PERMANENT).

## Rationale

An archived list is put away with its data intact; keeping it read-only protects the state it will be restored to.

## Examples

- Adding "sunscreen" to an archived packing list is rejected; after restoring the list it can be added.
- Checking an item on an archived list is rejected.
- Renaming an archived list is rejected; after restoring it, it can be renamed.

## Exceptions

When the Area of an archived list is archived, the list loses it (BR-AREAS-ARCHIVED-LEAVES-WORK).
