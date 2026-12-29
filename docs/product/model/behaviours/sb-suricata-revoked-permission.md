---
id: SB-SURICATA-REVOKED-PERMISSION
type: structured-behaviour
title: Revocation prevents late publication
status: active
illustrates:
  - UC-ASK-OPERATOR-SURICATA
  - BR-OPERATOR-NODE-DIAGNOSIS
given:
  - "A Suricata request is running"
  - "Its selected node permission has been revoked"
when: "The agent attempts to publish a successful answer"
then:
  - "The successful completion is refused"
  - "The result does not disclose late technical evidence"
---

## Intent

Revocation prevents late publication.

## Boundaries

This profile grants no machine changes or household access.
