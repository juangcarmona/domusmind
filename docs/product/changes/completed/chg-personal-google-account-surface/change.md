---
id: CHG-PERSONAL-GOOGLE-ACCOUNT-SURFACE
type: product-change
title: Keep personal Google connections in My account
status: applied
base-revision: b9ab1e50901cff4824d4ed48b321f761d388f80e
operations:
  add: []
  modify:
    - FR-WEB-CALENDAR-CONNECTIONS-SECTION
    - FR-WEB-SETTINGS-SURFACE
  remove: []
---

## Problem

PR #693 restored obsolete Settings / Profile wording and placed adult-only Gmail connections in Calendars for every member.

## Intended Product Outcome

Calendar connections remain in My account. Gmail connections have their own section in My account, visible only to the current adult member.

## Rationale

The owner requested the PR #693 corrections from the review handover on 1 January 2027. CHG-WEB-STRUCTURE owns the My account destination. FR-PERSONAL-GMAIL-REVIEW already limits mailbox connections to adults.

## Affected Product Areas

My account calendar and Gmail connection surfaces.

## Open Questions

None within this correction. Initial calendar sharing and delivery of Telegram mail remain separate owner decisions.

## Product Acceptance

Calendar management uses My account wording. An adult can open Gmail directly without entering Calendars. A child or an unresolved member cannot see or mount mailbox connections.

## Out of Scope

Calendar sharing defaults, mail review permissions, Telegram mail delivery, merging and deployment.
