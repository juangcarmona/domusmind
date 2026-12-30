---
id: FR-AGENDA-CREATE-IN-CONTEXT
type: functional-requirement
title: "Create items from the Agenda with context prefilled"
status: active
derived-from:
  - "UC-AGENDA-CREATE-FROM-AGENDA"
verification:
  - scenario-ref: SB-AGENDA-ADD-IN-CONTEXT
  - scenario-ref: SB-AGENDA-ADD-FROM-WEEK
uses-terms:
  - "TERM-AGENDA"
  - "TERM-AGENDA-SCOPE"
  - "TERM-AGENDA-MODE"
provenance:
  source: "docs/_legacy/00_product/surfaces/agenda.md (Interaction Grammar: Create, Creating, Creating From Canvas, Mobile Behavior)"
  confidence: "medium"
  recovered-from: "documentation"
---

## Requirement

The product MUST offer an Add action in the Agenda that opens a creation chooser with the current scope and date. A free hour in the timeline of a person MUST open it with that person, that day and that time. The free space of a day in the week of the household MUST open it with that day and that person, or with the household. The person MUST be able to change all of them. Creation MUST NOT navigate to a separate page.

## Rationale

Capturing in context is cheaper than remembering (inferred from the product mission).
