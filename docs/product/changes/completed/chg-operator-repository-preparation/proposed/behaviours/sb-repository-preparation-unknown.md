---
id: SB-REPOSITORY-PREPARATION-UNKNOWN
type: structured-behaviour
title: "Lost preparation receipts retain uncertainty"
status: active
illustrates:
  - UC-PREPARE-OPERATOR-REPOSITORY
  - BR-OPERATOR-REPOSITORY-PREPARATION
given:
  - "A preparation started and its completion or termination is unproven"
when: "Connectivity is lost"
then:
  - "The outcome remains Unknown until reconciled"
  - "Available changes are retained without automatic rerun or apply"
  - "Changes destroyed before capture are reported unavailable"
---

## Intent

Lost preparation receipts retain uncertainty.

## Boundaries

Preparation confirmation grants no live application or household authority.
