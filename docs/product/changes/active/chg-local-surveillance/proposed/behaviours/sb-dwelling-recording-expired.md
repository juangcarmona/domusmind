---
id: SB-DWELLING-RECORDING-EXPIRED
type: structured-behaviour
title: "Remove expired footage automatically"
status: draft
illustrates: [UC-MONITOR-DWELLING]
given:
  - "The manager chose a retention period of 30 days"
  - "A recording has reached that limit and another is newer"
when: "The recorder applies the selected retention policy"
then:
  - "The expired interval is removed from storage and playback"
  - "The newer interval remains available to its authorized audience"
---

## Intent

Remove expired footage automatically.

## Boundaries

The result applies only to the selected scope.
