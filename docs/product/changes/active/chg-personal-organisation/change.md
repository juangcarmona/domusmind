---
id: CHG-PERSONAL-ORGANISATION
type: product-change
title: Private Gmail review and a personal Agenda across accounts
status: draft
base-revision: 'f4e1f2b3425ffb9b1f3f36d8b11a5e526939e763'
operations:
  add:
    - UC-PERSONAL-GMAIL-REVIEW
    - UC-CALENDAR-CONNECT-GOOGLE
    - FR-PERSONAL-GMAIL-REVIEW
    - FR-CALENDAR-CONNECT-GOOGLE
    - SB-PERSONAL-GMAIL-MULTIPLE-ACCOUNTS
    - SB-PERSONAL-GMAIL-PRIVATE-ACCESS
    - SB-PERSONAL-GMAIL-SENDER-FREQUENCY
    - SB-PERSONAL-GMAIL-DEDICATED-CHAT
    - SB-AGENDA-GOOGLE-AND-OUTLOOK
  modify:
    - BC-CALENDAR
    - FR-CALENDAR-CONFIGURE-EXTERNAL-CALENDAR
    - FR-WEB-CALENDAR-CONNECTIONS-SECTION
    - UC-CALENDAR-CONFIGURE-EXTERNAL-CALENDAR
    - CON-CALENDAR-OUTLOOK-PULL-ONLY
    - CON-PRODUCT-CURRENT-SCOPE
    - BR-CALENDAR-SHARED-EXTERNAL-ENTRIES
  remove: []
---

## Problem

A member checks multiple mailboxes for messages requiring attention and multiple calendars to see what they have committed to. Agenda can import Outlook calendars. The accepted product has no Google Calendar import or private mailbox review.

## Intended Product Outcome

An adult member can create a dedicated private chat with their own agent in DomusMind web and in Telegram. Every message the member sends in that chat goes to the selected agent. The agent answers questions across the full message history of all enabled and authorized accounts. Gmail is the first provider. The member can search and summarize email, ask who writes and how often over a given period, and follow links to original messages or threads. The pilot processes mail using the configured local model. Their personal Agenda combines selected Google and Outlook calendars, with the source and availability of each connection visible. For each calendar the owner chooses whether to include it and whether the household may see it, subject to the existing calendar detail and privacy rules. Each Google account can grant mail and calendar access independently.

## Rationale

Reviewing mail and time commitments together reduces repeated checks and missed messages. Issues [#575](https://github.com/juangcarmona/domusmind/issues/575) and [#688](https://github.com/juangcarmona/domusmind/issues/688) capture the broader goal and this first slice.

## Affected Product Areas

Personal Agenda, external calendar connections, member settings, private conversations and agent authority.

## Open Questions

- Default for review: use the existing private chat retention rules for the user’s messages and the agent’s summaries with source links. Keep only the minimum content needed to answer, with no separate mailbox copy or stored raw excerpts. On disconnect, keep prior summaries and links under ordinary chat retention and stop new access. Does this default fit the retention and deletion rules for both surfaces?
- What freshness must Agenda promise for Google Calendar, and how should a partial result be presented?

## Product Acceptance

- In dedicated chats on web and Telegram the member can send successive messages without naming the agent again. The selected personal agent answers each message in that chat.
- From their personal chat the member can search by sender or content across three Gmail accounts and follow links to original threads. They can ask how often a sender wrote during a specified period and see the period, account coverage and any incomplete counts.
- The member asks “¿Qué compromisos he adquirido esta semana?”, “¿Hay algún email urgente esta semana?” and “¿Me contestó Gema con lo del seguro?”. The answers link to supporting messages or threads and distinguish uncertainty from an answer based on complete coverage.
- Managed child accounts cannot connect Google for this first release or request mailbox review.
- One failed or revoked mailbox is identified independently. Other authorized sources remain usable. A group or different member receives no mail or connection details.
- Selected calendars from three Google accounts and Outlook appear in the member's Agenda, with source attribution and stale or unavailable connections indicated.
- The member can disconnect each capability independently and no new provider access occurs for that capability.

## Out of Scope

The first slice excludes managed child accounts, reading or analysing attachments, external model processing, scheduled daily review, Outlook mail, mailbox writes, calendar write-back and creating or updating Agenda entries from email. The broader delivery remains in issue #575.
