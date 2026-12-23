---
id: FR-FAMILY-CAPABILITY-JOURNEYS
type: functional-requirement
title: Complete Telegram journeys for household capabilities
status: draft
derived-from:
- UC-FAMILY-CAPABILITY-JOURNEY
verification:
- id: CASE-1
  scenario: Alternate Christmas and weekly shopping, add quantities and mark purchases; Agenda turns preserve list
    focus.
- id: CASE-2
  scenario: Read or change supported tasks, routines and assets through owning module commands; unsupported writes
    are explicit.
- id: CASE-3
  scenario: Plan a dinner, consult the menu and propose a shopping list with explicit quantities/unknowns; do not
    invent pantry stock, allergies or availability.
- id: CASE-4
  scenario: Maintain a capability matrix with a linked contract and evidence for each journey; one permission covers
    the intended shared family scope without per-resource setup.
---

## Requirement

DomusMind MUST execute admitted family operations through their owning modules and return a committed result or an explicit clarification, denial, unsupported or unavailable outcome. Multi-step work MUST disclose unresolved quantities, schedule conflicts and operation boundaries, and MUST NOT invent stock, personal preferences or permissions. A capability inventory MUST distinguish source implementation, authorization, deployed availability and end-to-end evidence.

## Rationale

Expose useful household capabilities as complete conversational journeys, with explicit differences between implemented, admitted, verified and proposed operations.
