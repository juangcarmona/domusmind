---
id: SB-ISOLATED-DIAGNOSIS-UNKNOWN
type: structured-behaviour
title: "Lost connectivity does not establish termination"
status: active
illustrates:
  - UC-REQUEST-ISOLATED-NODE-DIAGNOSIS
  - BR-OPERATOR-ISOLATED-DIAGNOSIS
given:
  - "The engine started but the result or stop receipt is missing"
when: "Its execution lease expires"
then:
  - "The product reports the unconfirmed outcome as Unknown"
  - "It does not start another execution automatically"
---

## Intent

Lost connectivity does not establish termination.

## Boundaries

This profile grants no shared-repository writes, machine actions or household access.
