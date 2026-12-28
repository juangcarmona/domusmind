---
id: SB-TELEGRAM-CHANGED-AUDIENCE-STAYS-PAUSED
type: structured-behaviour
title: "A changed group stays paused after an outage"
status: draft
illustrates:
  - UC-TELEGRAM-ASK
  - BR-TELEGRAM-CLOSED-AUDIENCE
given:
  - Someone who is not in the household joined the group during a power cut
when: Service returns
then:
  - Answers, changes and publications stay paused
  - A manager can see the reason
uses-terms:
  - TERM-TELEGRAM-FAMILY-GROUP
---

## Intent

Recovery must never disclose data to a new audience.

## Boundaries

Removing the outsider does not replace the manager reconciliation the rule requires.
