---
id: SB-REPOSITORY-PREPARATION-CHANGED
type: structured-behaviour
title: "Changed preparation inputs invalidate confirmation"
status: active
illustrates:
  - UC-PREPARE-OPERATOR-REPOSITORY
  - BR-OPERATOR-REPOSITORY-PREPARATION
given:
  - "The operator confirmed a displayed base revision and source digest"
when: "The source, question, profile or fixed test recipe changes before start"
then:
  - "The confirmation is refused"
  - "A new concrete preview and confirmation are required"
---

## Intent

Changed preparation inputs invalidate confirmation.

## Boundaries

Preparation confirmation grants no live application or household authority.
