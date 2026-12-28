---
id: FR-STOP-AGENTS
type: functional-requirement
title: "Stop and start agents"
status: draft
derived-from:
  - UC-STOP-AGENTS
  - BR-STOPPING-AGENTS
verification:
  - scenario: "The model is down; an adult stops the agents and they stay stopped after a restart."
  - scenario: "Agents are stopped during a request with a change; the change is complete with its receipt, or not made."
  - scenario: "Agents are stopped; today's Agenda, a list and a reminder still work."
  - scenario: "A manager starts them; each conversation learns only about its own unfinished work, and none of it is done."
  - scenario: "All agents are stopped; a member cannot start a personal agent, and nobody learns that another member has one."
  - scenario: "A proposal is open when the agents stop; pressing Yes changes nothing."
  - scenario: "An adult stops all agents and answers No when Owl asks about the operator's own agents; those keep working and the others stop."
uses-terms:
  - TERM-FAMILY-AGENT
---

## Requirement

The product MUST let any adult stop all agents or one at once, without needing a model, and let a manager start them again.

## Rationale

Control that depends on the thing being controlled is not control.
