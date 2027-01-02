---
id: SB-DWELLING-EARLY-CLIP-LOSS
type: structured-behaviour
title: Report a recording gap when storage fills
status: draft
illustrates: [UC-MONITOR-DWELLING]
given:
  - "A recorder is configured to pause capture when its destination fills"
  - "The destination is full during a scheduled recording"
when: "The recorder reports a gap from 09:00 to 09:02"
then:
  - "The interrupted recording is visible for the affected camera"
  - "Authorized recipients receive a notice identifying the lost date and the interval from 09:00 to 09:02"
---

## Intent

Make missing footage visible to the people responsible for the home.

## Boundaries

The warning applies to any recording loss regardless of the storage policy.
