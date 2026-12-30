---
id: SB-ISOLATED-DIAGNOSIS-OTHER-OWNER
type: structured-behaviour
title: "Another account cannot use the private execution"
status: active
illustrates:
  - UC-REQUEST-ISOLATED-NODE-DIAGNOSIS
  - BR-OPERATOR-ISOLATED-DIAGNOSIS
given:
  - "The isolated profile belongs to another account"
when: "A household adult requests the profile or its result"
then:
  - "Access is refused without disclosing the conversation"
  - "No execution starts"
---

## Intent

Another account cannot use the private execution.

## Boundaries

This profile grants no shared-repository writes, machine actions or household access.
