---
id: SB-AGENDA-OUTLOOK-EXPIRED
type: structured-behaviour
title: "The Agenda says when Outlook has to be connected again"
status: active
illustrates:
  - UC-AGENDA-VIEW-MEMBER-AGENDA
  - UC-WEB-MANAGE-SETTINGS
given:
  - "the Outlook authorization of Luis has expired"
when: "Luis opens his own Agenda"
then:
  - "it says that his events are not updated until he connects again"
  - "it leads him to the calendars of My account"
  - "with a healthy connection it says nothing"
uses-terms:
  - TERM-AGENDA
  - TERM-EXTERNAL-CALENDAR-CONNECTION
---

## Intent

Nobody trusts an old picture without knowing it.

## Boundaries

None.
