---
id: FR-QUIET-HOURS
type: functional-requirement
title: "Keep quiet hours for the household"
status: draft
derived-from:
  - UC-FAMILY-CONFIGURE-HOUSEHOLD-SETTINGS
  - BR-QUIET-HOURS
verification:
  - scenario-ref: SB-QUIET-HOURS-EXCEPTION
  - scenario: "A manager sets quiet hours from 23:00 to 07:30 by asking an agent and confirming; Settings shows the same."
  - scenario: "A child asks for an exception; the bot says that an adult can do it."
  - scenario: "A daily summary is scheduled inside quiet hours; it is skipped."
  - scenario: "A member asks a question at 02:00; the bot answers."
uses-terms:
  - TERM-QUIET-HOURS
---

## Requirement

The product MUST have one quiet-hours setting for the household, 22:00 to 08:00 by default, that managers can change in Settings or by asking an agent. Adults MUST be able to ask for an exception for one occasion. Reminders, notices and publications MUST follow it.

## Rationale

The family decides once when it does not want to be disturbed, and says when a day is different.
