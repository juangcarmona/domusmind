---
id: SB-FAMILY-ACTION-REPEATED
type: structured-behaviour
title: "A repeated confirmation returns the same result"
status: draft
illustrates:
  - UC-TELEGRAM-REQUEST-HOUSEHOLD-ACTION
  - BR-FAMILY-ACTION-CONFIRMATION
given:
  - Ana confirmed an offer and the products were added
when: Telegram delivers her confirmation a second time
then:
  - The list still contains the products once
  - No second change is recorded
uses-terms:
  - TERM-FAMILY-ACTION-OFFER
---

## Intent

Protect the household from repeated deliveries.

## Boundaries

This does not promise that the receipt message is delivered exactly once.
