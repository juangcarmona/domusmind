---
id: BC-AGENTS
type: bounded-context
title: "Agents and platform operation"
status: draft
---

## Responsibility

Owns agent identity, permissions, instructions and skills, the work agents do, the triggers that start it, connections to external systems and the observation of platform nodes.

## Language

An **agent** acts under a **named agent grant** or an admitted request. An **agent skill** is a reusable method with versions. A **work trigger** starts a job. An **integration connection** links an external system.

## Boundaries

- Owns no household record, membership or document permission. Household areas decide every household read and change.
- Family publications stay under BR-TELEGRAM-JOB-POLICY. Work triggers here cover operator work.
- Host addresses, credentials and secrets are kept by the private infrastructure authority and never appear in definitions, prompts or results.
- Software-development agents use separate permissions and are outside this context.

## External Relationships

- Chats admits requests and delivers results to the conversation that asked.
- Knowledge and memory supplies permitted passages and memory.
- Home Assistant keeps homes, devices, their state and their automations. This context asks it to read or act only for a member's request.
