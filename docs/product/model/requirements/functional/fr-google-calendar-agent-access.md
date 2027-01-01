---
id: FR-GOOGLE-CALENDAR-AGENT-ACCESS
type: functional-requirement
title: Read imported Google calendars with local agents
status: active
derived-from:
  - UC-CALENDAR-CONNECT-GOOGLE
  - BR-CALENDAR-SHARED-EXTERNAL-ENTRIES
verification:
  - scenario-ref: SB-GOOGLE-CALENDAR-AGENT-EXCLUSION
---

## Requirement

Agents MUST read already synchronized Google Calendar entries alongside Outlook under BR-CALENDAR-SHARED-EXTERNAL-ENTRIES. Own-day questions cover all connected accounts; other people retain the existing busy-time disclosure. Report failed calendars from either provider. Google entries and refresh status MUST only reach the configured local model. Hosted runs MUST exclude them and explain the exclusion. No new Google API or MCP is required.

## Rationale

Owner decision, 1 January 2027, explicitly approved in the F-google task: use existing imports with Outlook's conversational disclosure and local-only processing.
