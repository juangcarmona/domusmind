---
id: SB-CALENDAR-NEW-ENTRIES-KEEP-ARRIVING
type: structured-behaviour
title: "New entries keep arriving as the days pass"
status: active
illustrates:
  - UC-CALENDAR-REFRESH-EXTERNAL-CALENDARS
  - UC-CALENDAR-SYNC-EXTERNAL-CALENDAR
given:
  - "a connection with a horizon of 90 days was loaded ten days ago"
  - "somebody adds an event 85 days from now in Outlook"
when: "the connection syncs"
then:
  - "the event appears in the Agenda"
  - "the entries that were already there stay"
uses-terms:
  - TERM-EXTERNAL-CALENDAR-CONNECTION
  - TERM-EXTERNAL-CALENDAR-SYNC
  - TERM-SYNC-HORIZON
---

## Intent

The horizon moves with the days, so the Agenda never runs out of future.

## Boundaries

None.
