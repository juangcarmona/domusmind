---
id: BR-AGENDA-LIST-ITEMS-HOUSEHOLD-ROW
type: business-rule
title: "Projected list items sit in the household's shared row"
status: active
uses-terms:
  - "TERM-LIST-ITEM"
  - "TERM-AGENDA-SCOPE"
provenance:
  source: "docs/_legacy/00_product/surfaces/agenda.md (Projected List Item Scope Placement Rules)"
  confidence: "medium"
  recovered-from: "documentation"
---

## Rule

Shared-list items appear in the shared household row or lane in Household scope, never in a person's row; in a Month cell they add to the day's count. In Member scope eligible items appear in the non-timed section, ordered by importance then due date. Private-list eligibility and scope follow BR-LISTS-PRIVATE-LIST before placement or counting.

## Rationale

Shared items remain household memory. A private list is a visibility choice, not a work assignment.

## Examples

- "Renew car insurance" due Thursday appears in the shared row of Thursday's board (inferred example).

## Exceptions

None.
