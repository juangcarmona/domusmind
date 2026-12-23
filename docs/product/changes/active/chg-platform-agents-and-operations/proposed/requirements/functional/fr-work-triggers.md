---
id: FR-WORK-TRIGGERS
type: functional-requirement
title: "Preview, enable and explain agent schedules"
status: draft
derived-from:
  - UC-MANAGE-WORK-TRIGGER
  - BR-TRIGGER-IS-NOT-PUBLICATION
verification:
  - scenario: "A new schedule is saved; it is disabled and its preview ran nothing."
  - scenario: "A manual run takes place before the scheduled one; both occur and are recorded apart."
  - scenario: "The service restarts at the scheduled minute; the job runs once."
  - scenario: "A source has nothing new; no model is called and nothing is sent. A source that cannot be read is recorded as unavailable."
  - scenario: "Clocks change; a repeated local time runs once and a nonexistent one is skipped."
uses-terms:
  - TERM-WORK-TRIGGER
---

## Requirement

The operator MUST be able to preview, enable, pause, resume, run once and remove a job's trigger, and see its owner, next occurrence and the result of each run. Each result MUST show whether the run was scheduled or manual, and the policy version and permission it ran under. Only supported jobs can be triggered; a trigger MUST NOT run arbitrary commands or accept calls from unknown systems. The product MUST follow BR-TRIGGER-IS-NOT-PUBLICATION.

## Rationale

Scheduled work is only trustworthy when someone can see why it ran, or why it did not.
