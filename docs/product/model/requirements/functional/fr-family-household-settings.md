---
id: FR-FAMILY-HOUSEHOLD-SETTINGS
type: functional-requirement
title: "Configure household-wide settings"
status: active
derived-from:
  - UC-FAMILY-CONFIGURE-HOUSEHOLD-SETTINGS
  - BR-FAMILY-MANAGERS-ADMINISTER
verification:
  - scenario-ref: "SB-FAMILY-SETTINGS-FOR-EVERYONE"
  - scenario-ref: "SB-FAMILY-SETTINGS-NON-MANAGER-REJECTED"
  - scenario-ref: "SB-FAMILY-HOUSEHOLD-ICON"
  - scenario: "A manager sets the household timezone; asset due dates use it consistently for members in other device timezones, and a non-manager cannot change it"
uses-terms:
  - TERM-HOUSEHOLD-SETTINGS
provenance:
  source: "src/backend/DomusMind.Domain/Family/Family.cs (UpdateSettings); openspec/specs/family/spec.md (NOTE N2); interview: product owner decision Q-0025 (E-0158); CHG-HOUSEHOLD-ASSETS-001 owner refinement (household timezone)"
  confidence: high
  recovered-from: observation
---

## Requirement

The product MUST let a manager set the household's name, optional icon, primary language, first day of week, date format, timezone and quiet hours, applied to everyone in the household, and MUST reject such a change from a person who is not a manager. The browser tab and the header of the app MUST show the icon, or the initials of the household when it has none. The name, language, first day of week and date format are current product (decided: Q-0025; observed: src/backend/DomusMind.Domain/Family/Family.cs, UpdateSettings). The configured household timezone MUST be a valid named IANA zone owned by the household and MUST govern household-local due dates and assistant agenda dates independently of member device, server or connector timezone. A missing timezone MUST prevent relative-date assistant answers; no default is silently selected.

## Rationale

Weeks and dates must look the same for everyone in the home; other areas depend on the first day of week.
