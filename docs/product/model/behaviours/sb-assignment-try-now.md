---
id: SB-ASSIGNMENT-TRY-NOW
type: structured-behaviour
title: "Trying an assignment sends nothing to the group"
status: draft
illustrates: [UC-MANAGE-RECURRING-AGENT-ASSIGNMENT, BR-RECURRING-AGENT-ASSIGNMENT]
given:
  - "A household manager has a confirmed assignment to the verified family group"
  - "The next scheduled occasion has not arrived and the allowed Agenda sources are available"
when: "The manager chooses Try now in Agents"
then:
  - "Only the manager can view the preview produced under the confirmed group disclosure scope"
  - "No group message is sent and the next scheduled occasion remains unchanged"
  - "Agents identifies the result as a manual preview"
uses-terms: [TERM-RECURRING-AGENT-ASSIGNMENT]
---

## Intent

Trying an assignment sends nothing to the group.

## Boundaries

A private preview must not reveal extra personal calendar detail just because the manager is viewing it.
