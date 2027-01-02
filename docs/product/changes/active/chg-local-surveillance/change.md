---
id: CHG-LOCAL-SURVEILLANCE
type: product-change
title: Configure surveillance for connected homes
status: draft
base-revision: '7be11ffe3'
operations:
  add:
    - TERM-DWELLING-MONITORING-MODE
    - LC-DWELLING-MONITORING-MODE
    - UC-MONITOR-DWELLING
    - FR-DWELLING-LOCAL-RECORDING
    - SB-DWELLING-WAITING-FOR-TRIGGER
    - SB-DWELLING-ARM-WITHOUT-RECORDING
    - SB-DWELLING-RECORDING-VERIFIED
    - SB-DWELLING-CONFIGURATION-UNREACHABLE
    - SB-DWELLING-RECORDING-EXPIRED
    - SB-DWELLING-EARLY-CLIP-LOSS
    - SB-DWELLING-CLIP-ACCESS
  modify:
    - BR-HOME-ACCESS
    - FR-HOME-ACTIONS
    - UC-CONTROL-HOME-DEVICE
  remove: []
---

## Problem

A household needs to choose how its connected homes record and who can watch the results. A successful control request alone cannot tell a member which settings took effect or whether a recorder is working.

## Intended Product Outcome

A manager uses the web app to select dwellings and cameras, review supported recording options and set a policy for each scope. Authorized members can distinguish a request, the applied configuration, actual recording and failure. The household learns when expected footage is lost.

## Rationale

Recorders differ in supported modes, audio, destinations, retention and storage handling. The household chooses among supported options. Each connected home has an independent access boundary. The local machine preserves the applied configuration through disconnection and restart.

## Affected Product Areas

- Homes and Operation owns the binding, access checks, form and observed results. BR-HOME-ACCESS governs permissions for each dwelling and the manager’s choice of clip viewers. FR-HOME-ACTIONS and UC-CONTROL-HOME-DEVICE exclude monitoring from conversational and indirect controls.
- The recorder owns media, retention and evidence of saved intervals. The ordinary snapshot path remains separate.
- [#526](https://github.com/juangcarmona/domusmind/issues/526) tracks this delivery. CHG-HOMES-AND-RENTAL-RECORDS owns later work. This change uses only existing model identities and its own additions.

## Open Questions

- May a manager ever grant a child access to monitoring status or stored clips? The model covers ordinary camera images and security controls. Recommend excluding children from monitoring reads until a separate rule is approved.

## Product Acceptance

- A manager selects three cameras across two dwellings with different retention periods. The recorder in the first supports scheduled recording with audio and the second supports event recording. The form shows only supported options for each scope and checks them again on submission.
- A disconnected site keeps its applied configuration across restart. The form distinguishes an unverified request from the last observed settings. A recorder failure remains visible even when the requested configuration was applied.
- A manager grants playback in one dwelling. The same member cannot use that grant elsewhere. Removing access blocks the next read, including a direct playback request.
- A recorder loses footage before the selected retention period ends. Authorized recipients receive a warning identifying the affected scope and interval, regardless of the selected storage policy.

## Out of Scope

Incident workflows, replication, advance permissions, rental records and infrastructure administration.
