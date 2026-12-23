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
  - scenario: "A job cannot start before its time limit; the person responsible is told the cause and offered a retry, and nothing runs until they accept."
  - scenario: "A job cannot run and the cause is not known; the notice says so."
  - scenario: "The person presses Retry twice; the job runs once."
  - scenario: "Clocks change; a repeated local time runs once and a nonexistent one is skipped."
uses-terms:
  - TERM-WORK-TRIGGER
---

## Requirement

The operator MUST be able to preview, enable, pause, resume, run once and remove a job's trigger, and see its owner, next occurrence and the result of each run. When an occurrence cannot run in time, the product MUST tell the person responsible, give the cause if it is known and offer a retry. Each result MUST show whether the run was scheduled or manual, and the policy version and permission it ran under. Only supported jobs can be triggered; a trigger MUST NOT run arbitrary commands or accept calls from unknown systems. The product MUST follow BR-TRIGGER-IS-NOT-PUBLICATION.

## Rationale

Scheduled work is only trustworthy when someone can see why it ran, or why it did not.
