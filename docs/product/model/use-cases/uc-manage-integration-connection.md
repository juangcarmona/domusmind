---
id: UC-MANAGE-INTEGRATION-CONNECTION
type: use-case
title: "Connect an external system and control its use"
status: draft
primary-actor: ACT-PLATFORM-OPERATOR
bounded-context: BC-HOMES-AND-OPERATION
governed-by:
  - BR-CONFIGURED-IS-NOT-AUTHORIZED
uses-terms:
  - TERM-INTEGRATION-CONNECTION
---

## Goal

Connect a system such as a second Home Assistant and know exactly what it is used for.

## Trigger

The operator adds, reviews, changes or disables a connection.

## Preconditions

The system has a reviewed set of operations.

## Main Flow

1. The operator adds the connection and chooses from its reviewed operations.
2. They check that it can be reached.
3. They allow named agents to use named operations.
4. They verify one real operation and see its result.
5. They see for each operation whether it is configured, enabled, authorized and verified.

## Alternative Flows

- The operator disables one connection. Connections to other homes keep working.

## Failure Conditions

- The system changed an operation: it is blocked and shown for review.
- The credential was revoked or the system is down: the affected operations show it, and dependent answers are reported as unavailable.

## Postconditions

Unreviewed operations cannot be used, and nobody saw a credential in a prompt, result or log.
