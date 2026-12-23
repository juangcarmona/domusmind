---
id: UC-CHANGE-AGENT-SKILL
type: use-case
title: "Improve how an agent works"
status: draft
primary-actor: ACT-PLATFORM-OPERATOR
supporting-actors:
  - ACT-AGENT-WORKLOAD
bounded-context: BC-AGENTS
governed-by:
  - BR-NO-CIRCULAR-AUTOMATION
uses-terms:
  - TERM-AGENT-SKILL
---

## Goal

Adopt a better instruction or skill with evidence, and be able to go back.

## Trigger

An agent or a person proposes a new version.

## Preconditions

The skill has named cases that show what good work looks like.

## Main Flow

1. The proposal says what changes, why and who or what proposed it.
2. The product validates it and runs the named cases with the active and proposed versions.
3. The operator compares the results.
4. The operator activates the exact version. Agents use it from their next job.

## Alternative Flows

- The new version works worse in practice: the operator returns to the earlier one.

## Failure Conditions

- The version is invalid, was changed after evaluation or has no evaluation: it cannot be activated.
- Text in a document or memory presents itself as an instruction: it is not treated as a proposal or used as a skill.

## Postconditions

The active version, its evaluation and who activated it are known. No permission changed.
