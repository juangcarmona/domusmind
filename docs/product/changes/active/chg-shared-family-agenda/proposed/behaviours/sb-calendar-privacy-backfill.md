---
id: SB-CALENDAR-PRIVACY-BACKFILL
type: structured-behaviour
title: A recently synced calendar can recover missing privacy metadata
status: active
illustrates:
  - UC-CALENDAR-REFRESH-EXTERNAL-CALENDARS
  - BR-CALENDAR-PRIVACY-METADATA-BACKFILL
given:
  - a selected calendar was synchronized recently
  - an eligible stored event has unknown provider privacy metadata
  - scheduled refresh is enabled for the connection
when: the scheduler evaluates the connection at its configured interval
then:
  - a bounded privacy-metadata recovery load is eligible even though ordinary sync is fresh
  - existing events and sharing choices are retained until successful reconciliation
  - provider data is not changed
uses-terms:
  - TERM-EXTERNAL-CALENDAR-FEED
  - TERM-EXTERNAL-CALENDAR-ENTRY
  - TERM-EXTERNAL-CALENDAR-SYNC
---

## Intent

Recover privacy information for unchanged imported events without clearing the family Agenda.

## Boundaries

The display of events whose provider privacy remains unknown is a separate open product decision. Retries follow the configured refresh interval.
