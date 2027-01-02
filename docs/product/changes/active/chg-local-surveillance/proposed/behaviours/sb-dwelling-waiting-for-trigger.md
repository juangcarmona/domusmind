---
id: SB-DWELLING-WAITING-FOR-TRIGGER
type: structured-behaviour
title: Distinguish a scheduled start from a recording failure
status: draft
illustrates: [UC-MONITOR-DWELLING]
given:
  - "The recorder reports an active schedule starting at 18:00"
  - "It is 17:30 and the recorder is healthy"
when: "A linked adult checks monitoring"
then:
  - "The camera is shown as waiting for the scheduled start"
  - "No new clip or recording failure is reported"
---

## Intent

Explain why recording has yet to start.

## Boundaries

A stale health report cannot establish current activity.
