---
id: SB-RECIPE-SHOWS-BEFORE-APPROVAL
type: structured-behaviour
title: "The operator sees what a recipe would remove before approving it"
status: active
illustrates:
  - UC-MAINTAIN-MACHINE-WITH-RECIPE
  - BR-MAINTENANCE-RECIPES
given:
  - "a machine has three finished work folders and one with changes that were not saved"
  - "its policy allows the clean-up recipe"
when: "The operator asks what the recipe would do there"
then:
  - "they see the three folders that it would remove"
  - "they see the folder that it keeps and the reason"
  - "nothing was removed"
uses-terms:
  - TERM-MAINTENANCE-RECIPE
---

## Intent

Trust starts with seeing the list.

## Boundaries

None.
