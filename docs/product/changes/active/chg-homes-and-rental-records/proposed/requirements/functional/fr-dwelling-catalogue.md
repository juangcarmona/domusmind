---
id: FR-DWELLING-CATALOGUE
type: functional-requirement
title: "Discover and present the capabilities of each connected dwelling"
status: draft
derived-from: [UC-KEEP-DWELLING-RECORD, BR-HOME-ACCESS]
verification:
  - scenario: "Two installations have a living-room sensor and DomusMind shows which house each is in and whether its state is current."
---

## Requirement

DomusMind MUST expose the discovered rooms, devices, entities and available operations per dwelling to its manager, with classification, availability, access and support status. Authorized members and agents MUST be able to resolve targets by dwelling and consult current readings or available history. Local monitoring follows CHG-LOCAL-SURVEILLANCE. A new capability MUST be reviewed before it is usable.

## Rationale

One catalogue avoids manual re-entry and lets members and agents resolve the intended target.
