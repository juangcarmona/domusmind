---
id: SB-FAMILY-SHOPPING-UNDO
type: structured-behaviour
title: "Undo reverses the whole request"
status: draft
illustrates:
  - UC-TELEGRAM-REQUEST-HOUSEHOLD-ACTION
  - BR-FAMILY-ACTION-CONFIRMATION
given:
  - The bot added milk and nougat at Ana's request
  - Nobody has changed them since
when: Ana presses Undo
then:
  - Neither product is on the list
  - The reply confirms it
uses-terms:
  - TERM-CURRENT-LIST
  - TERM-LIST-ITEM
---

## Intent

Make immediate changes safe to try.

## Boundaries

Products that were already on the list are not touched.
