---
id: SB-SURICATA-CANCELLED-WORK
type: structured-behaviour
title: Cancellation survives late completion
status: active
illustrates:
  - UC-ASK-OPERATOR-SURICATA
  - BR-OPERATOR-NODE-DIAGNOSIS
given:
  - "The operator cancelled a running Suricata request"
when: "The agent attempts to complete that request"
then:
  - "The completion is refused"
  - "The operator continues to see the request as cancelled"
---

## Intent

Cancellation survives late completion.

## Boundaries

This profile grants no machine changes or household access.
