---
id: SB-DWELLING-AWAY-PARTIAL-CLIP
type: structured-behaviour
title: "Report a failed copy without hiding the incident"
status: draft
illustrates: [UC-MANAGE-DWELLING-AUTOMATION]
given:
  - "The intended dwelling is armed"
  - "The camera detects a person"
  - "The authorized alarm and notification succeed"
  - "One of two configured clip destinations accepts the recording and the other is unavailable"
when: "DomusMind displays the incident outcome"
then:
  - "The result shows the successful alarm and notification"
  - "It identifies the missing copy and the destination affected"
---

## Intent

Report a failed copy without hiding the incident.

## Boundaries

This does not prescribe a storage provider or retention period.
