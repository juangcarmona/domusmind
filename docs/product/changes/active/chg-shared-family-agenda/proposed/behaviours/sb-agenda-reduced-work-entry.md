---
id: SB-AGENDA-REDUCED-WORK-ENTRY
type: structured-behaviour
title: An appointment can be shown as Work without its title
status: active
illustrates:
  - UC-AGENDA-VIEW-HOUSEHOLD-AGENDA
  - BR-CALENDAR-SHARED-EXTERNAL-ENTRIES
given:
  - a connected-calendar appointment is designated for reduced-detail display
when: a household member views that appointment in the shared Agenda
then:
  - the appointment is shown as Work
  - its original title, location, participants, notes and provider link are not disclosed in that representation
uses-terms:
  - TERM-AGENDA
  - TERM-EXTERNAL-CALENDAR-ENTRY
---

## Intent

The family can see that the time is occupied without receiving the original appointment title.

## Boundaries

Who chooses reduced detail, how it is selected, other fields and the audiences affected remain open product decisions.
