---
id: UC-STOP-AGENTS
type: use-case
title: "Stop the agents and start them again"
status: draft
primary-actor: ACT-HOUSEHOLD-MEMBER
supporting-actors:
  - ACT-AGENT-WORKLOAD
bounded-context: BC-AGENTS
governed-by:
  - BR-STOPPING-AGENTS
uses-terms:
  - TERM-FAMILY-AGENT
  - TERM-PERSONAL-AGENT
---

## Goal

Make the agents stop now, whatever they are doing.

## Trigger

An adult writes "Owl, stop everything" or uses the web app.

## Preconditions

The member is an adult of the household.

## Main Flow

1. The adult asks to stop all agents or one.
2. They stop at once, and DomusMind says what still works. If the operator has agents of their own, Owl asks whether to stop them too.
3. Later, a household manager starts them again.
4. In each conversation, Owl says what was left unfinished there and waits.

## Alternative Flows

- Only one agent is stopped: Owl says that its part is not available and answers the rest.

## Failure Conditions

- A child asks to stop the family agents: nothing stops, and they are told that an adult can do it.
- An adult who is not a manager tries to start them: they stay stopped.
- The platform restarts: they stay stopped.

## Postconditions

No agent acts. What is remembered did not change.
