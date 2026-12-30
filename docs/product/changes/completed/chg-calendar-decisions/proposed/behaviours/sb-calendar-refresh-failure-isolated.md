---
id: SB-CALENDAR-REFRESH-FAILURE-ISOLATED
type: structured-behaviour
title: "A connection that fails does not stop the others"
status: active
illustrates:
  - UC-CALENDAR-REFRESH-EXTERNAL-CALENDARS
  - BR-CALENDAR-REFRESH-FAILURES-ISOLATED
given:
  - "two connections are due for a refresh"
  - "the authorization of the first one has expired"
when: "the Calendar Sync Scheduler refreshes them"
then:
  - "the second one brings its new entries"
  - "the first one reports that its authorization expired"
uses-terms:
  - TERM-EXTERNAL-CALENDAR-CONNECTION
  - TERM-EXTERNAL-CALENDAR-SYNC
---

## Intent

One person's expired account does not leave the household with an old picture.

## Boundaries

None.
