---
id: SB-AGENDA-EXTERNAL-SHOWN-AS-BUSY
type: structured-behaviour
title: "Other people see a personal calendar entry only as busy time"
status: draft
illustrates:
  - BR-CALENDAR-EXTERNAL-ENTRIES-OWNER-SCOPE-ONLY
given:
  - Juan has two connected Outlook calendars, each with one meeting today
  - Juan and Gema are linked members in the family group
when: Gema asks the bot in the family group what is on today
then:
  - The answer says that Juan is busy at the times of both meetings
  - It does not show their title, place, participants or link
  - Juan, asking in the same group what he has today, gets both meetings with their titles
  - Juan, asking in the same group what is on for the whole family, gets his own meetings only as busy time
uses-terms:
  - TERM-EXTERNAL-CALENDAR-ENTRY
---

## Intent

The family knows when it can count on Juan without reading his work calendar.

## Boundaries

When Juan asks about himself in the group, everyone there sees his answer. That is his choice.
