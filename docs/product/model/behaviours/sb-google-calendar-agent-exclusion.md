---
id: SB-GOOGLE-CALENDAR-AGENT-EXCLUSION
type: structured-behaviour
title: Imported Google calendars join local agent answers
status: active
illustrates:
  - BR-CALENDAR-SHARED-EXTERNAL-ENTRIES
given:
  - A member has connected a Google calendar and selected it for their personal web Agenda
  - The Google calendar has an event today and its latest refresh failed
  - An Outlook calendar has an event today
when: The member opens the web Agenda and then asks an agent about today's schedule
then:
  - The web Agenda shows the Google event with its existing source and freshness information
  - The agent answer includes the eligible Outlook event
  - With the configured local model the agent answer includes eligible own Google events from every connected account and reports the Google refresh failure
  - Other people remain visible only as busy time
  - A hosted run excludes Google entries and status and explains the local-only restriction
  - Other Google Calendar settings and web Agenda behavior remain unchanged
---

## Intent

Read existing Google imports with local processing and the same conversational disclosure as Outlook.

## Boundaries

This applies to agent context and answers, including a private agent conversation and a Telegram household answer. It does not change web Agenda display or current Outlook privacy rules.
