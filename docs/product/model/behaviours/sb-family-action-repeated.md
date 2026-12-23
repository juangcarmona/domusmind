---
id: SB-FAMILY-ACTION-REPEATED
type: structured-behaviour
title: "A repeated message changes the household once"
status: draft
illustrates:
  - UC-TELEGRAM-REQUEST-HOUSEHOLD-ACTION
  - BR-FAMILY-ACTION-CONFIRMATION
given:
  - Ana asked for milk and it was added
when: Telegram delivers her message a second time
then:
  - The milk is on the list once
  - No second change is recorded
uses-terms:
  - TERM-CURRENT-LIST
  - TERM-LIST-ITEM
---

## Intent

Protect the household from repeated deliveries.

## Boundaries

This does not promise that the receipt message is delivered exactly once.
