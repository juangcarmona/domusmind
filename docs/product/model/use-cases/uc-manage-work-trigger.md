---
id: UC-MANAGE-WORK-TRIGGER
type: use-case
title: "Decide when an agent job runs"
status: draft
primary-actor: ACT-PLATFORM-OPERATOR
bounded-context: BC-AGENTS
governed-by:
  - BR-TRIGGER-IS-NOT-PUBLICATION
uses-terms:
  - TERM-WORK-TRIGGER
---

## Goal

Run a job at the right times and see what each run did.

## Trigger

The operator creates or reviews a job's trigger.

## Preconditions

The job exists and its sources and limits have been decided separately.

## Main Flow

1. The operator sets the schedule and time zone and previews the next occurrences.
2. They save it. It stays disabled.
3. They enable it.
4. Each occurrence shows its result and, apart from it, its delivery.
5. They pause, resume or run it once.

## Alternative Flows

- Nothing changed at the source: the occurrence records "nothing new" and sends nothing.

## Failure Conditions

- The job could not run in time: the person responsible is told, with the cause if it is known, and can retry it.
- The source is unavailable or not allowed: the occurrence says which. It is not recorded as "nothing new".
- The service restarts during an occurrence: it is not run twice.
- A delivery is uncertain: the operator sees that before anything is sent again.

## Postconditions

Every occurrence can be explained, including those that did nothing.
