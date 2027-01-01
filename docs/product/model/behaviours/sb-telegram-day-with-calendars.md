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
  - "Juan has an Outlook work meeting and a private Outlook event that day, and Marta has an Outlook interview"
  - "Juan has connected a Google calendar that contains an event that day"
when: "Juan asks in the group about the day of the household, and then about his own day"
then:
  - "the first answer has every eligible non-calendar entry and the three Outlook events only as busy time with the name of the person"
  - "the second answer has the work meeting with its title, the private event as busy time, and nothing about the interview"
  - "neither answer contains the Google event or the Google calendar's refresh status"
  - "if an Outlook calendar has stopped updating, the answer says whose"
uses-terms:
  - TERM-TELEGRAM-GROUP-ANSWER
  - TERM-EXTERNAL-CALENDAR-ENTRY
---

## Intent

The group can plan the day without reading the calendar of anybody.

## Boundaries

None.
