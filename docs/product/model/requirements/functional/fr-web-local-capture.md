---
id: FR-WEB-LOCAL-CAPTURE
type: functional-requirement
title: "Create things from where you are"
status: active
derived-from:
  - "UC-AGENDA-CREATE-FROM-AGENDA"
  - "UC-LISTS-ADD-ITEM"
  - "UC-AREAS-CREATE-WORK-FROM-AREA"
  - "CON-PRODUCT-SEPARATE-AXES"
verification:
  - scenario-ref: SB-WEB-CAPTURE-STAYS-LOCAL
  - scenario-ref: SB-AGENDA-ADD-IN-CONTEXT
uses-terms:
  - "TERM-PLAN"
  - "TERM-TASK"
  - "TERM-LIST-ITEM"
  - "TERM-AREA"
provenance:
  source: "openspec/specs/web-app/spec.md (Inspector and Modal Usage, Mobile Behavior); docs/_legacy/00_product/surface-system.md (Interaction Grammar: Capture stays local)"
  confidence: "high"
  recovered-from: "documentation"
---

## Requirement

Contextual creation actions (add plan, add task, add routine, add list item) MUST stay close to the current surface and MUST NOT require navigating to a separate page; on mobile they MUST be reachable through a floating action where desktop uses a compact header action (observed: openspec/specs/web-app/spec.md, Inspector and Modal Usage, Mobile Behavior; docs/_legacy/00_product/surface-system.md, Interaction Grammar "Capture stays local").

## Rationale

Capture must stay easier than remembering (see QR-PRODUCT-CAPTURE-EASIER-THAN-REMEMBERING).
