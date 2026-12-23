---
id: SB-CHILD-CANNOT-CANCEL-PARENTS-PLAN
type: structured-behaviour
title: "A child cannot cancel a Plan that a parent made"
status: draft
illustrates:
  - UC-TELEGRAM-REQUEST-HOUSEHOLD-ACTION
  - BR-CALENDAR-WHO-PLANS-FOR-WHOM
given:
  - Gema created a dentist appointment for Vera, who is a child
when: Vera asks the bot to cancel it
then:
  - The Plan does not change
  - The bot says that an adult can do it
uses-terms:
  - TERM-PLAN
---

## Intent

Keep the parents' decisions with the parents.

## Boundaries

Vera can cancel Plans that she created for herself.
