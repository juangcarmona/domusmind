---
id: UC-ASK-FOR-MACHINE-WORK
type: use-case
title: Ask an agent to do a task on a machine
status: draft
primary-actor: ACT-PLATFORM-OPERATOR
supporting-actors:
  - ACT-AGENT-WORKLOAD
bounded-context: BC-HOMES-AND-OPERATION
governed-by:
  - BR-OPEN-MACHINE-WORK
  - BR-MACHINE-CHANGES
---

## Goal

Get a technical task done on a machine without entering it.

## Trigger

The operator asks their own agent in private and names the machine.

## Preconditions

The machine is enrolled and allows open work with its limited account.

## Main Flow

1. The operator says what they need.
2. The agent investigates on the machine and changes nothing.
3. It explains what it found and shows the exact change, what it affects and how to undo it.
4. The operator confirms.
5. The change is made and the agent says what the machine reports.

## Alternative Flows

- The operator asks for another solution: the agent shows a new change.
- The task is useful every week: the agent proposes a recipe.

## Failure Conditions

- The account cannot do it and the machine offers no fixed operation: the agent says what is missing.
- The change cuts the connection: the machine undoes it.
- The local model does not answer: the work stops and nothing changes.

## Postconditions

The machine has only the changes that the operator confirmed.
