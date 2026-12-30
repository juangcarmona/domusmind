---
id: SB-WEB-CHANGE-CONNECTION
type: structured-behaviour
title: "A person decides how far a connection reads and whether it refreshes by itself"
status: active
illustrates:
  - UC-CALENDAR-CONFIGURE-EXTERNAL-CALENDAR
given:
  - "a person has a connection that reads 90 days ahead and refreshes by itself"
when: "they choose 180 days, stop the automatic refresh and save"
then:
  - "the connection reads 180 days ahead"
  - "it no longer refreshes by itself"
uses-terms:
  - TERM-EXTERNAL-CALENDAR-CONNECTION
  - TERM-SYNC-HORIZON
---

## Intent

The person controls what DomusMind reads.

## Boundaries

None.
