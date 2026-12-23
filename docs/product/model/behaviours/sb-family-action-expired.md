---
id: SB-FAMILY-ACTION-EXPIRED
type: structured-behaviour
title: "A late confirmation changes nothing"
status: draft
illustrates:
  - UC-TELEGRAM-REQUEST-HOUSEHOLD-ACTION
  - BR-FAMILY-ACTION-CONFIRMATION
given:
  - An offer made to Marcos has passed its time limit
when: Marcos confirms it
then:
  - No Plan is created
  - The bot explains that the offer expired and he can ask again
uses-terms:
  - TERM-FAMILY-ACTION-OFFER
---

## Intent

Avoid acting on a decision made in an old context.

## Boundaries

The length of the time limit is not fixed by this example.
