---
id: FR-AGENDA-EXTERNAL-ENTRY-PRESENTATION
type: functional-requirement
title: "Present imported entries as read-only and labelled"
status: active
derived-from:
  - "UC-AGENDA-VIEW-MEMBER-AGENDA"
  - "UC-AGENDA-INSPECT-ENTRY"
  - "BR-CALENDAR-EXTERNAL-ENTRIES-READ-ONLY"
  - "BR-CALENDAR-EXTERNAL-ENTRY-VISIBILITY"
  - "BR-CALENDAR-SHARED-EXTERNAL-ENTRIES"
verification:
  - scenario-ref: "SB-AGENDA-REDUCED-WORK-ENTRY"
  - scenario-ref: "SB-AGENDA-OUTLOOK-PRIVATE-BUSY"
  - scenario: "Ana's full-detail Outlook stand-up shows a subtle \"Outlook\" cue; selecting it opens read-only detail offering \"Open in Outlook\" (observed: agenda.md, External calendar entry rules)."
  - scenario: "An Outlook entry stored for next month does not appear in today's Day view (observed: agenda.md, entries outside the window are omitted)."
uses-terms:
  - "TERM-EXTERNAL-CALENDAR-ENTRY"
  - "TERM-AGENDA"
provenance:
  source: "docs/_legacy/00_product/surfaces/agenda.md (External calendar entry rules); docs/_legacy/06_interfaces/external-calendar-api.md (View Agenda in member scope); owner clarification 28 December 2026 (shared external entries)"
  confidence: "medium"
  recovered-from: "documentation"
---

## Requirement

Imported external entries MUST open read-only detail; full-detail entries MUST carry a subtle source cue such as "Outlook". They MAY offer "Open in Outlook" only when full details are permitted, MUST never become editable plans, and MUST be omitted when outside the displayed window even if stored (observed: agenda.md). The product MUST support a reduced-detail representation such as “Work”; each member chooses the default per calendar and may override it for an individual event. An Outlook event marked private MUST be represented as “Busy” and its time.

## Rationale

Keeps a clear line between what the household controls and what comes from outside (inferred).
