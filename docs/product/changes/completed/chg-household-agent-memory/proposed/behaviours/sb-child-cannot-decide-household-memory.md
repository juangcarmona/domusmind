---
id: SB-CHILD-CANNOT-DECIDE-HOUSEHOLD-MEMORY
type: structured-behaviour
title: "A child cannot accept or withdraw shared agent memory"
status: draft
illustrates:
  - BR-MEMORY-IS-NOT-AUTHORITY
given:
  - An agent proposes a result shared with one household
  - A child can read the proposal in that household
when: The child attempts to accept the current version and to withdraw the entry
then:
  - Both requests are refused
  - The same version remains a proposal and can still be read
uses-terms:
  - TERM-AGENT-MEMORY
---

## Intent

A child cannot accept or withdraw shared agent memory.

## Boundaries

This example covers agent working memory shared with a household. Remembered facts follow BR-REMEMBERED-FACTS.
