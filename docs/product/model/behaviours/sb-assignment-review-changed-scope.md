---
id: SB-ASSIGNMENT-REVIEW-CHANGED-SCOPE
type: structured-behaviour
title: "Changing assignment authority requires another confirmation"
status: draft
illustrates: [UC-MANAGE-RECURRING-AGENT-ASSIGNMENT, BR-RECURRING-AGENT-ASSIGNMENT]
given:
  - "A manager has a confirmed assignment"
  - "The manager proposes to change the destination, sources or schedule"
when: "The changed assignment is saved"
then:
  - "Agents shows the changed scope and requires a new confirmation"
  - "The changed revision stays disabled while confirmation is pending"
  - "Pending work of the prior revision cannot be sent under the changed scope"
uses-terms: [TERM-RECURRING-AGENT-ASSIGNMENT]
---

## Intent

Changing assignment authority requires another confirmation.

## Boundaries

A wording change within the same authorized scope does not create further authority.
