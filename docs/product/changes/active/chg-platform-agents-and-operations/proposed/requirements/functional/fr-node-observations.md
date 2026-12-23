---
id: FR-NODE-OBSERVATIONS
type: functional-requirement
title: "Observe platform nodes without controlling them"
status: draft
derived-from:
  - UC-INSPECT-PLATFORM-NODES
  - BR-KNOWLEDGE-CLASSIFICATION
verification:
  - scenario: "A node stops reporting; its state becomes unknown and keeps the time of the last observation."
  - scenario: "A configured machine was never observed; it is shown as configured, not as running."
  - scenario: "An agent without permission asks about a node; the node is not contacted."
  - scenario: "A request to restart a service is refused."
---

## Requirement

The product MUST show, for each node and service, what was observed, its source and age, and what is only configured. Both the operator's permission and the node's own policy MUST allow a read. Observation MUST NOT include any operation that changes a node. Private addresses and inventory stay in the infrastructure authority.

## Rationale

Agents can help diagnose the platform only if old or assumed facts are not presented as current.
