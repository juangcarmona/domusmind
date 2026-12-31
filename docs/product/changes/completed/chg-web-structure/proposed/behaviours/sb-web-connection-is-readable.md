---
id: SB-WEB-CONNECTION-IS-READABLE
type: structured-behaviour
title: "A connection says what it reads and how it is"
status: active
illustrates:
  - UC-CALENDAR-VIEW-EXTERNAL-CALENDAR-CONNECTIONS
given:
  - "a person has a healthy connection and another whose authorization expired"
when: "they open the calendars of My account"
then:
  - "each one shows the provider, the account, how many calendars it includes, how many days ahead it reads, its last sync and its state"
  - "the expired one says what happened"
uses-terms:
  - TERM-EXTERNAL-CALENDAR-CONNECTION
  - TERM-SYNC-HORIZON
---

## Intent

A person knows whether they can trust what they see.

## Boundaries

None.
