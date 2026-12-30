---
id: FR-AGENDA-SCOPE-AND-MODE-SWITCHING
type: functional-requirement
title: "Switch Agenda scope, mode and date"
status: active
derived-from:
  - "UC-AGENDA-NAVIGATE"
  - "BR-AGENDA-SCOPE-SWITCH-KEEPS-CONTEXT"
  - "BR-AGENDA-WEEK-STARTS-ON-HOUSEHOLD-FIRST-DAY"
verification:
  - scenario-ref: SB-AGENDA-SCOPE-KEEPS-MODE-AND-DATE
  - scenario-ref: SB-AGENDA-MONTH-SHOWS-A-DAY
  - scenario-ref: SB-AGENDA-PHONE-SAME-PRODUCT
uses-terms:
  - "TERM-AGENDA"
  - "TERM-AGENDA-SCOPE"
  - "TERM-AGENDA-MODE"
provenance:
  source: "docs/_legacy/00_product/surfaces/agenda.md (Header, Default Entry State, Month, Mobile Behavior, Anti-Patterns)"
  confidence: "medium"
  recovered-from: "documentation"
---

## Requirement

The product MUST offer, always reachable without scrolling, a scope selector (Household or any person), a Day/Week/Month mode toggle, previous/today/next navigation and a label for the current day, date or range. Switching scope MUST keep mode and date; switching mode MUST keep scope; the week MUST start on the household's configured first day of week (observed: agenda.md).

## Rationale

One surface replaces the former Today, Planning and Member Agenda surfaces, so movement within it must be cheap (observed: agenda.md, What This Surface Replaces).
