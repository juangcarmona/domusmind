---
id: UC-FAMILY-CAPABILITY-JOURNEY
type: use-case
title: Complete Telegram journeys for household capabilities
status: draft
primary-actor: ACT-HOUSEHOLD-MEMBER
---

## Goal

Expose useful household capabilities as complete conversational journeys, with explicit differences between implemented, admitted, verified and proposed operations.

## Trigger

The authorized actor explicitly requests the capability or starts the reviewed workflow.

## Preconditions

The relevant identity, audience, purpose, current revision and operation permissions are valid. Missing product decisions remain unresolved.

## Main Flow

1. Alternate Christmas and weekly shopping, add quantities and mark purchases; Agenda turns preserve list focus.
2. Read or change supported tasks, routines and assets through owning module commands; unsupported writes are explicit.
3. Plan a dinner, consult the menu and propose a shopping list with explicit quantities/unknowns; do not invent pantry stock, allergies or availability.
4. Maintain a capability matrix with a linked contract and evidence for each journey; one permission covers the intended shared family scope without per-resource setup.

## Alternative Flows

Clarify an ambiguous target or missing fact. Distinguish unsupported, unavailable, incomplete and denied outcomes.

## Failure Conditions

Recheck current authority before disclosure or effects. Fail without inventing success when a dependency, revision or authorization changes.

## Postconditions

Return the verified outcome and relevant references. Retain bounded recovery metadata without secrets or raw family content in telemetry.
