---
id: SB-ASSIGNMENT-MISSED-RUN
type: structured-behaviour
title: "A failed scheduled read is visible to the requester"
status: draft
illustrates: [UC-MANAGE-RECURRING-AGENT-ASSIGNMENT, BR-RECURRING-AGENT-ASSIGNMENT]
given:
  - "A confirmed recurring assignment is due"
  - "The allowed Agenda source cannot be read before the occurrence reaches its time limit"
  - "The requester still has access to their private notices"
when: "The occurrence expires without a valid result"
then:
  - "No group publication is sent"
  - "Agents records the occurrence as unavailable or missed, with the cause if known"
  - "The requester receives a private notice and an eligible retry when current policy allows it"
uses-terms: [TERM-RECURRING-AGENT-ASSIGNMENT]
---

## Intent

A failed scheduled read is visible to the requester.

## Boundaries

A failed source is different from a valid empty Agenda.
