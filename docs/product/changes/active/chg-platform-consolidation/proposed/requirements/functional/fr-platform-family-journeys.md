---
id: FR-PLATFORM-FAMILY-JOURNEYS
type: functional-requirement
title: Complete low-effort family journeys through Telegram and specialists
status: draft
derived-from:
- UC-USE-FAMILY-PLATFORM
- CON-PRODUCT-CURRENT-SCOPE
verification:
- id: CASE-1
  scenario: Alternate Christmas and weekly shopping, add stated quantities, mark products bought and return one
    committed effect across retries.
- id: CASE-2
  scenario: Ask Agenda between Shopping turns without losing actor-scoped list focus; explicit targets override
    remembered context and ambiguities are clarified in chat.
- id: CASE-3
  scenario: A dinner/menu-to-shopping request distinguishes known ingredients, missing quantities and unknown stock/preferences;
    no hidden cross-domain writes.
- id: CASE-4
  scenario: Maintain an implemented/admitted/deployed/end-to-end capability matrix; preserve clear shared household
    access without repetitive per-resource setup.
---

## Requirement

The family MUST complete supported everyday requests through Telegram without the Inbox detour or a second conversation product. Preserve Agenda day/member/week/month views, shared household context, current domain authorization and clear decisions. Specialists MUST clarify uncertain time, target, quantities or conflicts instead of inventing facts or hidden writes.

## Rationale

Make Agenda, Shopping, meals, tasks, routines and assets usable through one family conversation while preserving the existing Agenda views. Tracking: [#440](https://github.com/juangcarmona/domusmind/issues/440)
