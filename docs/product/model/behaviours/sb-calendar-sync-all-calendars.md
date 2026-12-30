---
id: SB-CALENDAR-SYNC-ALL-CALENDARS
type: structured-behaviour
title: "A person syncs all their calendars at once"
status: active
illustrates:
  - UC-CALENDAR-SYNC-EXTERNAL-CALENDAR
given:
  - "a person has three connections, and the authorization of one has expired"
when: "they sync all their calendars"
then:
  - "the other two bring their new entries"
  - "the product says that two of the three were accepted"
uses-terms:
  - TERM-EXTERNAL-CALENDAR-CONNECTION
  - TERM-EXTERNAL-CALENDAR-SYNC
---

## Intent

One action is enough, and one broken account does not spoil it.

## Boundaries

None.
