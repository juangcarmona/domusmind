---
id: SB-ISOLATED-DIAGNOSIS-REVOKED
type: structured-behaviour
title: "Revocation prevents further use and late publication"
status: active
illustrates:
  - UC-REQUEST-ISOLATED-NODE-DIAGNOSIS
  - BR-OPERATOR-ISOLATED-DIAGNOSIS
given:
  - "An isolated diagnosis has a current execution"
when: "Its permission is revoked or its owner profile changes"
then:
  - "Subsequent model calls are refused"
  - "The running process is stopped or its termination remains explicitly unconfirmed"
  - "A late successful answer is not published"
---

## Intent

Revocation prevents further use and late publication.

## Boundaries

This profile grants no shared-repository writes, machine actions or household access.
