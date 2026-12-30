---
id: FR-AGENDA-INSPECT-ENTRY
type: functional-requirement
title: "Inspect an entry in place"
status: active
derived-from:
  - "UC-AGENDA-INSPECT-ENTRY"
  - "BR-AGENDA-PROJECTION-READ-ONLY"
  - "BR-CALENDAR-EXTERNAL-ENTRIES-READ-ONLY"
verification:
  - scenario-ref: SB-AGENDA-ENTRY-OPENS-IN-PLACE
  - scenario-ref: SB-LISTS-OPEN-FROM-AGENDA
  - scenario-ref: SB-AGENDA-IMPORTED-ENTRY-SAYS-ITS-SOURCE
uses-terms:
  - "TERM-AGENDA"
  - "TERM-PLAN"
  - "TERM-LIST-ITEM"
  - "TERM-EXTERNAL-CALENDAR-ENTRY"
provenance:
  source: "docs/_legacy/00_product/surfaces/agenda.md (Interaction Grammar: Selection, Inspector / Bottom Sheet, Editing)"
  confidence: "medium"
  recovered-from: "documentation"
---

## Requirement

Selecting an entry MUST open its structured detail in place (side panel on desktop, bottom sheet on mobile) without navigating away, showing type or source, time range and type-specific facts permitted by the entry’s representation. A reduced-detail external entry MUST NOT disclose the restricted details described in BR-CALENDAR-SHARED-EXTERNAL-ENTRIES. The calendar owner MAY change the local sharing choice for an imported event without editing the provider event. A native entry (a plan, a task or a routine) MUST open ready to be edited by whoever may change it, without another step, and the Agenda MUST show the change when it is saved. Projected list items MUST offer only "Open in Lists"; imported entries MUST be read-only (observed: agenda.md).

## Rationale

Understanding an entry should not require opening an editor or leaving the Agenda (observed: agenda.md).
