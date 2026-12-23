---
id: UC-CONTINUE-AGENT-WORK
type: use-case
title: "Continue work in a new session"
status: draft
primary-actor: ACT-AGENT-WORKLOAD
bounded-context: BC-KNOWLEDGE
governed-by:
  - BR-MEMORY-IS-NOT-AUTHORITY
  - BR-REMOVAL-SURVIVES-RESTORE
  - BR-AGENT-WORK-IS-GRANTED
uses-terms:
  - TERM-AGENT-MEMORY
---

## Goal

Pick up unfinished work with the right context, without someone explaining it again.

## Trigger

A new session, possibly with another model, takes over a piece of work.

## Preconditions

The new session has its own identity and permission for the work.

## Main Flow

1. The first session writes a handoff: the objective, what is done, what is pending, blockers, decisions and the exact entries needed.
2. It addresses the handoff to a recipient and seals it.
3. The new session opens it and receives every listed entry.
4. It confirms that exact version and continues under its own permission.

## Alternative Flows

- The context was wrong: the first session writes a corrected version, which has to be received again.

## Failure Conditions

- A needed entry expired, was withdrawn or may not be read by the recipient: the handoff is reported as incomplete.
- An entry came from household information that has changed: it is marked to be checked again.
- The recipient's permission was revoked: nothing is shown.

## Postconditions

The recipient knows what is decided and what is only proposed. The first session's private notes stayed private.
