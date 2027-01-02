---
id: SB-DWELLING-ARM-WITHOUT-RECORDING
type: structured-behaviour
title: "Show missing recording evidence after arming"
status: draft
illustrates: [UC-MONITOR-DWELLING]
given:
  - "A manager armed the camera through the web form"
  - "The machine reports the configuration as applied and a live image is available"
  - "The recorder failed to save a scheduled recording"
when: "The member checks monitoring"
then:
  - "The configuration is shown as applied"
  - "The failed write is visible and no new clip is reported"
---

## Intent

Show missing recording evidence after arming.

## Boundaries

The result applies only to the selected scope.
