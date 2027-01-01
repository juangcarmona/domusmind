---
id: SB-GOOGLE-CALENDAR-AGENT-EXCLUSION
type: structured-behaviour
title: Google Calendar entries stay out of agent answers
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
  - The agent answer includes neither the Google event nor the Google refresh failure
  - Other Google Calendar settings and web Agenda behavior remain unchanged
---

## Intent

Keep the web Agenda useful while keeping Google Calendar data outside agent context.

## Boundaries

This applies to agent context and answers, including a private agent conversation and a Telegram household answer. It does not change web Agenda display or current Outlook behavior.
