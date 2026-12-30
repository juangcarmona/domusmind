---
id: SB-REPOSITORY-APPLICATION-CHANGED
type: structured-behaviour
title: "Changed artifact or target state invalidates application"
status: active
illustrates:
  - UC-APPLY-OPERATOR-ARTIFACT
  - BR-OPERATOR-ARTIFACT-APPLICATION
given:
  - "An application preview binds an artifact, target, base and prior contents"
when: "Any bound artifact, target, base, file content, profile or policy changes before the effect"
then:
  - "The prior confirmation cannot change the target"
  - "A new concrete preview and confirmation are required"
---

## Intent

Changed artifact or target state invalidates application.

## Boundaries

The operation applies one exact reviewed file modification and grants no broader machine or household authority.
