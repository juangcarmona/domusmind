---
id: SB-READONLY-SURICATA-NO-EXECUTION
type: structured-behaviour
title: "A reading-only claim cannot acquire execution authority"
status: active
illustrates:
  - UC-REQUEST-ISOLATED-NODE-DIAGNOSIS
  - BR-OPERATOR-ISOLATED-DIAGNOSIS
given:
  - "Suricata holds a live reading-only request"
when: "It asks to start an isolated engine"
then:
  - "The call is refused"
  - "No execution is queued"
---

## Intent

A reading-only claim cannot acquire execution authority.

## Boundaries

This profile grants no shared-repository writes, machine actions or household access.
