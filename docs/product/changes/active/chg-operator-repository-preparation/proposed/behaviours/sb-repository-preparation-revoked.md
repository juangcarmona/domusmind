---
id: SB-REPOSITORY-PREPARATION-REVOKED
type: structured-behaviour
title: "Revoking preparation authority stops the execution"
status: active
illustrates:
  - UC-PREPARE-OPERATOR-REPOSITORY
  - BR-OPERATOR-REPOSITORY-PREPARATION
given:
  - "A confirmed preparation is running"
when: "The operator profile or node permission is revoked"
then:
  - "Further model calls and successful publication are refused"
  - "The runtime requests a stop and retains attributable recovery state"
---

## Intent

Revoking preparation authority stops the execution.

## Boundaries

Preparation confirmation grants no live application or household authority.
