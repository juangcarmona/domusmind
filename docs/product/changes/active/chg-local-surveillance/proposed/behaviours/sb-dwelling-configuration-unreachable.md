---
id: SB-DWELLING-CONFIGURATION-UNREACHABLE
type: structured-behaviour
title: "Show an unverified configuration change"
status: draft
illustrates: [UC-MONITOR-DWELLING]
given:
  - "The last observed retention setting was seven days"
  - "The machine is unreachable"
when: "The manager requests a new retention period of 21 days"
then:
  - "The form warns the manager and shows the dated last observed configuration"
  - "The requested period is shown as unverified"
---

## Intent

Show an unverified configuration change.

## Boundaries

The result applies only to the selected scope.
