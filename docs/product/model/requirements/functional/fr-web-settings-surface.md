---
id: FR-WEB-SETTINGS-SURFACE
type: functional-requirement
title: "Settings split into My account and Family settings"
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

The product MUST offer Settings, inside the standard shell, as two entries of the account menu:

| Entry | Sections |
|---|---|
| **My account** | Profile (who the person is, which they can edit there), Calendars (their connections and their private links) Gmail (their own mailbox connections, for adults only) and Access (their account) |
| **Family settings** | Household, People, Telegram, Storage and Models in use |

My account MUST show the calendar connections in one step, and a person whose calendar has to be connected again MUST reach them directly from their Agenda. Storage is shown only to household managers. Each section keeps the permissions of the use case that owns it.

The version of the product is in About, a separate entry of the account menu.

Settings MUST NOT repeat another surface. Areas are managed in Areas, the homes and their devices in Homes, and what only the platform operator can do in Administration (FR-WEB-ADMINISTRATION-SURFACE).

The list of devices that a manager reviews or restricts is in the management of each home, opened from Homes. Rules that place it in Settings mean that page.

## Rationale

Configuration needs a calm home of its own so that operational surfaces stay clean (observed: experience.md, Surface Roles: Settings). Two entries say who a change affects: only me, or the whole family.
