---
id: CON-CALENDAR-OUTLOOK-PULL-ONLY
type: constraint
title: External calendar import from Outlook and Google Calendar is pull-only
status: active
applies-to:
  - BC-CALENDAR
  - UC-CALENDAR-CONNECT-OUTLOOK
  - UC-CALENDAR-SYNC-EXTERNAL-CALENDAR
  - UC-CALENDAR-REFRESH-EXTERNAL-CALENDARS
uses-terms:
  - TERM-EXTERNAL-CALENDAR-CONNECTION
  - TERM-EXTERNAL-CALENDAR-SYNC
provenance:
  source: "openspec/specs/calendar/spec.md (Purpose, Note 6); docs/_legacy/04_contexts/calendar.md (External Calendar Integration Boundary); docs/_legacy/01_system/system-spec.md (External Calendar Ingestion Phase 1, Out of Scope for V1)"
  confidence: high
  recovered-from: documentation
---

## Constraint

External calendar import supports Microsoft Outlook and Google Calendar. DomusMind pulls selected calendars into Agenda as read-only entries. Provider-side changes arrive through refresh. Provider push notifications, two-way synchronization and write-back are outside this capability.

## Rationale

The member can see commitments together while their provider remains authoritative for imported events.

## Consequences

- The current refresh result determines how fresh each source is.
- Imported entries retain their source and do not become DomusMind plans.
- Calendar subscriptions remain a separate outbound read-only capability.
