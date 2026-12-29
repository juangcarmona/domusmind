---
id: TERM-HOUSEHOLD-TIMELINE
type: domain-term
title: "Household Timeline"
status: active
defined-in: "BC-CALENDAR"
synonyms:
  - "Family Timeline"
  - "Timeline"
uses-terms:
  - "TERM-AGENDA"
  - "TERM-PLAN"
  - "TERM-TASK"
  - "TERM-ROUTINE"
  - "TERM-LIST-ITEM"
  - "TERM-EXTERNAL-CALENDAR-ENTRY"
provenance:
  source: "docs/_legacy/04_contexts/calendar.md (Family Timeline read model); docs/_legacy/03_domain/ubiquitous-language.md (Timeline); owner clarification 28 December 2026 (shared external entries)"
  confidence: "high"
  recovered-from: "documentation"
---

## Definition

The household-scope chronological read model for a date window. It brings together plans, tasks due within the window, projected routine occurrences and temporal list items (items with a due date, reminder or repeat that produces an occurrence in the window), and eligible imported external calendar entries under BR-CALENDAR-SHARED-EXTERNAL-ENTRIES.

## Distinguish From

- **Member agenda**: the person-scoped projection, which focuses the same family picture on one person.
- **Legacy family timeline**: the older definition held plans only, ordered by time (observed: legacy calendar.md, Family Timeline). The current definition includes the other household sources and eligible imported entries.

## Usage

Feeds the Household scope of the Agenda. It is read-only and never creates or changes a plan, task, routine, list item or imported entry.
