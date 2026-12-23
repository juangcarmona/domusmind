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

A member may make that decision by asking in the family Telegram group or in Chats. A clear request for a small change that can be undone is itself the decision, and the product applies it at once with Undo. Anything else is shown first, and the member who asked confirms once. No second surface is required.

An assistant, agent, schedule, stored memory, instruction or skill may propose. None of them decides, and none of them can widen what the person is allowed to do.

Ordinary family conversation MUST NOT be stored, used to read household data or sent to a model. A real mention of the paired bot starts a request. Files sent to the group are ordinary conversation, unless an accepted Household Documents rule defines how their sender decides to save one.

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
