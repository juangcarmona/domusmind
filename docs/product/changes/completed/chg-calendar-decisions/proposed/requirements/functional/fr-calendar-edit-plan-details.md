---
id: FR-CALENDAR-EDIT-PLAN-DETAILS
type: functional-requirement
title: "Edit a plan's title, description and colour"
status: active
derived-from:
  - "UC-CALENDAR-EDIT-PLAN-DETAILS"
  - "BR-CALENDAR-CANCELLED-PLAN-IS-CLOSED"
verification:
  - scenario-ref: "SB-CALENDAR-EDIT-PLAN-DETAILS"
  - scenario-ref: "SB-CALENDAR-EDIT-CANCELLED-PLAN"
  - scenario-ref: "SB-CALENDAR-CHILD-READS-OTHER-PLANS"
uses-terms:
  - "TERM-PLAN"
provenance:
  source: "docs/_legacy/04_contexts/calendar.md (Commands: RenameEvent); openspec/specs/calendar/spec.md (Note 3); src/backend/DomusMind.Domain/Calendar/CalendarEvent.cs (Edit, Repaint)"
  confidence: "medium"
  recovered-from: "documentation"
---

## Requirement

The product SHOULD let a household member change a scheduled plan's title, description and colour without changing its identity or schedule, and MUST reject such changes on a cancelled plan (observed: CalendarEvent.cs; legacy calendar.md). A change MUST keep every detail that the person did not change.

BR-CALENDAR-WHO-PLANS-FOR-WHOM limits what a child may change.

## Rationale

Plans are captured quickly and refined later (inferred).
