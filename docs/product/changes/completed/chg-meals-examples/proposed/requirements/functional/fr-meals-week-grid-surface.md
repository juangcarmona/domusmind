---
id: "FR-MEALS-WEEK-GRID-SURFACE"
type: "functional-requirement"
title: "Weekly meal planning surface"
status: "active"
derived-from:
  - "UC-MEALS-VIEW-PLAN"
  - "UC-MEALS-UPDATE-SLOT"
verification:
  - scenario-ref: "SB-MEALS-OPEN-CURRENT-WEEK"
  - scenario-ref: "SB-MEALS-INSPECT-SLOT"
  - scenario: "Quick actions on a cell assign a recipe, free text, external or leftovers, copy from the previous day, or clear, without a modal."
  - scenario-ref: "SB-MEALS-COPY-NOTHING-NOTICE"
  - scenario-ref: "SB-MEALS-COPY-EXISTING-NOTICE"
uses-terms:
  - "TERM-MEAL-PLAN"
  - "TERM-MEAL-SLOT"
provenance:
  source: "docs/_legacy/00_product/surfaces/meal-planning.md (Default State, Core Layout, Interaction, Header, Surface State Model, UX Rules)"
  confidence: "medium"
  recovered-from: "documentation"
---

## Requirement

The product MUST provide a weekly-first Meal Planning surface: a dense grid of days by meal types with the current day highlighted, a week navigator (previous, current, next), header actions for applying a template, copying the previous week and generating a shopping list, inline quick actions per cell, and an inspector as the only place for deep editing. Empty states MUST be actionable, actions in progress MUST not block the rest of the page, and recoverable failures MUST appear as compact inline notices (observed: docs/_legacy/00_product/surfaces/meal-planning.md). On mobile the grid is stacked day by day with a bottom sheet for detail (observed: docs/_legacy/00_product/surfaces/meal-planning.md, Shell).

## Rationale

Reuse must be faster than creation and a full week plannable in minutes (observed: surface, Success Criteria). Medium confidence: legacy surface prose, not an openspec requirement.
