---
id: SB-AGENDA-CONNECTED-ENTRY-HOUSEHOLD-TIME
type: structured-behaviour
title: "A connected calendar entry is shown at the time of the household"
status: active
illustrates:
  - UC-AGENDA-VIEW-HOUSEHOLD-AGENDA
  - BR-CALENDAR-SHARED-EXTERNAL-ENTRIES
given:
  - "the time zone of the household is Europe/Madrid"
  - "the Outlook calendar of Luis has a night flight that starts on Monday at 23:30 in universal time"
  - "it also has a holiday that lasts all of Monday"
when: "Ana opens the shared Agenda"
then:
  - "the flight is on Tuesday, at the hour of Madrid"
  - "the holiday is on Monday"
  - "Luis sees the same days and hours in his own Agenda and in the detail of each entry"
uses-terms:
  - TERM-AGENDA
  - TERM-EXTERNAL-CALENDAR-ENTRY
---

## Intent

Everyone in the family reads the same hour as on their own clock.

## Boundaries

An entry that lasts all day keeps the date of its calendar.
