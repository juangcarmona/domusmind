---
id: SB-FAMILY-ACTION-OVERLAP
type: structured-behaviour
title: "A member may keep overlapping commitments"
status: draft
illustrates:
  - UC-TELEGRAM-REQUEST-HOUSEHOLD-ACTION
  - BR-FAMILY-ACTION-CONFIRMATION
covers-transition:
  lifecycle: LC-FAMILY-ACTION-OFFER
  transition: CONFIRM
given:
  - Marcos has a commitment from 19:30 to 21:00
  - The bot shows the rehearsal he asked for at 20:00, together with the overlap
when: Marcos confirms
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

The owner chose this on 23 December 2026. The current code refuses the Plan.
