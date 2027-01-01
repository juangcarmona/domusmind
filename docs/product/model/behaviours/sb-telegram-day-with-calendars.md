---
id: SB-TELEGRAM-DAY-WITH-CALENDARS
type: structured-behaviour
title: "A day in the group is complete and keeps the details of the calendars"
status: active
illustrates:
  - UC-TELEGRAM-ASK
  - BR-AGENDA-ANSWER
  - BR-CALENDAR-SHARED-EXTERNAL-ENTRIES
given:
  - "a day has a plan, a task, a routine, a note and an item of a shared list"
  - "Morgan has an Outlook work meeting and a private Outlook event that day, and Riley has an Outlook interview"
  - "Morgan has a shared Google calendar with an event that day and personal-only calendars from both providers that stopped updating"
when: "Morgan asks in the group about the day of the household, and then about his own day"
then:
  - "the first answer has every eligible non-calendar entry and the Outlook and Google events only as busy time with the name of the person"
  - "the second answer has the work meeting with its title, the private event as busy time, and nothing about the interview"
  - "the own-day answer includes the eligible Google event when using the configured local model"
  - "if a shared Outlook or Google calendar has stopped updating, the answer says whose"
  - "neither answer reveals the personal-only entries or their failed refreshes"
uses-terms:
  - TERM-TELEGRAM-GROUP-ANSWER
  - TERM-EXTERNAL-CALENDAR-ENTRY
---

## Intent

The group can plan the day without reading the calendar of anybody.

## Boundaries

None.
