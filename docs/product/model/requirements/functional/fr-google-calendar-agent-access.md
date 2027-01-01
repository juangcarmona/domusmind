---
id: FR-GOOGLE-CALENDAR-AGENT-ACCESS
type: functional-requirement
title: Keep Google Calendar imports out of agent context
status: active
derived-from:
  - UC-CALENDAR-CONNECT-GOOGLE
  - BR-CALENDAR-SHARED-EXTERNAL-ENTRIES
verification:
  - scenario-ref: SB-GOOGLE-CALENDAR-AGENT-EXCLUSION
---

## Requirement

Imported Google Calendar entries and their refresh status MUST NOT be included in any agent context or answer. Google Calendar entries remain available in the web Agenda according to the owner's sharing choices. Any future agent access to Google Calendar data MUST use Google's official Calendar MCP and be defined by an accepted product decision. This requirement does not change current Outlook access.

## Rationale

The web import and agent access have different provider requirements and audiences. Keeping the REST-imported data out of agent context preserves the web Agenda while respecting the boundary on data consulted by an AI.
