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

Household records (Plans, Tasks, Routines, List Items and Area ownership) come into existence through an explicit household decision. Assistant capabilities follow the household's existing structure and rules.

Public claims must not promise AI capabilities the product cannot deliver.

In web Chats, the assistant responds only after explicit `@dm` invocation and uses information the invoking member may access. For a supported action request, it may ask clarifying questions and stage a proposal in Inbox. It cannot directly invoke a household domain command. Each resulting record requires explicit Inbox approval and the owning area's authorization and validation. Assistant proposals are not created from private Chat content.

In the paired Telegram family group, eligible original text messages with an actual mention of that bot anywhere may receive an authorized group-visible answer. A separately enabled job may initiate a read-only publication under explicit producer, scope, audience and timing authority. Both paths recheck closed audience and integration grants. Telegram action requests direct the person to authenticated Inbox capture; no group message, pairing or schedule approves household changes. Transport retries reuse the produced result and cannot repeat inference or domain actions.

## Rationale

Trust in a shared household system depends on the household recognizing every item as something someone decided. The product's value is shared clarity and visible responsibility.

## Consequences

- Tasks are created explicitly and never from plans or meals automatically; imported external calendar entries never become plans; list items never become tasks; routines are shown, not turned into tasks.
- AI-assisted interpretation may propose Plan creation or updates, Tasks, Plan reminders, Timeline Notes and List Item additions or updates through Inbox, but every household record still requires a person's explicit decision.
- Chats answers are grounded in authorized information and does not write to domain records; action proposals require Inbox review.
- Provider routing is ordered, visible and limited to retryable provider failures; no fallback conceals a valid answer or an authorization or domain-validation result.
- Shopping lists generated from meal plans happen only when the household asks for them.
