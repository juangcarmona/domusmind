---
id: UC-MANAGE-REMEMBERED-FACTS
type: use-case
title: "Tell an agent something once and stay in control of it"
status: draft
primary-actor: ACT-HOUSEHOLD-MEMBER
supporting-actors:
  - ACT-AGENT-WORKLOAD
bounded-context: BC-KNOWLEDGE
governed-by:
  - BR-REMEMBERED-FACTS
  - BR-MEMORY-IS-NOT-AUTHORITY
  - BR-REMOVAL-SURVIVES-RESTORE
uses-terms:
  - TERM-REMEMBERED-FACT
---

## Goal

Never have to repeat something to DomusMind, and know what it remembers.

## Trigger

A member tells an agent something useful, or asks what it knows.

## Preconditions

The member is linked, and the conversation works.

## Main Flow

1. The member says something, for example that Juanito does not like fish.
2. Owl says what it will remember and for whom, with Undo.
3. Agents use it when it matters.
4. The member asks "what do you know about Juanito?" and sees each fact, with who said it and when.
5. They correct or remove one, by talking or on the screen.

## Alternative Flows

- It is delicate: Owl remembers it only after a yes from the adult it is about, or from a household manager for a child.
- It is temporary: it ends on its date.
- It contradicts something remembered: Owl shows both and asks which one is right.
- It belongs in the Agenda or a list: Owl proposes that change instead.

## Failure Conditions

- A child tries to change a family fact that is not about them: nothing changes.
- Someone asks for something that was said in private to somebody else: Owl does not reveal that it exists.
- Agents are stopped: nothing new is remembered, and the screen still works.

## Postconditions

Every remembered fact can be seen by the people it is for, and nobody else.
