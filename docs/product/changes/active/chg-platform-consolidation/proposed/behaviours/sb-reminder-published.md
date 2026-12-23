---
id: SB-REMINDER-PUBLISHED
type: structured-behaviour
title: "A reminder reaches the family"
status: draft
illustrates:
  - UC-TELEGRAM-REMIND
  - BR-REMINDER-DELIVERY
given:
  - A Plan on Friday at 17:00 has a reminder two hours before
  - The family group is verified
when: Friday at 15:00 arrives
then:
  - The bot publishes one reminder in the family group with the Plan, its time and who takes part
uses-terms:
  - TERM-REMINDER
---

## Intent

Turn a stored reminder into one that somebody receives.

## Boundaries

Telegram accepting the message does not prove that anyone read it.
