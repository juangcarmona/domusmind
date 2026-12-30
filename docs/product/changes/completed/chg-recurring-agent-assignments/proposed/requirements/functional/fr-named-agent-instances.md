---
id: FR-NAMED-AGENT-INSTANCES
type: functional-requirement
title: Configure and address named agent instances
status: draft
derived-from: [BR-NAMED-AGENT-INSTANCES]
verification:
  - scenario-ref: SB-AGENT-CREATE-FROM-TYPE
  - scenario-ref: SB-ASSIGNMENT-SAME-ORCHESTRATOR
  - scenario-ref: SB-ASSIGNMENT-TWO-SPECIALISTS-OF-ONE-TYPE
uses-terms: [TERM-AGENT-INSTANCE, TERM-AGENT-TYPE]
---

## Requirement

DomusMind MUST let a person with creation authority use Agents to select a type, choose an optional name, inspect the starting tools and write or edit the agent's own instructions. A blank name MUST display the type name. DomusMind MUST allow multiple instances of one type with independent instructions, names and identity. Type tools and personal instructions MUST be limited by current grants.

A household manager MUST be able to choose the existing family group's coordinating instance in Agents. The chosen instance MUST be addressable in Chats and the verified group by its stable identity. A rename MUST preserve its assignments, and an ambiguous name MUST prompt clarification.

## Rationale

A member can recognize and reuse a configured agent across surfaces, or choose another instance of the same type for different work.
