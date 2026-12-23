---
id: FR-PLATFORM-TRIGGER-OWNERSHIP
type: functional-requirement
title: Manage bounded triggers, schedules and publication outcomes
status: draft
derived-from:
- UC-OPERATE-INTEGRATED-PLATFORM
- CON-PRODUCT-CURRENT-SCOPE
verification:
- id: CASE-1
  scenario: Preserve the implemented source-change/no-news behavior and distinguish source readiness from no eligible
    work.
- id: CASE-2
  scenario: New schedules start disabled; preview runs no mission and manual work does not consume a scheduled occurrence.
- id: CASE-3
  scenario: Exercise overlap, repeated/missed slots, daylight saving, pause/restart and ownership transfer/rollback
    with one occurrence owner.
- id: CASE-4
  scenario: Source, execution and publication grants remain independent; existing household Agenda schedules retain
    their authority and fences.
---

## Requirement

Triggers MUST retain distinct initiation, source, execution and publication authority. Preview MUST not run work. Scheduling, missed slots, overlap, idempotency, ordering and restart/ownership transfer MUST have reviewed behavior. Current Cricket source-change/no-news behavior and household Agenda occurrence fences MUST be preserved during consolidation.

## Rationale

Reuse the current Cricket/trigger work and manage initiation, occurrence history and delivery without granting new publication or action rights. Tracking: [#452](https://github.com/juangcarmona/domusmind/issues/452)
