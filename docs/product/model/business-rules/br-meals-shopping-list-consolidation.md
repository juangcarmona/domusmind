---
id: "BR-MEALS-SHOPPING-LIST-CONSOLIDATION"
type: "business-rule"
title: "Derived shopping lists consolidate ingredients by name and unit"
status: "active"
uses-terms:
  - "TERM-SHOPPING-LIST-DERIVATION"
  - "TERM-INGREDIENT"
  - "TERM-LIST-ITEM"
provenance:
  source: "openspec/specs/meal-planning/spec.md (Shopping List Derivation, Notes: Partial specification); docs/_legacy/04_contexts/meal-planning.md (Integration with Lists)"
  confidence: "medium"
  recovered-from: "documentation"
---

## Rule

Derivation gathers the ingredients of every recipe slot in the plan; ingredients with the same name (case-insensitive) and the same unit become one list item, and ingredients with different units stay separate items (observed: openspec/specs/meal-planning/spec.md, Shopping List Derivation).

The quantities of one list item are added. A recipe counts once for each slot that uses it, so a recipe planned twice needs twice its ingredients. An ingredient without a quantity adds none (decided by the owner on 2026-12-29).

## Rationale

One item per thing to buy keeps the shopping list short (inferred).

## Examples

"Flour 500 g" in two recipes becomes one "flour" item; "500 g flour" and "2 cups flour" remain two items (observed: openspec/specs/meal-planning/spec.md, Notes).

Bread needs 500 g of flour. A week with bread on Monday and on Friday needs 1000 g.

## Exceptions

None.
