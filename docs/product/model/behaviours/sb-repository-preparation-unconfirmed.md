---
id: SB-REPOSITORY-PREPARATION-UNCONFIRMED
type: structured-behaviour
title: "A general repair request grants no write authority"
status: active
illustrates:
  - UC-PREPARE-OPERATOR-REPOSITORY
  - BR-OPERATOR-REPOSITORY-PREPARATION
given:
  - "Suricata received a request to repair the repository"
when: "No concrete preparation has been confirmed"
then:
  - "No preparation engine starts"
  - "The product presents the concrete scope for confirmation"
---

## Intent

A general repair request grants no write authority.

## Boundaries

Preparation confirmation grants no live application or household authority.
