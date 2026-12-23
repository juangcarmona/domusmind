---
id: LC-WORK-TRIGGER
type: domain-lifecycle
title: "Work trigger lifecycle"
status: draft
subject: TERM-WORK-TRIGGER
states:
  - id: DISABLED
    title: Disabled
    initial: true
  - id: ENABLED
    title: Enabled
  - id: PAUSED
    title: Paused
  - id: REMOVED
    title: Removed
    terminal: true
transitions:
  - id: ENABLE
    title: Enable the schedule
    from: [DISABLED]
    to: ENABLED
    trigger: The operator enables the reviewed schedule
    initiated-by: [ACT-PLATFORM-OPERATOR]
    governed-by: [BR-TRIGGER-IS-NOT-PUBLICATION]
    realized-by: [UC-MANAGE-WORK-TRIGGER]
  - id: PAUSE
    title: Pause future occurrences
    from: [ENABLED]
    to: PAUSED
    trigger: The operator pauses the trigger
    initiated-by: [ACT-PLATFORM-OPERATOR]
    realized-by: [UC-MANAGE-WORK-TRIGGER]
  - id: RESUME
    title: Resume the schedule
    from: [PAUSED]
    to: ENABLED
    trigger: The operator resumes the trigger
    initiated-by: [ACT-PLATFORM-OPERATOR]
    realized-by: [UC-MANAGE-WORK-TRIGGER]
  - id: CHANGE
    title: Change what or when it runs
    from: [ENABLED, PAUSED]
    to: DISABLED
    trigger: The operator changes the job, schedule or time zone
    initiated-by: [ACT-PLATFORM-OPERATOR]
    governed-by: [BR-TRIGGER-IS-NOT-PUBLICATION]
    realized-by: [UC-MANAGE-WORK-TRIGGER]
  - id: REMOVE
    title: Remove the trigger
    from: [DISABLED, ENABLED, PAUSED]
    to: REMOVED
    trigger: The operator removes the trigger
    initiated-by: [ACT-PLATFORM-OPERATOR]
    realized-by: [UC-MANAGE-WORK-TRIGGER]
---

## Purpose

Show whether a schedule can start work.

## Invariants

Only an enabled trigger starts scheduled work. No state grants access to a source or permission to publish.

## State Semantics

Disabled is the starting point and the result of any change. Paused keeps the reviewed settings. A manual run is possible in any state except Removed and does not change the state.

## Transition Semantics

Pausing stops future occurrences; one already running ends or is cancelled separately. Resuming does not run what was missed; the person responsible can retry it. A restart changes no state.

## Boundaries

The result and delivery of each occurrence are recorded apart. Family publication jobs keep their own authorization.
