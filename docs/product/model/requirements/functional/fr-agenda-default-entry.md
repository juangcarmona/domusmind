---
id: FR-AGENDA-DEFAULT-ENTRY
type: functional-requirement
title: "Open the Agenda on today's household day"
status: active
derived-from:
  - "UC-AGENDA-VIEW-HOUSEHOLD-AGENDA"
  - "BR-AGENDA-DEFAULT-ENTRY-STATE"
verification:
  - scenario-ref: SB-AGENDA-OPENS-ON-TODAY
uses-terms:
  - "TERM-AGENDA"
  - "TERM-AGENDA-SCOPE"
  - "TERM-AGENDA-MODE"
provenance:
  source: "docs/_legacy/00_product/surfaces/agenda.md (Default Entry State, Legacy Route Redirects)"
  confidence: "medium"
  recovered-from: "documentation"
---

## Requirement

The product MUST open the Agenda in Household scope, Day mode, on today's date unless a link specifies another state, and MUST NOT default to Month (observed: agenda.md).

## Rationale

The first screen answers "what matters today?" (observed: agenda.md).
