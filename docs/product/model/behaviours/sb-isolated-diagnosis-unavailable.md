---
id: SB-ISOLATED-DIAGNOSIS-UNAVAILABLE
type: structured-behaviour
title: "An incompatible engine stays unavailable"
status: active
illustrates:
  - UC-REQUEST-ISOLATED-NODE-DIAGNOSIS
  - BR-OPERATOR-ISOLATED-DIAGNOSIS
given:
  - "The requested profile has no qualified engine version or isolation"
when: "The operator requests diagnosis"
then:
  - "The refusal identifies the unavailable profile"
  - "No provider, login or engine is silently substituted"
---

## Intent

An incompatible engine stays unavailable.

## Boundaries

This profile grants no shared-repository writes, machine actions or household access.
