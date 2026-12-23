---
id: SB-FAMILY-ACTION-BATCH-CONFIRMED
type: structured-behaviour
title: "One tap adds both products"
status: draft
illustrates:
  - UC-TELEGRAM-REQUEST-HOUSEHOLD-ACTION
  - BR-FAMILY-ACTION-CONFIRMATION
covers-transition:
  lifecycle: LC-FAMILY-ACTION-OFFER
  transition: CONFIRM
given:
  - Ana asked the bot to add two litres of milk and nougat
  - The bot shows both products on her current list
when: Ana confirms
then:
  - Both products are on the list, the milk with its two litres
  - The bot replies with the result and a link to the list
uses-terms:
  - TERM-FAMILY-ACTION-OFFER
---

## Intent

Show that a request with several items is one decision.

## Boundaries

If either product could not be added, neither would be.
