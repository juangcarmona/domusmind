---
id: SB-SURICATA-OTHER-ACCOUNT-REFUSED
type: structured-behaviour
title: Another account cannot inspect the node
status: active
illustrates:
  - UC-ASK-OPERATOR-SURICATA
  - BR-OPERATOR-NODE-DIAGNOSIS
given:
  - "A different account is signed in"
when: "That account asks Suricata to inspect the configured node"
then:
  - "Access is refused"
  - "No node reading is queued"
---

## Intent

Another account cannot inspect the node.

## Boundaries

This profile grants no machine changes or household access.
