---
id: SB-REPOSITORY-APPLICATION-REVOKED
type: structured-behaviour
title: "Revoked application authority prevents new effects and late success"
status: active
illustrates:
  - UC-APPLY-OPERATOR-ARTIFACT
  - BR-OPERATOR-ARTIFACT-APPLICATION
given:
  - "A confirmed application has not yet been published successfully"
when: "The operator, node or profile permission is revoked"
then:
  - "Further effects are blocked"
  - "Any effect already in flight is retained as attributable evidence or Unknown without late success"
---

## Intent

Revoked application authority prevents new effects and late success.

## Boundaries

The operation applies one exact reviewed file modification and grants no broader machine or household authority.
