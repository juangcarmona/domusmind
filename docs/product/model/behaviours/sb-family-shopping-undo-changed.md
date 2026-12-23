---
id: SB-FAMILY-SHOPPING-UNDO-CHANGED
type: structured-behaviour
title: "Undo does not overwrite someone else"
status: draft
illustrates:
  - UC-TELEGRAM-REQUEST-HOUSEHOLD-ACTION
  - BR-FAMILY-ACTION-CONFIRMATION
given:
  - The bot added milk and nougat at Ana's request
  - Luis has marked the nougat as bought
when: Ana presses Undo
then:
  - The list stays as Luis left it
  - Ana is told that Luis changed the nougat
uses-terms:
  - TERM-CURRENT-LIST
  - TERM-LIST-ITEM
---

## Intent

Protect another person's change.

## Boundaries

Ana can still remove either product with a new request.
