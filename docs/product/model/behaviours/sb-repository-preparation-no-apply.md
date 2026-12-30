---
id: SB-REPOSITORY-PREPARATION-NO-APPLY
type: structured-behaviour
title: "Preparation confirmation cannot authorize live application"
status: active
illustrates:
  - UC-PREPARE-OPERATOR-REPOSITORY
  - BR-OPERATOR-REPOSITORY-PREPARATION
given:
  - "A confirmed preparation produced an immutable artifact"
when: "An agent attempts to apply it without a separate exact confirmation"
then:
  - "The target is unchanged"
  - "The product requires the owning application confirmation and local target checks"
---

## Intent

Preparation confirmation cannot authorize live application.

## Boundaries

Preparation confirmation grants no live application or household authority.
