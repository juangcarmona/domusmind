---
id: FR-WEB-SETTINGS-SURFACE
type: functional-requirement
title: "Settings with Profile, Household and Preferences sections"
status: active
derived-from:
  - "UC-WEB-MANAGE-SETTINGS"
  - "UC-FAMILY-UPDATE-MEMBER-DETAILS"
  - "UC-FAMILY-CONFIGURE-HOUSEHOLD-SETTINGS"
  - "BR-WEB-SETTINGS-STAYS-CONFIGURATION"
verification:
  - scenario-ref: SB-WEB-SETTINGS-OPENS-ON-PROFILE
  - scenario-ref: SB-AGENDA-OUTLOOK-EXPIRED
uses-terms:
  - "TERM-MEMBER-PROFILE"
  - "TERM-HOUSEHOLD-SETTINGS"
  - "TERM-EXTERNAL-CALENDAR-CONNECTION"
provenance:
  source: "openspec/specs/web-app/spec.md (Settings Surface); docs/_legacy/00_product/surfaces/settings.md (Shell, Information Architecture, Default View, Entry Points); interview: product owner decision Q-0054 (E-0158)"
  confidence: "high"
  recovered-from: "documentation"
---

## Requirement

The product MUST offer a Settings surface, inside the standard shell, with these sections: **My profile** (the identity of the person, their calendar connections, their private calendar links and their account), **Household**, **People**, **Home connections**, **Agent operations**, **Telegram** and **About**. Settings MUST open on My profile, with the calendar connections visible without another step. It MUST be reachable from the account menu, and from the Agenda of a person whose calendar has to be connected again.

Areas are managed in their own surface. Settings MUST NOT repeat it.

## Rationale

Configuration needs a calm home of its own so that operational surfaces stay clean (observed: experience.md, Surface Roles: Settings).
