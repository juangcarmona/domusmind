---
id: CON-PRODUCT-NO-MAGIC-AUTOMATION
type: constraint
title: Household changes require explicit decisions
status: active
applies-to:
  - BC-FAMILY
  - BC-RESPONSIBILITIES
  - BC-CALENDAR
  - BC-TASKS
  - BC-LISTS
  - BC-MEAL-PLANNING
  - BC-CHATS
uses-terms:
  - TERM-TASK
  - TERM-PLAN
  - TERM-LIST-ITEM
  - TERM-TELEGRAM-JOB-AUTHORIZATION
provenance:
  source: docs/_legacy/00_product/strategy.md (Vision, Non-Goals); docs/_legacy/09_roadmap/roadmap.md (V3 - Intelligence and Integrations, Rule); docs/_legacy/00_product/public-site.md (Copy Guardrails); docs/_legacy/03_domain/context-map.md (Tasks from Meal Planning, Event Scheduled); product-owner decision for CHG-HOUSEHOLD-CHATS
  confidence: medium
  recovered-from: documentation
---

## Constraint

Household records (Plans, Tasks, Routines, List Items and Area ownership) come into existence or change through an explicit decision by a person who may make that change.

A member may make that decision by asking in a Telegram conversation or in Chats. A clear request for a small change that can be undone is itself the decision, and the product applies it at once with Undo. Anything else is shown first, and the member who asked confirms once. No second surface is required.

An assistant, agent, schedule, stored memory, instruction or skill may propose. None of them decides, and none of them can widen what the person is allowed to do.

Agents may post notices and proposals on their own initiative (BR-AGENT-INITIATIVE). A proposal changes nothing until a person who may make that change accepts it.

An adult may decide once for a stated small change that can be undone, so that agents make it from then on without asking (BR-STANDING-PERMISSION). The decision is still that adult's, it is visible, and any adult can withdraw it.

What people say to each other in a Telegram conversation starts nothing. DomusMind keeps only its last 100 text messages, and an agent may open them only to answer a request made there (BR-RECENT-MESSAGES). A request starts with a real mention of the bot, or with any message when only one person is in the conversation. Files sent to a conversation are treated the same way, unless an accepted Household Documents rule defines how their sender decides to save one.

A separately enabled publication may read and send an approved result. It never changes household records.

Public claims must not promise AI capabilities the product cannot deliver.

## Rationale

People trust a shared household system when they recognise every item as something someone decided. Making that decision where the request started keeps the control and removes the repeated work.

## Consequences

- Tasks are created explicitly and never from plans or meals automatically; imported external calendar entries never become plans; list items never become tasks; routines are shown, not turned into tasks.
- Shopping lists generated from meal plans happen only when the household asks for them.
- The owning area keeps its authorization and validation rules, whichever surface the decision came from.
- Provider routing is ordered, visible and limited to retryable provider failures; no fallback conceals a valid answer or an authorization or validation result.
- Repeating a message, a button press or a delivery cannot repeat a household change.
