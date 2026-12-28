---
id: SB-AGENDA-OUTLOOK-PRIVATE-BUSY
type: structured-behaviour
title: An Outlook private event appears as Busy
status: active
illustrates:
  - UC-AGENDA-VIEW-HOUSEHOLD-AGENDA
  - BR-CALENDAR-SHARED-EXTERNAL-ENTRIES
given:
  - an eligible Outlook event is marked private by the provider
when: a household member views that event in the shared Agenda
then:
  - the event is shown as Busy with its time
  - its original title, location, participants, notes and provider link are not disclosed in that representation
uses-terms:
  - TERM-AGENDA
  - TERM-EXTERNAL-CALENDAR-ENTRY
---

## Intent

The family can coordinate around the occupied time without receiving the provider's private details.

## Boundaries

The treatment of already imported events whose provider privacy has not yet been established must be resolved before rollout. The choice must preserve existing calendar data and avoid disclosing restricted details.
