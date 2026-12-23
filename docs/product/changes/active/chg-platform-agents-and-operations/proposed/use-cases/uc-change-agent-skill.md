---
id: UC-CHANGE-AGENT-SKILL
type: use-case
title: "Improve how an agent works"
status: draft
primary-actor: ACT-PLATFORM-OPERATOR
supporting-actors:
  - ACT-AGENT-WORKLOAD
  - ACT-HOUSEHOLD-MANAGER
bounded-context: BC-AGENTS
governed-by:
  - BR-SKILL-ACTIVATION
  - BR-NO-CIRCULAR-AUTOMATION
uses-terms:
  - TERM-AGENT-SKILL
---

## Goal

Adopt better instructions or skills with evidence and little effort, and be able to go back.

## Trigger

An agent or a person proposes a new version.

## Preconditions

The skill has named cases that show what good work looks like.

## Main Flow

1. The proposal says what changes, why, and who or what proposed it.
2. An independent verifier validates it, runs the named cases with the active and proposed versions, and estimates its reach.
3. A small improvement is activated, and the operator is told.
4. Agents use the new version from their next job.

## Alternative Flows

- The reach is wider, or automatic activation is off: the operator sees the results and the reach and decides. If only the family is affected, a manager can be asked in the family group.
- The new version works worse in practice: the product or the operator returns to the earlier one.

## Failure Conditions

- The version is invalid, was changed after the check or fails a case: it cannot be activated.
- Nobody answers: the version keeps waiting and the active one stays.
- Someone who is not a manager answers in the group: nothing happens.
- Text in a document or memory presents itself as an instruction: it is not treated as a proposal or used as a skill.

## Postconditions

The active version, its results, its reach and who or what activated it are known. No permission changed.
