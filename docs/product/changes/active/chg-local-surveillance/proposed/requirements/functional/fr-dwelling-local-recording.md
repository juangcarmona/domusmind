---
id: FR-DWELLING-LOCAL-RECORDING
type: functional-requirement
title: Configure recording and verify outcomes by dwelling and camera
status: draft
derived-from: [UC-MONITOR-DWELLING, BR-HOME-ACCESS]
verification:
  - scenario-ref: SB-DWELLING-WAITING-FOR-TRIGGER
  - scenario-ref: SB-DWELLING-ARM-WITHOUT-RECORDING
  - scenario-ref: SB-DWELLING-RECORDING-VERIFIED
  - scenario-ref: SB-DWELLING-CONFIGURATION-UNREACHABLE
  - scenario-ref: SB-DWELLING-EARLY-CLIP-LOSS
  - scenario-ref: SB-DWELLING-RECORDING-EXPIRED
  - scenario-ref: SB-DWELLING-CLIP-ACCESS
  - scenario: "Two dwellings share a recorder. A user authorized in the first cannot play footage or read status from the second."
  - scenario: "A manager selects scheduled recording with audio for three cameras. An unsupported combination is rejected before dispatch."
  - scenario: "A machine restarts while disconnected and preserves its last applied configuration for each camera."
  - scenario: "One site reports the new configuration and another is unreachable. The form shows the outcomes separately."
uses-terms: [TERM-DWELLING-MONITORING-MODE]
---

## Requirement

DomusMind MUST let household managers configure monitoring only through the web app. They MUST be able to select dwellings and cameras, choose destinations, set retention in days, select supported recording modes including motion where available, choose whether to include sound and choose how to handle insufficient space. Show capability limits and reject unsupported combinations. The recorder MUST apply the selected policy, including retention and the selected response to storage pressure.

Each machine MUST preserve its last applied configuration across disconnection and restart. DomusMind MUST distinguish requested settings, observed application, recording activity and failures for each affected scope. Show dated evidence and identify unknown results. A successful request alone establishes neither application nor recording.

DomusMind MUST warn of recording loss, including missing capture and early removal of retained footage. Identify the affected dwelling, cameras and intervals when known. A disconnected machine must preserve the evidence needed to report loss after reconnection.

Managers MUST be able to select clip viewers for each dwelling. Check current permission for every read, including playback and status. Access to one dwelling MUST NOT grant access to another.

## Rationale

A recorder can accept a configuration and still fail to save footage. The household needs evidence of the outcome and control over disclosure.
