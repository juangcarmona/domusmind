---
id: UC-CALENDAR-CONFIGURE-EXTERNAL-CALENDAR
type: use-case
title: "Choose calendars, sharing detail and horizon for a connection"
status: active
primary-actor: "ACT-HOUSEHOLD-MEMBER"
supporting-actors: []
bounded-context: "BC-CALENDAR"
governed-by:
  - "BR-CALENDAR-SHARED-EXTERNAL-ENTRIES"
  - "BR-CALENDAR-SUPPORTED-SYNC-HORIZONS"
  - "BR-CALENDAR-HORIZON-CHANGE-RELOADS"
  - "BR-CALENDAR-ONLY-SELECTED-FEEDS-IMPORT"
  - "BR-CALENDAR-DEFAULT-REFRESH-HOURLY"
  - "BR-CALENDAR-EXTERNAL-ENTRIES-NEVER-BECOME-PLANS"
  - "BR-CALENDAR-MEMBER-MANAGES-OWN-CONNECTIONS"
  - "BR-CALENDAR-NO-CONCURRENT-SYNC"
uses-terms:
  - "TERM-EXTERNAL-CALENDAR-CONNECTION"
  - "TERM-EXTERNAL-CALENDAR-FEED"
  - "TERM-SYNC-HORIZON"
provenance:
  source: "openspec/specs/calendar/spec.md (External Calendar Configuration); docs/_legacy/04_contexts/calendar.md (ExternalCalendarFeed, Horizon Rule); docs/_legacy/06_interfaces/external-calendar-api.md (Configure connection); src/backend/DomusMind.Domain/Calendar/ExternalConnections/ExternalCalendarConnection.cs (Configure); src/backend/DomusMind.Domain/Calendar/ExternalConnections/ExternalCalendarFeed.cs; interview: product owner decision Q-0047 (E-0158)"
  confidence: "high"
  recovered-from: "documentation"
---

## Goal

Decide which provider calendars feed the family Agenda, their default sharing detail and how far ahead to import.

## Trigger

The person edits a connection in their settings.

## Preconditions

- The person owns an active external calendar connection (observed: calendar spec).

## Main Flow

1. The person selects one or more provider calendars and a forward horizon of 30, 90, 180 or 365 days.
2. The calendar owner chooses the default sharing detail for each calendar. For Google calendars, the owner also chooses whether the household may view the calendar.
3. DomusMind saves the selection, audience where applicable, sharing defaults and horizon. An audience change applies on the next authorized Agenda read.
4. Where the horizon changed or calendars were added, DomusMind discards their sync state so the next sync reloads them (observed: calendar spec).

## Alternative Flows

- 1a. The person deselects a calendar: its entries stop appearing and its sync state is cleared (observed: calendar spec).
- 1b. The calendar owner can override the default for an individual event from the Agenda. The provider event remains unchanged.
- 1c. The person turns scheduled refresh on or off for this connection, or changes this connection's interval (observed: external-calendar-api.md; decided: Q-0047).

## Failure Conditions

- Unsupported horizon value: rejected (observed: calendar spec).
- Invalid refresh interval: rejected (observed: external-calendar-api.md). Undecided (Q-0047): the allowed values are decided later.
- A sync is in progress: the change is rejected (observed: external-calendar-api.md, 409).

## Postconditions

- The connection reflects the new selection, sharing defaults and horizon; no plan or provider event was changed.
