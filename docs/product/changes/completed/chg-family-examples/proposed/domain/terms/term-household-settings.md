---
id: TERM-HOUSEHOLD-SETTINGS
type: domain-term
title: "Household Settings"
status: active
defined-in: BC-FAMILY
synonyms: []
uses-terms:
  - TERM-HOUSEHOLD
provenance:
  source: "src/backend/DomusMind.Domain/Family/Family.cs (UpdateSettings), src/backend/DomusMind.Domain/Family/Events/FamilySettingsUpdated.cs; openspec/specs/family/spec.md (NOTE N2); docs/_legacy/04_contexts/family.md (Commands: UpdateFamilySettings); interview: product owner decision Q-0025 (E-0158); CHG-HOUSEHOLD-ASSETS-001 owner refinement (household timezone)"
  confidence: high
  recovered-from: observation
---

## Definition

Preferences that belong to the household itself and shape how the product presents time and language for everyone in it: the household name, its optional icon, its primary language, its first day of week, its date format, its configured timezone and its quiet hours. These settings are owned by the household. Its explicitly configured IANA timezone is the authoritative source for household-local due dates and assistant agenda answers, rather than a member device, server or connector zone.

## Distinguish From

- Not a person's own preferences. The specs left household settings undefined (observed: openspec/specs/family/spec.md, NOTE N2); they are part of the baseline and only managers change them (decided: Q-0025).

## Usage

Other areas depend on the first day of week: the Agenda week view and meal plans start from it (inferred: meal-planning and agenda documents refer to "the household's configured first day of week"). Household Assets uses the configured timezone to interpret its local-date obligations consistently for all members; a member's device timezone and the server timezone do not change those due dates (CHG-HOUSEHOLD-ASSETS-001 owner decision).
