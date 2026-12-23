---
id: BR-TRIGGER-IS-NOT-PUBLICATION
type: business-rule
title: "Starting work does not allow reading or publishing"
status: draft
applies-to:
  - BC-AGENTS
uses-terms:
  - TERM-WORK-TRIGGER
---

## Rule

- A new recurring trigger starts disabled. A preview shows its next occurrences and runs nothing.
- Enabling a trigger grants neither access to a source nor permission to publish the result. Each is decided separately.
- Each occurrence runs at most once, also after a restart or a change of owner. Each job states what happens when occurrences overlap or are missed. A repeated local time runs once and a nonexistent one is skipped.
- "Nothing new", "source unavailable" and "not allowed" are different outcomes. When a source has nothing new, no model is called and no message is sent.
- If a delivery is uncertain, it is checked before anything is sent again.

## Rationale

A schedule can repeat a mistake every day, so starting, reading and publishing need separate decisions.

## Examples

- The weekly research draft is ready on Friday. It stays a draft until someone chooses to publish that edition.

## Exceptions

None. Family publications follow BR-TELEGRAM-JOB-POLICY.
