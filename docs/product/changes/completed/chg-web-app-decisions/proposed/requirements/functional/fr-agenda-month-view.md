---
id: FR-AGENDA-MONTH-VIEW
type: functional-requirement
title: "Show a month for load awareness"
status: active
derived-from:
  - "UC-AGENDA-VIEW-HOUSEHOLD-AGENDA"
  - "UC-AGENDA-NAVIGATE"
verification:
  - scenario-ref: SB-AGENDA-MONTH-SHOWS-A-DAY
uses-terms:
  - "TERM-AGENDA"
  - "TERM-AGENDA-SCOPE"
  - "TERM-AGENDA-MODE"
provenance:
  source: "docs/_legacy/00_product/surfaces/agenda.md (Month)"
  confidence: "medium"
  recovered-from: "documentation"
---

## Requirement

The product MUST show Month mode as a grid of weeks, with each day under its day of the week and today distinguished. Each day shows a count or a compact title of its entries, including eligible imported calendar entries and list items. Choosing a day MUST show its entries below the month and keep Month mode. Month is for navigation and awareness.

## Rationale

Gives high-level load awareness and fast date navigation (observed: agenda.md).
