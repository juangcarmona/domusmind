---
id: UC-MONITOR-DWELLING
type: use-case
title: Configure monitoring and inspect recording results
status: draft
primary-actor: ACT-HOUSEHOLD-MANAGER
supporting-actors: [ACT-HOUSEHOLD-MEMBER]
bounded-context: BC-HOMES-AND-OPERATION
governed-by: [BR-HOME-ACCESS, BR-CONFIGURED-IS-NOT-AUTHORIZED]
uses-terms: [TERM-INTEGRATION-CONNECTION, TERM-DWELLING-MONITORING-MODE]
---

## Goal

A manager chooses recording settings and playback access for the household’s dwellings. Members can inspect the results within their permissions.

## Trigger

A manager opens the monitoring form or a member requests status or footage.

## Preconditions

The household has opened the relevant connections. Each reviewed camera and recorder has an explicit dwelling association.

## Main Flow

1. Select the dwellings and cameras. Show the supported destinations, retention periods, recording modes, audio options and responses to storage pressure for each scope.
2. Choose the settings and clip viewers. Review the affected cameras and submit through the web app.
3. Check the manager role, household, each binding and the selected capabilities. Send the configuration to the relevant machines.
4. Report the requested and applied settings separately for each scope. Show recording activity and failures by camera, with observation times.

## Alternative Flows

A member requests status or playback. Check the resource and permission again before each read. A manager can change playback access without changing the recorder’s settings.

## Failure Conditions

Reject unsupported combinations, ambiguous bindings and unauthorized changes. If a machine cannot be reached, show the last known configuration and its time when available. Mark the result unverified until the machine reports what it applied. Report partial outcomes separately.

## Postconditions

Each machine retains its last applied configuration. The household can identify any lost recording intervals. A change to playback access takes effect on the next read.
