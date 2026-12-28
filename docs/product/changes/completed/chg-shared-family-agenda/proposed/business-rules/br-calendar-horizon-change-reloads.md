---
id: BR-CALENDAR-HORIZON-CHANGE-RELOADS
type: business-rule
title: "Changing the horizon or selection reloads affected calendars"
status: active
uses-terms:
  - "TERM-SYNC-HORIZON"
  - "TERM-EXTERNAL-CALENDAR-FEED"
  - "TERM-EXTERNAL-CALENDAR-SYNC"
provenance:
  source: "openspec/specs/calendar/spec.md (External Calendar Configuration, External Calendar Synchronization); docs/_legacy/04_contexts/calendar.md (Horizon Rule, Recovery Rule); src/backend/DomusMind.Domain/Calendar/ExternalConnections/ExternalCalendarConnection.cs (Configure); src/backend/DomusMind.Domain/Calendar/ExternalConnections/ExternalCalendarFeed.cs"
  confidence: "high"
  recovered-from: "documentation"
---

## Rule

Changing the sync horizon discards the incremental sync state of affected calendars so the next sync performs a fresh load of the new window. The same fresh load happens when stored sync state is invalid or stale. A reload MUST retain the existing entries and the owner's sharing choices until the replacement data has been successfully reconciled; a failed reload MUST NOT erase them. The calendar remains read-only at the provider.

## Rationale

The horizon is part of the identity of the sync state; incremental changes computed for one window are meaningless for another (observed: legacy calendar.md).

## Examples

- Moving from 90 to 180 days forward reloads every selected calendar for the 180-day window (observed: calendar spec).

## Exceptions

None.
