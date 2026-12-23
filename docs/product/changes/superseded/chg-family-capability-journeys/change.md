---
id: CHG-FAMILY-CAPABILITY-JOURNEYS
type: product-change
title: Complete Telegram journeys for household capabilities
status: superseded
base-revision: 8be6fe2179b632d83319d50cb1af649efc93f972
operations:
  add:
  - UC-FAMILY-CAPABILITY-JOURNEY
  - FR-FAMILY-CAPABILITY-JOURNEYS
  modify: []
  remove: []
---

## Problem

Expose useful household capabilities as complete conversational journeys, with explicit differences between implemented, admitted, verified and proposed operations. The current release does not establish this complete outcome.

## Intended Product Outcome

Expose useful household capabilities as complete conversational journeys, with explicit differences between implemented, admitted, verified and proposed operations.

## Rationale

Deliver a complete, verifiable user journey while keeping ownership and current authority explicit.

## Affected Product Areas

See the proposed use case and requirement. Tracking: <https://github.com/juangcarmona/domusmind/issues/440>.

## Open Questions

- Prioritize the next unsupported journey; confirmation and conflict behavior must follow the actual operation.

## Product Acceptance

- Alternate Christmas and weekly shopping, add quantities and mark purchases; Agenda turns preserve list focus.
- Read or change supported tasks, routines and assets through owning module commands; unsupported writes are explicit.
- Plan a dinner, consult the menu and propose a shopping list with explicit quantities/unknowns; do not invent pantry stock, allergies or availability.
- Maintain a capability matrix with a linked contract and evidence for each journey; one permission covers the intended shared family scope without per-resource setup.

## Out of Scope

Implicit product apply, runtime activation, expanded grants and unrelated module rewrites. This change records proposed behavior; tests of earlier slices do not qualify the new scope.

## Consolidated planning

The owner selected one DomusMind platform and monorepo in [#442](https://github.com/juangcarmona/domusmind/issues/442). CHG-PLATFORM-CONSOLIDATION and its source map preserve and refine this proposal. Supersession does not mean every historical idea is accepted, implemented or removed from the current product.
