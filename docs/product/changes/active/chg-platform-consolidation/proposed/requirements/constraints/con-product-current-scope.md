---
id: CON-PRODUCT-CURRENT-SCOPE
type: constraint
title: DomusMind coordinates household people, work, time and managed things
status: active
uses-terms:
- TERM-HOUSEHOLD
- TERM-EXTERNAL-CALENDAR-ENTRY
- TERM-CALENDAR-SUBSCRIPTION
- TERM-ASSISTANT-PROVIDER-TARGET
- TERM-ASSET
- TERM-TELEGRAM-FAMILY-GROUP
---

## Constraint

DomusMind is an intelligent family platform, developed in one monorepo with household, agent and knowledge subsystems. Its scope includes governed integrations/files, living memory, node capabilities, telemetry and recovery. Existing day-to-day Agenda, Lists, Tasks, Routines, meals, Assets and authorized originals remain useful while the platform evolves. Research and development are compatible secondary scopes; this does not approve finance/property-management or every historical roadmap idea.

## Rationale

The owner selected consolidation in #442 to reduce coordination and household effort. Product scope, repository organization and runtime topology are separate decisions.

## Consequences

One authoritative model and coherent root/subsystem guidance replace separate product planning. Exact process boundaries, messaging/broker, layout, database allocation and production packaging remain reviewed decisions. Current source/deployment gaps remain visible; authoring this proposal applies no baseline.
