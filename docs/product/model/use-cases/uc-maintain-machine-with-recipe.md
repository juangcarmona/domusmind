---
id: UC-MAINTAIN-MACHINE-WITH-RECIPE
type: use-case
title: Keep a machine maintained with an approved recipe
status: draft
primary-actor: ACT-PLATFORM-OPERATOR
supporting-actors:
  - ACT-AGENT-WORKLOAD
bounded-context: BC-HOMES-AND-OPERATION
governed-by:
  - BR-MAINTENANCE-RECIPES
  - BR-MACHINE-CHANGES
---

## Goal

Keep the machines of the platform healthy without entering each one.

## Trigger

The operator asks their agent for maintenance, or an approved schedule arrives.

## Preconditions

The machine is enrolled and its own policy allows the recipe.

## Main Flow

1. The operator chooses a recipe and a machine.
2. The machine says what the recipe would change now, what it keeps and why.
3. The operator approves the version, its limits and, if they want, a schedule.
4. The machine runs the recipe and reports what it observed.
5. The operator reads the record of each run.

## Alternative Flows

- The operator runs it once and gives no schedule.
- The operator withdraws the approval: the next run does not start.
- There is nothing to do: the run is recorded and nobody is told.

## Failure Conditions

- The machine is not available: the run is recorded as missed and is not done twice when it returns.
- The recipe changed since the approval: it does not run and waits for the operator.
- Someone else asks: it is refused.

## Postconditions

Only what the recipe states has changed, and there is a record of it.
