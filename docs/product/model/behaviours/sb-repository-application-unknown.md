---
id: SB-REPOSITORY-APPLICATION-UNKNOWN
type: structured-behaviour
title: "An uncertain application is never retried automatically"
status: active
illustrates:
  - UC-APPLY-OPERATOR-ARTIFACT
  - BR-OPERATOR-ARTIFACT-APPLICATION
given:
  - "The fixed file effect may have happened but its durable receipt is unavailable"
when: "The node restarts or reconnects"
then:
  - "The outcome remains Unknown with available target observations"
  - "Matching desired bytes alone do not prove this application succeeded"
  - "No automatic retry or rollback occurs"
---

## Intent

An uncertain application is never retried automatically.

## Boundaries

The operation applies one exact reviewed file modification and grants no broader machine or household authority.
