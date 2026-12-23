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
---

## Constraint

Household changes require an explicit household decision or an independently admitted bounded policy. A member can decide within the same Telegram conversation; Inbox is not the mandatory approval surface. Ordinary family conversation does not silently become inference context. Configured agents, stored memory, JSON/YAML instructions, skills and schedules do not grant capabilities or authorize unbounded action.

## Rationale

Trust requires recognizable decisions, current authorization and verifiable outcomes without forcing a second request workflow.

## Consequences

Owning modules retain business rules, actor/audience checks, idempotency and validation. Acknowledgement is not approval/execution. Existing cross-domain creation exclusions remain effective. Automatic/publication rights, real Undo and skill activation require explicit reviewed semantics. Public claims remain grounded in qualified behavior.
