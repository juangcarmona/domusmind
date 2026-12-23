---
id: FR-AGENT-COLLABORATION
type: functional-requirement
title: "Coordinate specialists within one request"
status: draft
derived-from:
  - BR-AGENT-WORK-IS-GRANTED
  - BR-KNOWLEDGE-CLASSIFICATION
verification:
  - scenario: "A family request that needs two specialists returns one answer that names each contribution."
  - scenario: "The person cancels; no specialist starts new work and no partial result is shown as complete."
  - scenario: "One specialist fails; the answer says which part is missing."
  - scenario: "The same request arrives twice; the specialists' work and any household change happen once."
uses-terms:
  - TERM-NAMED-AGENT-GRANT
---

## Requirement

Specialist agents MUST be able to work together on one admitted request while keeping its person, audience, permission and shared limit. The result MUST attribute each part and MUST name any part that failed or was refused.

A coordinating answer MUST NOT hide a specialist's failure.

## Rationale

The family asks one question. They should not need to know which specialist answers it, but they need to know if the answer is incomplete.
