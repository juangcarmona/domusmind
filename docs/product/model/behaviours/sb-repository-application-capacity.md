---
id: SB-REPOSITORY-APPLICATION-CAPACITY
type: structured-behaviour
title: "Application exhaustion preserves recovery evidence"
status: active
illustrates:
  - UC-APPLY-OPERATOR-ARTIFACT
  - BR-OPERATOR-ARTIFACT-APPLICATION
given:
  - "The local application history or storage admission is full"
when: "A new application is requested"
then:
  - "The new application is refused"
  - "Uncertain or unreviewed evidence is retained"
---

## Intent

Application exhaustion preserves recovery evidence.

## Boundaries

The operation applies one exact reviewed file modification and grants no broader machine or household authority.
