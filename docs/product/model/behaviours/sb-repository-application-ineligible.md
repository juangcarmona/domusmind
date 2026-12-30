---
id: SB-REPOSITORY-APPLICATION-INELIGIBLE
type: structured-behaviour
title: "Only a stopped successful one-file preparation is eligible"
status: active
illustrates:
  - UC-APPLY-OPERATOR-ARTIFACT
  - BR-OPERATOR-ARTIFACT-APPLICATION
given:
  - "An artifact has multiple changes, additions, deletions, untracked files, failed tests or unproven completed preparation"
when: "Application is requested"
then:
  - "The first fixed application operation refuses it"
  - "The existing artifact remains privately reviewable"
---

## Intent

Only a stopped successful one-file preparation is eligible.

## Boundaries

The operation applies one exact reviewed file modification and grants no broader machine or household authority.
