---
id: SB-ASSIGNMENT-QUIET-HOURS
type: structured-behaviour
title: "A deferred occurrence has one delivery within the daily limit"
status: draft
illustrates: [UC-MANAGE-RECURRING-AGENT-ASSIGNMENT, BR-RECURRING-AGENT-ASSIGNMENT]
given:
  - "A confirmed group assignment falls within quiet hours"
  - "The verified group is still authorized when quiet hours end"
  - "The first delivery attempt is accepted and a repeated worker attempt arrives for that occasion"
  - "A separate assignment would exceed the daily publication limit"
when: "The scheduling and delivery decisions are recorded"
then:
  - "Nothing is sent in quiet hours"
  - "The eligible result is produced from current data when quiet hours end and is sent once"
  - "The repeated attempt and the second assignment send nothing"
  - "Agents shows the deferred occurrence and the reason the other publication was skipped"
uses-terms: [TERM-RECURRING-AGENT-ASSIGNMENT]
---

## Intent

A deferred occurrence has one delivery within the daily limit.

## Boundaries

The destination policy still applies to freshness, shifts in local time and authorized retry.
