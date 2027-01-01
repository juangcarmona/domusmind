---
id: SB-FAMILY-DEPARTURE-CANCELLED
type: structured-behaviour
title: Cancelling departure keeps access
status: active
illustrates:
  - UC-FAMILY-LEAVE-HOUSEHOLD
given:
  - Mira has confirmed the first two departure prompts.
when: Mira cancels the third confirmation.
then:
  - Mira keeps active access and all her information.
uses-terms:
  - TERM-MEMBER-ACCESS
---

## Intent

Require completion of all three confirmations before ending access.

## Boundaries

None.
