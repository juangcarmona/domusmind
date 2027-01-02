---
id: UC-MANAGE-DWELLING-AUTOMATION
type: use-case
title: "Create and use a dwelling automation"
status: draft
primary-actor: ACT-HOUSEHOLD-MANAGER
bounded-context: BC-HOMES-AND-OPERATION
governed-by: [BR-HOME-ACCESS, BR-HOME-ADVANCE-AUTHORIZATION]
uses-terms: [TERM-DWELLING, TERM-DWELLING-AUTOMATION, TERM-HOME-ACTION-AUTHORIZATION]
---

## Goal

Configure and run a device workflow for the intended dwelling from DomusMind.

## Trigger

A member wants to configure, revise, enable or stop a workflow for one dwelling.

## Preconditions

The member may manage the dwelling's automations and the connection provides the relevant capabilities.

## Main Flow

1. Choose the dwelling, trigger, conditions, devices and effects.
2. Review indirect effects, recipients, recording and storage destinations before activation.
3. Save the automation and explicitly activate it when appropriate.
4. DomusMind shows the observed activation state and reports the outcome of executions.

## Alternative Flows

A later away workflow may use a recording from an already armed dwelling for separately approved effects. Managers change monitoring only through UC-MONITOR-DWELLING.

## Failure Conditions

Show unavailable or unsupported capabilities and distinguish failures to alert, deliver or copy.

## Postconditions

The authorized member can inspect, modify, disable or revoke the workflow from DomusMind. A material change requires review before the changed effects can run.
