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
  - id: WAITING
    title: Waiting for a person
  - id: ACTIVE
    title: Active
  - id: RETIRED
    title: Retired
  - id: REJECTED
    title: Rejected
    terminal: true
transitions:
  - id: ACTIVATE-SMALL
    title: Activate a small improvement automatically
    from: [PROPOSED]
    to: ACTIVE
    trigger: The independent check finds small reach and no worse result on any named case, and automatic activation is on
    governed-by: [BR-SKILL-ACTIVATION, BR-NO-CIRCULAR-AUTOMATION]
    realized-by: [UC-CHANGE-AGENT-SKILL]
  - id: ASK
    title: Ask a person
    from: [PROPOSED]
    to: WAITING
    trigger: The check is complete and the version is not small, or automatic activation is off
    governed-by: [BR-SKILL-ACTIVATION]
    realized-by: [UC-CHANGE-AGENT-SKILL]
  - id: APPROVE
    title: Approve and activate
    from: [WAITING]
    to: ACTIVE
    trigger: The operator, or a manager when only the family is affected, approves that exact version
    initiated-by: [ACT-PLATFORM-OPERATOR, ACT-HOUSEHOLD-MANAGER]
    governed-by: [BR-SKILL-ACTIVATION, BR-NO-CIRCULAR-AUTOMATION]
    realized-by: [UC-CHANGE-AGENT-SKILL]
  - id: REPLACE
    title: Replace or withdraw the active version
    from: [ACTIVE]
    to: RETIRED
    trigger: Another version becomes active, the operator withdraws this one, or it gives worse results
    governed-by: [BR-SKILL-ACTIVATION]
    realized-by: [UC-CHANGE-AGENT-SKILL]
  - id: ROLL-BACK
    title: Return to an earlier version
    from: [RETIRED]
    to: ACTIVE
    trigger: The operator goes back, or the product does so after worse results
    governed-by: [BR-SKILL-ACTIVATION]
    realized-by: [UC-CHANGE-AGENT-SKILL]
  - id: REJECT
    title: Reject the version
    from: [PROPOSED, WAITING]
    to: REJECTED
    trigger: Validation or a named case fails, or a person rejects it
    realized-by: [UC-CHANGE-AGENT-SKILL]
---

## Purpose

Let agents improve how they work without letting them judge themselves.

## Invariants

Each skill has at most one active version. Agents use only active versions. A version's content never changes. No transition changes a permission.

## State Semantics

Waiting means that the check is done and its results and reach can be compared with the active version. It is not approval.

## Transition Semantics

Every activation names one exact version and records whether a person or the independent check decided it. Going back restores an earlier version's content and keeps the current permissions and the history.

## Boundaries

Which agent uses a skill, and what that agent may do, are separate decisions.
