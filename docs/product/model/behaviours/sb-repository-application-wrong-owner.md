---
id: SB-REPOSITORY-APPLICATION-WRONG-OWNER
type: structured-behaviour
title: "Another owner or family agent cannot apply the private artifact"
status: active
illustrates:
  - UC-APPLY-OPERATOR-ARTIFACT
  - BR-OPERATOR-ARTIFACT-APPLICATION
given:
  - "An artifact belongs to the configured operator"
when: "Another account or family work attempts to inspect or apply it"
then:
  - "The private application data and operation are refused"
  - "Machine authority does not create household authority"
---

## Intent

Another owner or family agent cannot apply the private artifact.

## Boundaries

The operation applies one exact reviewed file modification and grants no broader machine or household authority.
