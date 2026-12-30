---
id: FR-AGENDA-WEEK-VIEW
type: functional-requirement
title: "Show a seven-day coordination week"
status: active
derived-from:
  - "UC-AGENDA-VIEW-HOUSEHOLD-AGENDA"
  - "UC-AGENDA-VIEW-MEMBER-AGENDA"
  - "BR-AGENDA-WEEK-STARTS-ON-HOUSEHOLD-FIRST-DAY"
verification:
  - scenario-ref: SB-AGENDA-ENTRIES-IN-ORDER
  - scenario-ref: SB-AGENDA-ADD-FROM-WEEK
  - scenario-ref: SB-AGENDA-PHONE-SAME-PRODUCT
uses-terms:
  - "TERM-AGENDA"
  - "TERM-AGENDA-SCOPE"
  - "TERM-AGENDA-MODE"
provenance:
  source: "docs/_legacy/00_product/surfaces/agenda.md (Week)"
  confidence: "medium"
  recovered-from: "documentation"
---

## Requirement

The product MUST show Week mode as seven days that start on the household's first day of week. In Household scope on a desktop it is a table with a row for the household, a row for each person and a column for each day, with the entries of each cell in priority order. In Member scope, and on a phone, it is a strip of the seven days with the entries of the chosen day below. Choosing a day of the strip MUST keep Week mode. The load of each day MUST be visible at a glance. Eligible imported calendar entries MUST appear with the other entries.

## Rationale

Week is the default coordination view when a day is not enough (observed: agenda.md).
