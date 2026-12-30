---
id: SB-REPOSITORY-PREPARATION-CAPACITY
type: structured-behaviour
title: "Retention exhaustion does not discard uncertain work"
status: active
illustrates:
  - UC-PREPARE-OPERATOR-REPOSITORY
  - BR-OPERATOR-REPOSITORY-PREPARATION
given:
  - "Retained unreviewed or uncertain preparation state consumes the configured capacity"
when: "The operator requests another preparation"
then:
  - "The new preparation is refused"
  - "Existing uncertain work is preserved"
---

## Intent

Retention exhaustion does not discard uncertain work.

## Boundaries

Preparation confirmation grants no live application or household authority.
