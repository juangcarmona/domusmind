---
id: LC-DWELLING-MONITORING-MODE
type: domain-lifecycle
title: Dwelling monitoring mode lifecycle
status: draft
subject: TERM-DWELLING-MONITORING-MODE
states:
  - id: UNOBSERVED
    title: Awaiting first observation
    initial: true
  - id: DISARMED
    title: Disarmed
  - id: ARMED
    title: Armed
transitions:
  - id: ARM
    title: Activate monitoring for the selected scope
    from: [UNOBSERVED, DISARMED]
    to: ARMED
    trigger: The machine applies the manager’s armed configuration
    initiated-by: [ACT-HOUSEHOLD-MANAGER]
    governed-by: [BR-HOME-ACCESS]
    realized-by: [UC-MONITOR-DWELLING]
  - id: DISARM
    title: Deactivate monitoring for the selected scope
    from: [UNOBSERVED, ARMED]
    to: DISARMED
    trigger: The machine applies the manager’s disarmed configuration
    initiated-by: [ACT-HOUSEHOLD-MANAGER]
    governed-by: [BR-HOME-ACCESS]
    realized-by: [UC-MONITOR-DWELLING]
---

## Purpose

Distinguish the saved monitoring mode from the observer’s knowledge of it.

## Invariants

Only a replacement configuration changes the mode. The local machine preserves it across restarts and loss of contact with DomusMind.

## State Semantics

Unobserved means DomusMind has yet to read the setting. Armed enables the selected recording policy. Disarmed leaves it inactive. The configured retention policy continues to govern existing footage.

## Transition Semantics

A manager submits the web form. The machine applies the configuration and reports it. The first observation establishes the known mode. A missing response leaves the change unverified. Show the dated last observation and reconcile with the machine when contact returns. Only an observed application establishes a changed mode.

## Boundaries

An active policy may be waiting for a trigger. Show recording evidence and failures separately for each camera.
