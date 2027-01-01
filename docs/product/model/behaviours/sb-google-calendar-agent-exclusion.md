---
id: SB-GOOGLE-CALENDAR-AGENT-EXCLUSION
type: structured-behaviour
title: Imported Google calendars join local agent answers
status: active
illustrates:
  - BR-CALENDAR-SHARED-EXTERNAL-ENTRIES
given:
  - A member has connected a Google calendar and marked it personal-only
  - The Google calendar has an event today and its latest refresh failed
  - An Outlook calendar marked personal-only also has an event today and its latest refresh failed
when: The member opens the web Agenda and then asks about their own day in Chats, privately with the bot and in the Telegram group
then:
  - The web Agenda shows the Google event with its existing source and freshness information
  - With the configured local model Chats and the private bot conversation include both eligible events and report the failed calendars
  - The group sees neither personal-only event nor any notice about those calendars
  - Other people’s shared entries appear only as busy time and their personal-only calendars stay hidden
  - A hosted run excludes Google entries and status and explains the local-only restriction
  - Other Google Calendar settings and web Agenda behavior remain unchanged
---

## Intent

Read existing Google imports with local processing and the same conversational disclosure as Outlook.

## Boundaries

This applies to agent context and answers, including a private agent conversation and a Telegram household answer. It does not change web Agenda display or current Outlook privacy rules.
