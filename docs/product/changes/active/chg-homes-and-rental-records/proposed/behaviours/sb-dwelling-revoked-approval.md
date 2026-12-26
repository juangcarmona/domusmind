---
id: SB-DWELLING-REVOKED-APPROVAL
type: structured-behaviour
title: "Block an agent after authorization is revoked"
status: draft
illustrates: [BR-HOME-ADVANCE-AUTHORIZATION]
given:
  - "The member revoked the agent's advance authorization for a named thermostat operation"
when: "The agent requests the previously authorized action"
then:
  - "DomusMind refuses the action"
  - "DomusMind sends no device command"
---

## Intent

Block an agent after authorization is revoked.

## Boundaries

A newly authorized action is a separate request.
