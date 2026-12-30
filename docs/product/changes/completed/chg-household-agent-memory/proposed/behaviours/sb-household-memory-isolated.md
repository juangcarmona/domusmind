---
id: SB-HOUSEHOLD-MEMORY-ISOLATED
type: structured-behaviour
title: "An entry stays in its own household"
status: draft
illustrates:
  - BR-MEMORY-IS-NOT-AUTHORITY
given:
  - An agent records a result shared with household A
  - A member belongs to household B
when: The member lists memory, opens the result by ID and attempts to withdraw it
then:
  - The list omits the result
  - Opening and withdrawing the result both report it as not found
  - The result remains available to eligible readers in household A
uses-terms:
  - TERM-AGENT-MEMORY
---

## Intent

An entry stays in its own household.

## Boundaries

This example covers agent working memory shared with a household. Remembered facts follow BR-REMEMBERED-FACTS.
