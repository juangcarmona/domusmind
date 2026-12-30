---
id: SB-REPOSITORY-APPLICATION-REPLAY
type: structured-behaviour
title: "Duplicate delivery never repeats application"
status: active
illustrates:
  - UC-APPLY-OPERATOR-ARTIFACT
  - BR-OPERATOR-ARTIFACT-APPLICATION
given:
  - "One application identity has a durable intent"
when: "Confirmation, node delivery or recovery is repeated"
then:
  - "The same identity and available receipt are reconciled"
  - "No second write is attempted"
---

## Intent

Duplicate delivery never repeats application.

## Boundaries

The operation applies one exact reviewed file modification and grants no broader machine or household authority.
