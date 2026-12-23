---
id: SB-FAMILY-SHOPPING-IMMEDIATE
type: structured-behaviour
title: "Two products are added at once"
status: draft
illustrates:
  - UC-TELEGRAM-REQUEST-HOUSEHOLD-ACTION
  - BR-FAMILY-ACTION-CONFIRMATION
given:
  - A manager has accepted the family action policy
  - Ana has a current shopping list
when: Ana asks the bot to add two litres of milk and nougat
then:
  - Both products are on the list, the milk with its two litres
  - The reply says what was added and offers Undo
  - She was not asked to confirm
uses-terms:
  - TERM-CURRENT-LIST
  - TERM-LIST-ITEM
---

## Intent

Keep a trivial, reversible change free of extra steps.

## Boundaries

If either product could not be added, neither would be.
