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

A member wants to configure, revise, arm or stop a workflow for one dwelling.

## Preconditions

The member may manage the dwelling's automations and the connection provides the relevant capabilities.

## Main Flow

1. Choose the dwelling, trigger, conditions, devices and effects.
2. Review indirect effects, recipients, recording and storage destinations before activation.
3. Save the automation and explicitly activate it when appropriate.
4. DomusMind shows the observed activation state and reports the outcome of executions.

## Alternative Flows

For an away workflow, a person explicitly arms the selected dwelling. While armed, person detection can trigger recording, an authorized alarm, delivery of the clip to approved recipients and copies to configured destinations.

## Failure Conditions

Show unavailable or unsupported capabilities and distinguish failure to arm, detect, record, alert, deliver or copy. No acknowledgement of arming based on the request alone.

## Postconditions

The authorized member can inspect, modify, disable or revoke the workflow from DomusMind. A material change requires review before the changed effects can run.
