---
id: FR-AGENDA-MEMBER-DAY-TIMELINE
type: functional-requirement
title: "Show a person's day as a timeline"
status: active
derived-from:
  - "UC-AGENDA-VIEW-MEMBER-AGENDA"
verification:
  - scenario-ref: SB-AGENDA-PERSON-DAY-IS-A-TIMELINE
uses-terms:
  - "TERM-AGENDA"
  - "TERM-AGENDA-SCOPE"
  - "TERM-AGENDA-MODE"
  - "TERM-PLAN"
provenance:
  source: "docs/_legacy/00_product/surfaces/agenda.md (Member + Day = Timeline)"
  confidence: "medium"
  recovered-from: "documentation"
---

## Requirement

In Member scope and Day mode the product MUST show the whole day as an hour timeline when something has a time, with timed plans as blocks by start and duration. All-day plans, tasks, routines and list items without a time MUST appear above it. Eligible imported calendar entries MUST appear with their time or as all-day.

## Rationale

Makes one person's gaps, conflicts and load visible (observed: agenda.md).
