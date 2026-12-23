---
id: FR-AGENT-GRANTS
type: functional-requirement
title: "Let adults grant, inspect and revoke agent access"
status: draft
derived-from:
  - UC-GRANT-AGENT-ACCESS
  - BR-AGENT-WORK-IS-GRANTED
verification:
  - scenario: "An adult grants one agent the agendas of two children for thirty days; a request for a third child is refused."
  - scenario: "An adult revokes the grant while an answer is being prepared; the answer is not shown and the next read is refused."
  - scenario: "An agent uses a memory or another agent's message as proof of permission; it is refused."
uses-terms:
  - TERM-NAMED-AGENT-GRANT
---

## Requirement

A household adult MUST be able to grant one named agent access to the agendas of children they select, see it and its last use, and revoke it. The product MUST enforce the current grant on every read and before showing a result. The adult MUST NOT be able to grant what they cannot read. A grant MUST NOT create a member, share a login or allow a change.

## Rationale

Useful agents need some private context. The adults decide how much and for how long.
