---
id: SB-WEB-SYNC-ALL-SHOWS-FAILURE
type: structured-behaviour
title: "Syncing all the calendars does not hide the one that fails"
status: active
illustrates:
  - UC-CALENDAR-SYNC-EXTERNAL-CALENDAR
given:
  - "a person has two connections, and the authorization of one has expired"
when: "they sync their calendars"
then:
  - "the product says that one of two was synced"
  - "the expired one still shows its state"
uses-terms:
  - TERM-EXTERNAL-CALENDAR-CONNECTION
---

## Intent

A good result does not cover a bad one.

## Boundaries

None.
