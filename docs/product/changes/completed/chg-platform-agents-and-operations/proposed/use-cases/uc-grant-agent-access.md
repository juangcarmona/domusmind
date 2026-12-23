---
id: UC-GRANT-AGENT-ACCESS
type: use-case
title: "Give an agent access and take it back"
status: draft
primary-actor: ACT-HOUSEHOLD-MEMBER
supporting-actors:
  - ACT-AGENT-WORKLOAD
bounded-context: BC-AGENTS
governed-by:
  - BR-AGENT-WORK-IS-GRANTED
uses-terms:
  - TERM-NAMED-AGENT-GRANT
---

## Goal

Let one agent use specific household information, and stay able to stop it.

## Trigger

An adult wants an agent to help with something that needs private or selected information.

## Preconditions

The person is a current adult of the household, signed in to DomusMind.

## Main Flow

1. The adult chooses the agent and sees what it does.
2. They choose the people and information it may read, from what they can read themselves, and how long the access lasts.
3. DomusMind shows the exact access and they confirm.
4. The agent reads only that. The adult can see when it was last used.
5. The adult revokes it, or it ends on its date.

## Alternative Flows

- The adult wants to change the scope: they confirm a new grant and the old one ends.

## Failure Conditions

- The person is not an adult, or chooses someone from another household: no access is created.
- The adult leaves the household or loses access: their grants stop.
- The agent asks for something outside the grant: it is refused and the adult can see that.

## Postconditions

Every access has a person who decided it, a limit and an end.
