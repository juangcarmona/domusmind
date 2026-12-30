---
id: SB-SURICATA-READONLY-REFUSES-CHANGE
type: structured-behaviour
title: Read-only Suricata cannot act
status: active
illustrates:
  - UC-ASK-OPERATOR-SURICATA
  - BR-OPERATOR-NODE-DIAGNOSIS
given:
  - "The operator is speaking to read-only Suricata"
when: "The operator asks it to restart a service"
then:
  - "No action is queued or run"
  - "The response explains that this profile can only read"
---

## Intent

Read-only Suricata cannot act.

## Boundaries

This profile grants no machine changes or household access.
