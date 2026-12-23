---
id: SB-TELEGRAM-RESUMES-AFTER-OUTAGE
type: structured-behaviour
title: "The bot answers again after a power cut"
status: draft
illustrates:
  - UC-TELEGRAM-ASK
  - BR-TELEGRAM-CLOSED-AUDIENCE
given:
  - The verified group had read consent before a six-hour power cut
  - The same people are in the group
when: Service returns and the audience checks succeed
then:
  - A member who mentions the bot receives an answer
  - No manager had to verify the group again
uses-terms:
  - TERM-TELEGRAM-FAMILY-GROUP
---

## Intent

Recover without repeating setup.

## Boundaries

No household data is disclosed before the checks succeed.
