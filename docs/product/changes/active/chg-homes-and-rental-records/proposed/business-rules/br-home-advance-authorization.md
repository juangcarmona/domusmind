---
id: BR-HOME-ADVANCE-AUTHORIZATION
type: business-rule
title: "Limit and recheck actions approved in advance"
status: draft
applies-to: [BC-HOMES-AND-OPERATION]
---

## Rule

A person with the current permission may explicitly approve an eligible action in advance. The approval identifies the actor or named automation, dwelling, targets, action, allowed parameters, conditions and validity. DomusMind shows effects before approval, checks the current authorization immediately before each use, records the outcome and supports revocation. A changed target, changed automation effects, expired approval or revoked access blocks further runs under that approval. A missing or ambiguous execution result is visible and does not trigger a repeat of an uncertain send.

## Rationale

Routine actions should be easy to permit without allowing the agent to derive permission from a conversation, a device catalogue or a previous unrelated action.

## Examples

A member can approve a named routine to set a specific thermostat within a chosen range and window once that action is eligible. A different house or a temperature outside the range requires its own authorization.

## Exceptions

Security devices, security mode changes, recording and third-party disclosure retain explicit human approval until separate eligibility rules are accepted. A reviewed and explicitly armed monitoring automation may carry out the declared event responses under that arming policy.
