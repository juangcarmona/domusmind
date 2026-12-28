---
id: SB-FAMILY-ACTION-OTHER-MEMBER
type: structured-behaviour
title: "Another member cannot confirm the offer"
status: draft
illustrates:
  - UC-TELEGRAM-REQUEST-HOUSEHOLD-ACTION
  - BR-FAMILY-ACTION-CONFIRMATION
given:
  - The bot shows a Plan that Marcos asked for
when: Ana presses Confirm on it
then:
  - No Plan is created
  - Marcos's offer stays open
uses-terms:
  - TERM-FAMILY-ACTION-OFFER
---

## Intent

Keep each decision with the person who asked.

## Boundaries

The same applies to Cancel and Undo.
