---
id: FR-AGENDA-LINKABLE-STATE
type: functional-requirement
title: "Link directly to an Agenda scope, mode and date"
status: active
derived-from:
  - "UC-AGENDA-NAVIGATE"
verification:
  - scenario-ref: SB-AGENDA-SCOPE-KEEPS-MODE-AND-DATE
  - scenario-ref: SB-AGENDA-OPENS-ON-TODAY
uses-terms:
  - "TERM-AGENDA"
  - "TERM-AGENDA-SCOPE"
  - "TERM-AGENDA-MODE"
provenance:
  source: "docs/_legacy/00_product/surfaces/agenda.md (Entry Points, Click Semantics)"
  confidence: "medium"
  recovered-from: "documentation"
---

## Requirement

The product MUST let other surfaces and links open the Agenda directly at a given scope (household or a person), mode and date (observed: agenda.md). An address that does not exist MUST open the Agenda of today.

## Rationale

People reach the Agenda from many places (dates, people, areas) and should land in the right context (observed: agenda.md).
