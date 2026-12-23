---
id: LC-AGENT-SKILL
type: domain-lifecycle
title: "Agent skill version lifecycle"
status: draft
subject: TERM-AGENT-SKILL
states:
  - id: PROPOSED
    title: Proposed
    initial: true
  - id: EVALUATED
    title: Evaluated
  - id: ACTIVE
    title: Active
  - id: RETIRED
    title: Retired
  - id: REJECTED
    title: Rejected
    terminal: true
transitions:
  - id: EVALUATE
    title: Record an evaluation
    from: [PROPOSED]
    to: EVALUATED
    trigger: The version passes validation and its results on named cases are recorded
    governed-by: [BR-NO-CIRCULAR-AUTOMATION]
    realized-by: [UC-CHANGE-AGENT-SKILL]
  - id: ACTIVATE
    title: Activate the evaluated version
    from: [EVALUATED]
    to: ACTIVE
    trigger: The operator activates that exact version
    initiated-by: [ACT-PLATFORM-OPERATOR]
    governed-by: [BR-NO-CIRCULAR-AUTOMATION]
    realized-by: [UC-CHANGE-AGENT-SKILL]
  - id: REPLACE
    title: Replace or withdraw the active version
    from: [ACTIVE]
    to: RETIRED
    trigger: Another version becomes active, or the operator withdraws this one
    initiated-by: [ACT-PLATFORM-OPERATOR]
    realized-by: [UC-CHANGE-AGENT-SKILL]
  - id: ROLL-BACK
    title: Return to an earlier version
    from: [RETIRED]
    to: ACTIVE
    trigger: The operator returns to a version that was active before
    initiated-by: [ACT-PLATFORM-OPERATOR]
    realized-by: [UC-CHANGE-AGENT-SKILL]
  - id: REJECT
    title: Reject the version
    from: [PROPOSED, EVALUATED]
    to: REJECTED
    trigger: Validation or evaluation fails, or the operator rejects it
    realized-by: [UC-CHANGE-AGENT-SKILL]
---

## Purpose

Let agents improve how they work without letting them change their own rules.

## Invariants

Each skill has at most one active version. Agents use only active versions. A version's content never changes. No transition changes a permission.

## State Semantics

Evaluated means that results on named cases are recorded and can be compared with the active version. It is not approval.

## Transition Semantics

Activation names one exact version and records who decided it. Rolling back restores an earlier version's content and keeps the current permissions and the history.

## Boundaries

Which agent uses a skill, and what that agent may do, are separate decisions.
