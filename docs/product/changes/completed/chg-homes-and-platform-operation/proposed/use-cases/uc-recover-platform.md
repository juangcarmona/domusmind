---
id: UC-RECOVER-PLATFORM
type: use-case
title: "Recover the family service after a failure"
status: draft
primary-actor: ACT-PLATFORM-OPERATOR
bounded-context: BC-HOMES-AND-OPERATION
governed-by:
  - BR-TELEGRAM-CLOSED-AUDIENCE
  - BR-REMOVAL-SURVIVES-RESTORE
---

## Goal

Bring the family service back after a power cut or lost data, with nothing removed coming back.

## Trigger

The server restarts, a service stays down or data must be restored.

## Preconditions

The deployment keeps copies of the data and the latest removal records outside the machine that failed.

## Main Flow

1. When the server starts, all services start by themselves, in an order that lets them find one another. Nobody has to act.
2. The operator sees what has not come back.
3. If data was lost, the operator restores it and applies the latest removal records before opening reads.
4. The family group is checked and resumes without new setup.
5. The operator sees that sign-in, the Agenda, the group, documents and agents each work.

## Alternative Flows

- Agents or search are still down: the Agenda, lists and saved originals work meanwhile.

## Failure Conditions

- The latest removal records are missing: affected reads stay closed.
- The group's members changed: the group stays paused.
- A second copy of the service starts: it cannot receive group messages at the same time as the first.

## Postconditions

It is known what recovered, how long it took and how recent the restored data is.
