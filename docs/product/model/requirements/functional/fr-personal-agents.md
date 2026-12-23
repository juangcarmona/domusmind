---
id: FR-PERSONAL-AGENTS
type: functional-requirement
title: "Create and run personal agents"
status: draft
derived-from:
  - UC-CREATE-PERSONAL-AGENT
  - BR-PERSONAL-AGENT-LIMITS
verification:
  - scenario: "Ana creates an agent; Juan, a manager, cannot find it, its messages or its name anywhere."
  - scenario: "A child creates an agent; the child is told that managers can see it, and a manager can."
  - scenario: "A personal agent asks for something its owner cannot read; it is refused."
  - scenario: "A personal agent has news; it writes only to its owner in private, signed with its name, and never in quiet hours."
  - scenario: "The owner loses access to the household; the agent stops."
uses-terms:
  - TERM-PERSONAL-AGENT
---

## Requirement

Any linked member MUST be able to create, change, stop and remove agents of their own by talking or in the web app, within BR-PERSONAL-AGENT-LIMITS.

## Rationale

Help for one person should not wait for whoever runs the platform.
