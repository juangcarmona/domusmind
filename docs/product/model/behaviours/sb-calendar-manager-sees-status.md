---
id: SB-CALENDAR-MANAGER-SEES-STATUS
type: structured-behaviour
title: "A manager sees the state of a connection and nothing in it"
status: active
illustrates:
  - UC-CALENDAR-REVIEW-HOUSEHOLD-CONNECTION-STATUS
  - BR-CALENDAR-MEMBER-MANAGES-OWN-CONNECTIONS
given:
  - "the Outlook authorization of Luis has expired"
when: "a manager and a child ask for the state of the connections of the household"
then:
  - "the manager sees that the authorization of Luis has expired"
  - "the summary has no account address, calendar name or entry"
  - "the child is denied"
uses-terms:
  - TERM-EXTERNAL-CALENDAR-CONNECTION
  - TERM-MANAGER
---

## Intent

Somebody can tell Luis to connect again without looking into his calendar.

## Boundaries

None.
