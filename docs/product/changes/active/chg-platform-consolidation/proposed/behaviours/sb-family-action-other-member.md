---
id: SB-FAMILY-ACTION-OTHER-MEMBER
type: structured-behaviour
title: "Another member cannot confirm the offer"
status: draft
illustrates:
  - UC-TELEGRAM-REQUEST-HOUSEHOLD-ACTION
  - BR-FAMILY-ACTION-CONFIRMATION
given:
  - An offer made to Ana is open
when: Luis presses Confirm on it
then:
  - The list does not change
  - Ana's offer stays open
uses-terms:
  - TERM-FAMILY-ACTION-OFFER
---

## Intent

Keep each decision with the person who asked.

## Boundaries

Luis can make the same request himself.
