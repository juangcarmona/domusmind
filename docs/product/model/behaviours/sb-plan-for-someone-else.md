---
id: SB-PLAN-FOR-SOMEONE-ELSE
type: structured-behaviour
title: "Juan creates a Plan for Gema"
status: draft
illustrates:
  - UC-TELEGRAM-REQUEST-HOUSEHOLD-ACTION
  - BR-CALENDAR-WHO-PLANS-FOR-WHOM
given:
  - Juan and Gema are adults of the household
  - The bot shows in the family group the meeting for Gema that Juan asked for
when: Juan presses Yes
then:
  - The Plan is in Gema's Agenda
  - The group, where she is, tells her
uses-terms:
  - TERM-PLAN
  - TERM-PLAN-PARTICIPANT
---

## Intent

Let adults organise things for each other.

## Boundaries

Gema does not have to accept it. She can change or cancel it.
