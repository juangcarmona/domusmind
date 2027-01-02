---
id: SB-DWELLING-RECORDING-VERIFIED
type: structured-behaviour
title: "Verify a new local recording"
status: draft
illustrates: [UC-MONITOR-DWELLING]
given:
  - "Two cameras are configured to record on a schedule with sound"
  - "The recorder reports a completed playable interval for the first camera"
when: "The authorized member checks the camera"
then:
  - "DomusMind shows the saved recording for the first camera with its interval and observation time"
---

## Intent

Verify a new local recording.

## Boundaries

The result applies only to the selected scope.
