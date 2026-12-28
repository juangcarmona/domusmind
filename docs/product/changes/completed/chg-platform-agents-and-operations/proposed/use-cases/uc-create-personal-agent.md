---
id: UC-CREATE-PERSONAL-AGENT
type: use-case
title: "Create an agent of your own"
status: draft
primary-actor: ACT-HOUSEHOLD-MEMBER
supporting-actors:
  - ACT-AGENT-WORKLOAD
bounded-context: BC-AGENTS
governed-by:
  - BR-PERSONAL-AGENT-LIMITS
  - BR-AGENT-WORK-IS-GRANTED
  - BR-WEB-LOOKUP
  - BR-CHILD-INFORMATION-OPEN-TO-MANAGERS
uses-terms:
  - TERM-PERSONAL-AGENT
---

## Goal

Have help with something of your own, without anyone setting it up for you.

## Trigger

A member asks Owl in private, or uses the web app.

## Preconditions

The member is linked to the household.

## Main Flow

1. The member says what they want help with.
2. Owl proposes a name, a character, what the agent will read and do, and when it will write.
3. The member changes what they want and confirms.
4. The agent introduces itself in the private conversation and starts.
5. The member can change, stop or remove it at any time.

## Alternative Flows

- The owner is a child: they are told that their parents can see it.
- A similar family agent already does it: Owl says so first.

## Failure Conditions

- It needs something that the owner may not read or do: that part is refused, with the reason.
- The member asks for it in a group: Owl continues in private.

## Postconditions

The agent belongs to one member. Nobody else gained access to anything.
