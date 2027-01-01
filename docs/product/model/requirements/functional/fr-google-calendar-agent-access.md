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

Agents MUST read already synchronized Google Calendar entries alongside Outlook under BR-CALENDAR-SHARED-EXTERNAL-ENTRIES. Own-day questions in Chats and verified private bot conversations cover all the requester’s accounts. Telegram groups see only household-shared calendars, even on an own-day question. Other people’s shared entries appear as busy time. Report failed calendars from either provider only within the same audience. Google entries and refresh status MUST only reach the configured local model. Hosted runs MUST exclude them and explain the exclusion. No new Google API or MCP is required.

## Rationale

Owner decision, 1 January 2027, explicitly approved in the F-google task: use existing imports with Outlook's conversational disclosure and local-only processing.
