---
id: CON-PRODUCT-CURRENT-SCOPE
type: constraint
title: "DomusMind is one family platform for people, time, work, things and paperwork"
status: active
uses-terms:
  - TERM-HOUSEHOLD
  - TERM-EXTERNAL-CALENDAR-ENTRY
  - TERM-CALENDAR-SUBSCRIPTION
  - TERM-ASSISTANT-PROVIDER-TARGET
  - TERM-ASSET
  - TERM-TELEGRAM-FAMILY-GROUP
provenance:
  source: Current accepted model; proposed scope extension in CHG-HOUSEHOLD-ASSETS-001
  confidence: medium
  recovered-from: documentation
---

## Constraint

DomusMind is an intelligent family platform that reduces the mental load of running a household. Household modules, specialist agents and a knowledge engine work as one product.

The product covers:

- the household, its people and Areas of responsibility;
- Plans, the Agenda, Outlook and Google external calendars, read-only calendar subscriptions and dated family timeline notes;
- Tasks, Routines and shared Lists;
- meal planning and recipes;
- private, on-demand review of a member’s authorized Gmail accounts;
- household-managed things and their obligations, documents, references and history;
- household documents: answers that cite the page, from the files that the family keeps and shares in the configured family storage;
- one manager-paired closed Telegram family group per household, where members ask questions, decide supported household changes and receive reminders, notices and publications;
- other private Telegram conversations between members of the household and the DomusMind bot, such as one for the parents;
- Chats: private conversations between a member and the household's agents, in the web app, where managers can read a child's conversations;
- specialist agents that interpret requests and work with current, authorized household information;
- agent memory, instructions and skills, each with an owner, a history and explicit limits;
- integrations, homes and platform nodes, observed within explicit permission and changed only as an accepted artifact allows.

This list sets boundaries and grants no behaviour. Household documents, agent memory, skills, integrations, home readings and nodes do only what their own accepted artifacts define.

Agenda keeps its household and member scopes and its Day, Week and Month views.

Chats is not messaging between people and not a place for personal notes.

Outside the current product:

- finance as a full finance platform, accounting, budgeting, banking or depreciation;
- property-management workflows, real-estate operations and stock or inventory automation;
- generic or enterprise document management;
- pets as a separate operational area (pets exist only within the household's people);
- household changes that no person decided;
- control of infrastructure and of home devices beyond what an accepted artifact allows;
- third-party assistants acting on household data, until a separate Product Change defines it;
- calendar write-back and a large integration catalogue;
- complex multi-tenant concerns as a primary driver.

Research and software development may use the same platform. They have their own owners and permissions, and they are not household goals.

## Rationale

One person should not have to remember everything or operate several tools to run a home. The owner selected one DomusMind platform in issue #442 to reduce that effort. What the product covers, how the source is organised and how it is deployed are separate decisions.

## Consequences

- Outlook and Google Calendar imports remain pull-only and do not write plans back to the provider (CON-CALENDAR-OUTLOOK-PULL-ONLY).
- A calendar subscription is a separate, outbound read-only projection.
- Production sign-in uses the operator-configured OIDC provider (CON-PRODUCTION-OIDC-SIGN-IN).
- Every Telegram conversation requires that all its people are known, linked members. It never receives what one of them may not read, or anything from another conversation, except remembered facts, as BR-REMEMBERED-FACTS allows.
- Public claims describe only behaviour that is delivered and verified.
