---
id: LC-DWELLING-MONITORING-MODE
type: domain-lifecycle
title: Dwelling monitoring mode lifecycle
status: draft
subject: TERM-DWELLING-MONITORING-MODE
states:
  - id: DISARMED
    title: Disarmed
    initial: true
  - id: ARMED
    title: Armed
transitions:
  - id: ARM
    title: Arm the dwelling
    from: [DISARMED]
    to: ARMED
    trigger: The manager requests arming and the dwelling confirms it
    initiated-by: [ACT-HOUSEHOLD-MANAGER]
    governed-by: [BR-HOME-ADVANCE-AUTHORIZATION]
    realized-by: [UC-MANAGE-DWELLING-AUTOMATION]
  - id: DISARM
    title: Disarm the dwelling
    from: [ARMED]
    to: DISARMED
    trigger: The manager requests disarming and the dwelling confirms it
    initiated-by: [ACT-HOUSEHOLD-MANAGER]
    governed-by: [BR-HOME-ADVANCE-AUTHORIZATION]
    realized-by: [UC-MANAGE-DWELLING-AUTOMATION]
---

## Purpose

Distinguish a dwelling ready to run its away workflow from one whose away workflow is not armed.

## Invariants

A state applies only to its own dwelling. A request or delivery acknowledgement alone cannot establish a changed state.

## State Semantics

Disarmed means the away event responses are inactive. Armed means the reviewed away event responses may execute while the required authorizations remain valid.

## Transition Semantics

Arm after the selected dwelling reports a successful activation. Disarm after it reports deactivation. If verification fails or the source becomes unreachable, present the current state as unconfirmed, with the last known state and its time when available.

## Boundaries

A confirmed arm does not establish that each later incident response will succeed. Device availability and incident outcomes are reported separately.
