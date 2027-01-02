---
id: SB-DWELLING-CLIP-ACCESS
type: structured-behaviour
title: Recheck playback permission for the requested dwelling
status: draft
illustrates: [UC-MONITOR-DWELLING]
given:
  - "A manager granted an adult access to clips from the first dwelling only"
  - "Both dwellings use the same recorder"
when: "The adult opens a playback link for the second dwelling"
then:
  - "Access is refused without disclosing footage or clip metadata"
---

## Intent

Keep playback permissions scoped to the dwelling.

## Boundaries

Sharing a recorder does not extend an access grant.
