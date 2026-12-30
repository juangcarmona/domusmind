---
id: SB-REPOSITORY-APPLICATION-UNCONFIRMED
type: structured-behaviour
title: "Preparation and general requests never apply an artifact"
status: active
illustrates:
  - UC-APPLY-OPERATOR-ARTIFACT
  - BR-OPERATOR-ARTIFACT-APPLICATION
given:
  - "A preparation has completed but no separate application is confirmed"
when: "The review is opened or a general request is made"
then:
  - "No application is queued and no target file changes"
---

## Intent

Preparation and general requests never apply an artifact.

## Boundaries

The operation applies one exact reviewed file modification and grants no broader machine or household authority.
