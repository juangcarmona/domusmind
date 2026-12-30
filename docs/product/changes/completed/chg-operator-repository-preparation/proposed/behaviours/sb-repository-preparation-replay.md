---
id: SB-REPOSITORY-PREPARATION-REPLAY
type: structured-behaviour
title: "Preparation replay does not repeat the engine"
status: active
illustrates:
  - UC-PREPARE-OPERATOR-REPOSITORY
  - BR-OPERATOR-REPOSITORY-PREPARATION
given:
  - "One confirmed preparation has been reserved"
when: "Its confirmation or execution claim is delivered again"
then:
  - "The existing identity and outcome are returned or reconciled"
  - "No second engine starts"
---

## Intent

Preparation replay does not repeat the engine.

## Boundaries

Preparation confirmation grants no live application or household authority.
