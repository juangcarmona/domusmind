---
id: CON-PRODUCT-NON-GOALS
type: constraint
title: "What DomusMind deliberately is not"
status: active
uses-terms:
  - "TERM-TASK"
  - "TERM-PLAN"
  - "TERM-LIST"
  - TERM-TELEGRAM-FAMILY-GROUP
provenance:
  source: "docs/_legacy/00_product/strategy.md (Non-Goals, Target Audience); docs/_legacy/00_product/experience.md (Scope Guardrails); product-owner decision for CHG-HOUSEHOLD-CHATS"
  confidence: medium
  recovered-from: documentation
---

## Constraint

DomusMind is not, and must not drift into (observed: docs/_legacy/00_product/strategy.md, Non-Goals; docs/_legacy/00_product/experience.md, Scope Guardrails):

- a generic task manager or generic productivity app;
- a traditional calendar application or a calendar-first product;
- a household-work tracker in isolation;
- a budget tool;
- a grocery app by itself;
- a general-purpose messaging product or a replacement for existing family messaging;
- a dashboard full of abstract metrics;
- an admin-heavy household manager.

Its promise is shared clarity, visible responsibility and a better operating model for the household (observed: docs/_legacy/00_product/strategy.md, Non-Goals). Telegram supports that promise: the family already talks there, so requests and decisions happen where the conversation is. Chats in the web app is for talking to the household's agents in private. It does not replace messaging between people or personal note-taking.

## Rationale

The primary audience is couples and families where one person carries the household mental load; people who only want a personal calendar, a simple list tool or generic productivity are explicitly not the target (observed: docs/_legacy/00_product/strategy.md, Target Audience, Not the Target). Using the family's existing group avoids building another messaging product.

## Consequences

- Features whose value is only personal productivity, finance or general-purpose messaging fall outside the product (inferred). Members may create personal agents for their own interests, because the owner decided it on 23 December 2026. They use the family's conversations and rules, and DomusMind adds no productivity features for them.
- The sole external messaging channel is Telegram: one paired family group per household and other private conversations among its members, all with the DomusMind bot. Other messaging integrations, outsiders, conversation mirroring beyond the last 100 messages, models that listen without a request, voice, attachments and household changes that no person decided or allowed remain outside scope. Only an accepted Household Documents rule may allow a member to save a file from a Telegram conversation.
- Surfaces stay operational: no separate routine manager, no hidden work, no metric dashboards as default composition (observed: docs/_legacy/00_product/experience.md, Scope Guardrails).
- Lists stay reusable grouped memory rather than task tracking (observed: docs/_legacy/00_product/strategy.md, Differentiators); the Lists area enforces this with its own rules.
