---
id: SB-ASSIGNMENT-GROUP-AUTHORITY
type: structured-behaviour
title: "An ordinary member cannot enable a recurring group publication"
status: draft
illustrates: [UC-MANAGE-RECURRING-AGENT-ASSIGNMENT, BR-RECURRING-AGENT-ASSIGNMENT]
given:
  - "A current linked member without the manager role can ask the assistant in a verified family group"
  - "The member requests a recurring publication to that group"
when: "The product checks who can enable the proposed publication"
then:
  - "The member is told that group activation requires a current household manager"
  - "No enabled assignment, work occurrence or delivery is created"
uses-terms: [TERM-RECURRING-AGENT-ASSIGNMENT]
---

## Intent

An ordinary member cannot enable a recurring group publication.

## Boundaries

Conversational read permission is independent of permission to schedule a recurring publication.
