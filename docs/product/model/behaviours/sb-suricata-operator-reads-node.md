---
id: SB-SURICATA-OPERATOR-READS-NODE
type: structured-behaviour
title: The operator receives attributable readings
status: active
illustrates:
  - UC-ASK-OPERATOR-SURICATA
  - BR-OPERATOR-NODE-DIAGNOSIS
given:
  - "Suricata belongs to the current platform operator"
  - "Its selected node permits memory, load and uptime readings"
when: "The operator asks Suricata about that node"
then:
  - "The answer identifies the selected node and each observation source and time"
  - "The machine is not changed"
---

## Intent

The operator receives attributable readings.

## Boundaries

This profile grants no machine changes or household access.
