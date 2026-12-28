---
id: LC-DWELLING-AUTOMATION
type: domain-lifecycle
title: "Dwelling automation lifecycle"
status: draft
subject: TERM-DWELLING-AUTOMATION
states:
  - id: DRAFT
    title: Draft
    initial: true
  - id: ENABLED
    title: Enabled
  - id: DISABLED
    title: Disabled
transitions:
  - id: ENABLE
    title: Enable
    from: [DRAFT, DISABLED]
    to: ENABLED
    trigger: The manager activates reviewed effects
    initiated-by: [ACT-HOUSEHOLD-MANAGER]
    governed-by: [BR-HOME-ADVANCE-AUTHORIZATION]
    realized-by: [UC-MANAGE-DWELLING-AUTOMATION]
  - id: DISABLE
    title: Disable
    from: [ENABLED]
    to: DISABLED
    trigger: The manager disables the rule
    initiated-by: [ACT-HOUSEHOLD-MANAGER]
    governed-by: [BR-HOME-ADVANCE-AUTHORIZATION]
    realized-by: [UC-MANAGE-DWELLING-AUTOMATION]
---

## Purpose

Record whether an automation can run.

## Invariants

A saved rule belongs to one dwelling. Eligibility depends on its current effects and authorization.

## State Semantics

Draft rules are being configured. Enabled rules may respond to events. Disabled rules can be reviewed and enabled again. An away rule can be enabled while the dwelling is disarmed.

## Transition Semantics

Activation requires review of effective actions. Disabling ends eligibility to start new runs. Changed effects require renewed review before they can run.

## Boundaries

Arming, connection availability and individual execution results do not replace the automation state.
