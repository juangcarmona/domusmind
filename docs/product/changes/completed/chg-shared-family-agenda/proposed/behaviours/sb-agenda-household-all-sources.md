---
id: SB-AGENDA-HOUSEHOLD-ALL-SOURCES
type: structured-behaviour
title: "The household timeline combines family commitments and connected calendars"
status: active
illustrates:
  - "UC-AGENDA-VIEW-HOUSEHOLD-AGENDA"
  - "BR-AGENDA-PROJECTION-READ-ONLY"
given:
  - "a household has scheduled plans, pending tasks, active routines, list items with due dates and imported external entries"
when: "the household timeline is requested for a date"
then:
  - "the entries for that date appear together, including imported external entries"
uses-terms:
  - "TERM-AGENDA"
  - "TERM-HOUSEHOLD-TIMELINE"
  - "TERM-PLAN"
  - "TERM-TASK"
  - "TERM-ROUTINE"
  - "TERM-LIST-ITEM"
provenance:
  source: "openspec/specs/calendar/spec.md (Household Timeline Projection: Household timeline includes events, tasks, routines, and list items); owner clarification 28 December 2026 (shared external entries)"
  confidence: "high"
  recovered-from: "documentation"
---

## Intent

Establishes that the household picture combines family planning with connected calendar entries.

## Boundaries

None.
