---
id: BC-AGENTS
type: bounded-context
title: "Agents"
status: draft
---

## Responsibility

Owns agent identity, permissions, instructions and skills, the work agents do, the triggers that start it, standing permissions, and stopping and starting agents.

## Language

An **agent** acts under a **named agent grant** or an admitted request. An **agent skill** is a reusable method with versions. A **work trigger** starts a job. A **family agent** works for everyone and a **personal agent** for one member. A **standing permission** lets agents make one small kind of change without asking.

## Boundaries

- Owns no household record, membership or document permission. Household areas decide every household read and change.
- Family publications stay under BR-TELEGRAM-JOB-POLICY. Work triggers here cover operator work. The owner of a personal agent decides when it works, under BR-PERSONAL-AGENT-LIMITS.
- Host addresses, credentials and secrets are kept by the private infrastructure authority and never appear in definitions, prompts or results.
- Software-development agents use separate permissions and are outside this context.

## External Relationships

- Chats admits requests and delivers results to the conversation that asked.
- Knowledge and memory supplies permitted passages, remembered facts and memory.
