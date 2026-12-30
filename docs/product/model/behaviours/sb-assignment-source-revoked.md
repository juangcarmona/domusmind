---
id: SB-ASSIGNMENT-SOURCE-REVOKED
type: structured-behaviour
title: "A source disclosure change invalidates a prepared result"
status: draft
illustrates: [UC-MANAGE-RECURRING-AGENT-ASSIGNMENT, BR-RECURRING-AGENT-ASSIGNMENT]
given:
  - "A confirmed family-group assignment has read a permitted shared Agenda entry"
  - "The entry loses permission for the group after preparation but before delivery"
when: "The publication checks the currently authorized Agenda evidence"
then:
  - "The prepared result is withheld and does not reveal the entry"
  - "Agents records that the prepared result became unavailable for delivery"
  - "The old result is not retried"
uses-terms: [TERM-RECURRING-AGENT-ASSIGNMENT]
---

## Intent

A source disclosure change invalidates a prepared result.

## Boundaries

The requester and roster can stay the same while one source changes its disclosure.
