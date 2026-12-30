---
id: SB-ISOLATED-DIAGNOSIS-CANCELLATION
type: structured-behaviour
title: "Cancellation is confirmed after the process stops"
status: active
illustrates:
  - UC-REQUEST-ISOLATED-NODE-DIAGNOSIS
  - BR-OPERATOR-ISOLATED-DIAGNOSIS
given:
  - "An isolated diagnosis is running"
when: "The operator cancels the request"
then:
  - "The product requests process termination"
  - "Cancellation is confirmed only after termination is observed"
  - "No late successful answer is published"
---

## Intent

Cancellation is confirmed after the process stops.

## Boundaries

This profile grants no shared-repository writes, machine actions or household access.
