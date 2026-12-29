---
id: SB-MEALS-SHOPPING-LIST-ADDS-QUANTITIES
type: structured-behaviour
title: "A shopping list adds the quantities of the same ingredient"
status: active
illustrates:
  - UC-MEALS-DERIVE-SHOPPING-LIST
  - BR-MEALS-SHOPPING-LIST-CONSOLIDATION
given:
  - "a plan uses twice a recipe with 500 g of flour, and once a recipe with 250 g of flour"
when: "a person requests a shopping list"
then:
  - "the list has one flour item with 1250 g"
uses-terms:
  - TERM-SHOPPING-LIST-DERIVATION
  - TERM-INGREDIENT
  - TERM-LIST-ITEM
---

## Intent

The list says how much to buy for the whole week.

## Boundaries

None.
