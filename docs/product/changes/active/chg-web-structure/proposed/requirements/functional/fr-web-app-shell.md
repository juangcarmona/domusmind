---
id: FR-WEB-APP-SHELL
type: functional-requirement
title: "One persistent shell for every surface"
status: active
derived-from:
  - "UC-WEB-MOVE-BETWEEN-SURFACES"
  - "CON-PRODUCT-SEPARATE-AXES"
verification:
  - scenario-ref: "SB-WEB-NAVIGATE-AGENDA-TO-LISTS"
  - scenario-ref: "SB-WEB-PHONE-NAVIGATION"
  - scenario-ref: "SB-WEB-OLD-ADDRESS"
uses-terms:
  - "TERM-AGENDA"
  - "TERM-LIST"
  - "TERM-AREA"
  - "TERM-MEAL-PLAN"
  - "TERM-TASK"
provenance:
  source: "openspec/specs/web-app/spec.md (Purpose, App Shell and Navigation, Notes); docs/_legacy/00_product/surface-system.md (Shell Model, Layout Grammar, Summary); interview: product owner decision Q-0051 (E-0158); interview: product owner decision Q-0052 (E-0158)"
  confidence: "high"
  recovered-from: "documentation"
---

## Requirement

The web app MUST present one persistent shell on every surface: a navigation giving access to each primary surface with the current one marked, a compact page header, the main content area and an optional contextual detail panel. On mobile the navigation MUST collapse into a compact pattern, content MUST fill the screen and contextual detail MUST appear as a bottom sheet or pushed section (observed: openspec/specs/web-app/spec.md, App Shell and Navigation; docs/_legacy/00_product/surface-system.md, Shell Model). All surfaces MUST share the same layout, visual tone and interaction model so the product feels like one system (observed: openspec/specs/web-app/spec.md, Purpose).

The navigation MUST show these surfaces in this order, on desktop and on a phone:

- without a heading: Agenda and Chats
- **Family**: Lists, Meals and Areas
- **Home and documents**: Homes, Inventory and, where the household has them, Documents

Agents is a section of Chats, and Recipes is a section of Meals. The cameras of a home are shown in that home, not in Chats.

The account menu gives access to My account, Family settings, Administration (only for the platform operator) and About. An address that worked before a surface moved MUST lead to its new place. There is no dedicated Tasks surface: tasks live in the Agenda and in Areas (observed: openspec/specs/web-app/spec.md, Notes: Tasks surface; decided: Q-0052).

## Rationale

Households should not have to coordinate across separate tools or screens that feel unrelated (observed: web-app spec, Purpose). The menu follows what people do: first what they open every day, then what the family organises, then what it has and keeps. Agenda and Chats mix shared and private content, so the menu has no separate family and personal spaces.
