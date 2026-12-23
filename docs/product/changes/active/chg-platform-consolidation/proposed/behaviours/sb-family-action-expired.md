---
id: SB-FAMILY-ACTION-EXPIRED
type: structured-behaviour
title: "A late confirmation changes nothing"
status: draft
illustrates:
  - UC-TELEGRAM-REQUEST-HOUSEHOLD-ACTION
  - BR-FAMILY-ACTION-CONFIRMATION
given:
  - An offer made to Ana has passed its time limit
when: Ana confirms it
then:
  - The list does not change
  - The bot explains that the offer expired and she can ask again
uses-terms:
  - TERM-FAMILY-ACTION-OFFER
---

## Intent

Avoid acting on a decision made in an old context.

## Boundaries

The length of the time limit is not fixed by this example.
