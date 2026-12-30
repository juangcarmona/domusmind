---
id: SB-SURICATA-MISSING-EVIDENCE
type: structured-behaviour
title: Missing readings remain unknown
status: active
illustrates:
  - UC-ASK-OPERATOR-SURICATA
  - BR-OPERATOR-NODE-DIAGNOSIS
given:
  - "The selected node has not returned a requested reading"
when: "Suricata reports the diagnosis"
then:
  - "The missing reading is identified explicitly"
  - "The response does not claim that the node is healthy"
---

## Intent

Missing readings remain unknown.

## Boundaries

This profile grants no machine changes or household access.
