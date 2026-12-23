---
id: SB-FAMILY-ACTION-OVERLAP
type: structured-behaviour
title: "A member may keep overlapping commitments"
status: draft
illustrates:
  - UC-TELEGRAM-REQUEST-HOUSEHOLD-ACTION
  - BR-FAMILY-ACTION-CONFIRMATION
given:
  - Marcos has a commitment from 19:30 to 21:00
  - He asks the bot to add a rehearsal at 20:00
when: The bot shows the Plan and the overlap, and he confirms
then:
  - The rehearsal is created at 20:00
  - His earlier commitment is unchanged
uses-terms:
  - TERM-FAMILY-ACTION-OFFER
  - TERM-PLAN
---

## Intent

Inform the decision without taking it away.

## Boundaries

The owner has not yet confirmed this outcome. The current code refuses the Plan.
