---
id: CHG-PERSONAL-ORGANISATION
type: product-change
title: Private Gmail review and a personal Agenda across accounts
status: draft
base-revision: '492802506f603ead2915208a693ace34fe1a971d'
operations:
  add:
    - UC-PERSONAL-GMAIL-REVIEW
    - UC-CALENDAR-CONNECT-GOOGLE
    - FR-PERSONAL-GMAIL-REVIEW
    - FR-CALENDAR-CONNECT-GOOGLE
    - SB-PERSONAL-GMAIL-MULTIPLE-ACCOUNTS
    - SB-PERSONAL-GMAIL-PRIVATE-ACCESS
    - SB-PERSONAL-GMAIL-SENDER-FREQUENCY
    - SB-AGENDA-GOOGLE-AND-OUTLOOK
  modify:
    - CON-CALENDAR-OUTLOOK-PULL-ONLY
    - CON-PRODUCT-CURRENT-SCOPE
    - BR-CALENDAR-SHARED-EXTERNAL-ENTRIES
  remove: []
---

## Problem

A member checks multiple mailboxes for messages requiring attention and multiple calendars to see what they have committed to. Agenda can import Outlook calendars. The accepted product has no Google Calendar import or private mailbox review.

## Intended Product Outcome

A member chats with their own agent about mail across all of their connected and enabled accounts. Gmail is the first provider. The member can search content, ask who writes and how often in a given period, and follow links to original messages or threads. Their personal Agenda combines selected Google and Outlook calendars, with the source and availability of each connection visible. For each calendar the owner chooses whether to include it and whether the household may see it, subject to the existing calendar detail and privacy rules. Each Google account can grant mail and calendar access independently.

## Rationale

Reviewing mail and time commitments together reduces repeated checks and missed messages. Issues [#575](https://github.com/juangcarmona/domusmind/issues/575) and [#688](https://github.com/juangcarmona/domusmind/issues/688) capture the broader goal and this first slice.

## Affected Product Areas

Personal Agenda, external calendar connections, member settings, private conversations and agent authority.

## Open Questions

- Which additional private surfaces beyond the owner’s personal web chat are eligible, and can a managed child account participate?
- May answers containing mail excerpts be retained in conversation history, for how long, and what remains after revocation?
- Which model targets may process mailbox content and which accounts may the member enable under their provider or employer policy?
- What freshness must Agenda promise for Google Calendar, and how should a partial result be presented?

## Product Acceptance

- From their personal chat the member can search by sender or content across three Gmail accounts and follow links to original threads. They can ask how often a sender wrote during a specified period and see the period, account coverage and any incomplete counts.
- One failed or revoked mailbox is identified independently. Other authorized sources remain usable. A group or different member receives no mail or connection details.
- Selected calendars from three Google accounts and Outlook appear in the member's Agenda, with source attribution and stale or unavailable connections indicated.
- The member can disconnect each capability independently and no new provider access occurs for that capability.

## Out of Scope

Scheduled daily review, Outlook mail, mailbox writes, calendar write-back and email-derived commitments are follow-up slices under issue #575.
