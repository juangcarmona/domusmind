---
id: UC-INSPECT-PLATFORM-NODES
type: use-case
title: "See the real state of the platform"
status: draft
primary-actor: ACT-PLATFORM-OPERATOR
supporting-actors:
  - ACT-AGENT-WORKLOAD
bounded-context: BC-HOMES-AND-OPERATION
governed-by:
  - BR-CONFIGURED-IS-NOT-AUTHORIZED
  - BR-MACHINE-CHANGES
  - BR-KNOWLEDGE-CLASSIFICATION
---

## Goal

Know which machines and services are really working, and since when that is known.

## Trigger

The operator, or an agent they allowed, asks about a node or service.

## Preconditions

The node has its own identity, and both the operator's permission and the node's own policy allow the read.

## Main Flow

1. The operator asks about a node, a service or the whole platform.
2. The product shows what was observed, when and by what, next to what is configured.

## Alternative Flows

- A laptop is often offline: it is shown as last seen, not as failed.

## Failure Conditions

- No recent observation exists: the state is unknown, never healthy.
- A read is not allowed: the product says so and does not ask the node.
- The operator asks their own agent to restart or repair something: BR-MACHINE-CHANGES applies.
- Anyone else asks to restart or repair something: the product says it can only observe.

## Postconditions

No node changed by observing it. Addresses and secrets were not included in the answer.
