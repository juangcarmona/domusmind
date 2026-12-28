---
id: CHG-SHARED-FAMILY-AGENDA
type: product-change
title: Clarify the shared family Agenda
status: draft
base-revision: 'af5f9e22368d4c0ad1cd1e8bd7346d4760addec9'
operations:
  add:
    - BR-CALENDAR-SHARED-EXTERNAL-ENTRIES
    - SB-AGENDA-HOUSEHOLD-SHARED-EXTERNAL
    - SB-AGENDA-REDUCED-WORK-ENTRY
    - SB-AGENDA-OUTLOOK-PRIVATE-BUSY
  modify:
    - ACT-HOUSEHOLD-MEMBER
    - TERM-AGENDA
    - TERM-AGENDA-SCOPE
    - TERM-HOUSEHOLD-TIMELINE
    - TERM-EXTERNAL-CALENDAR-ENTRY
    - JRN-PRODUCT-WHAT-MATTERS-TODAY
    - JRN-CALENDAR-BRING-OUTLOOK-INTO-AGENDA
    - UC-CHAT-ASK-ASSISTANT
    - SB-AGENDA-EXTERNAL-SHOWN-AS-BUSY
    - SB-AGENDA-HOUSEHOLD-ALL-SOURCES
    - BR-TELEGRAM-CLOSED-AUDIENCE
    - BR-TELEGRAM-CONVERSATIONS
    - UC-CALENDAR-CONFIGURE-EXTERNAL-CALENDAR
    - FR-CALENDAR-CONFIGURE-EXTERNAL-CALENDAR
    - TERM-EXTERNAL-CALENDAR-FEED
    - BR-CALENDAR-MEMBER-MANAGES-OWN-CONNECTIONS
    - BR-CHILD-INFORMATION-OPEN-TO-MANAGERS
    - FR-CALENDAR-MANAGER-CONNECTION-SUMMARY
    - FR-AGENDA-INSPECT-ENTRY
    - FR-AGENDA-HOUSEHOLD-TIMELINE
    - FR-AGENDA-HOUSEHOLD-DAY-BOARD
    - FR-AGENDA-WEEK-VIEW
    - FR-AGENDA-MONTH-VIEW
    - FR-AGENDA-MEMBER-DAY-TIMELINE
    - FR-AGENDA-MEMBER-AGENDA
    - FR-AGENDA-EXTERNAL-ENTRY-PRESENTATION
    - FR-TELEGRAM-REPLY
    - UC-CALENDAR-REVIEW-HOUSEHOLD-CONNECTION-STATUS
    - UC-AGENDA-INSPECT-ENTRY
    - UC-AGENDA-VIEW-HOUSEHOLD-AGENDA
    - UC-AGENDA-VIEW-MEMBER-AGENDA
  remove:
    - BR-CALENDAR-EXTERNAL-ENTRIES-OWNER-SCOPE-ONLY
    - SB-AGENDA-HOUSEHOLD-EXCLUDES-EXTERNAL
---

## Problem

The Agenda exists to give a family a useful shared view of its time. The owner clarified on 28 December 2026 that sharing family calendars is fundamental to that purpose. The current definition instead says that imported calendar entries never appear in Household scope and are visible only to their owner, with an exception for managers reading a child's entries. This was recovered from older calendar specifications and does not express the owner's clarified intent. Issue #563 repeats the exclusion as acceptance criteria.

The same restriction is repeated in business rules, use cases, requirements, behaviours and OpenSpec. It also affects conversational answers, but the owner's clarification of the web Agenda does not by itself settle disclosure in every conversation or scheduled publication. The shared weekly-grid handler currently collects imported entries for household members. Neither the handler nor an older specification alone establishes the intended authorization policy.

## Intended Product Outcome

DomusMind gives the family a shared Agenda that brings together the commitments needed to coordinate family life, including relevant events from connected calendars. In general, family members see each other’s entries with their details. Some entries need a reduced-detail representation: the owner gave a work appointment shown as “Work” as an example. Household and Member scopes and the Day, Week and Month modes remain useful and consistent. Imported entries remain identifiable and read-only; a connected account does not grant another person authority to manage that connection.

The accepted definition must make visibility and access explicit for each audience and surface. Each member chooses a sharing-detail default for each connected calendar and may override it for an individual event. Provider-marked private events are shown as “Busy” with the time. The shared-by-default direction does not settle whether every channel may disclose the same information. Decisions not yet made are listed below rather than inferred from the current implementation.

## Rationale

A shared family picture is a central product outcome. A rule recovered from earlier specifications must not silently override an owner's clarified intent. Conversely, showing information in a family view and granting access to a connected account are separate decisions.

## Affected Product Areas

- Agenda: Household and Member scopes; Day, Week and Month modes; external entries, source labels, details and selected calendars.
- Calendar and Family: ownership of connections, authorization of views and imported-entry details, and the shared weekly grid and timeline.
- Conversations: private Chats, the family Telegram group, other Telegram conversations and scheduled summaries, where the audience and disclosure rules may differ.
- Delivery evidence: OpenSpec scenarios, architecture claims, server-side authorization, UI and API callers, and regression tests must be reconciled with the approved product outcome. This change does not itself alter those consumers.

Known product artifacts requiring review include BR-CALENDAR-EXTERNAL-ENTRIES-OWNER-SCOPE-ONLY, UC-AGENDA-VIEW-HOUSEHOLD-AGENDA, UC-AGENDA-VIEW-MEMBER-AGENDA, FR-AGENDA-HOUSEHOLD-TIMELINE, FR-AGENDA-MEMBER-AGENDA, SB-AGENDA-HOUSEHOLD-ALL-SOURCES and SB-AGENDA-HOUSEHOLD-EXCLUDES-EXTERNAL. Their relationships and the Telegram and Chat consumers are proposed together. The existing conversational disclosure rules are retained provisionally until their audience is decided. Preserve unaffected Agenda behaviour. The identifiers that explicitly say owner-only or exclude external entries must not remain as misleading names for a shared rule; assess replacement and every incoming relationship through ProductShape, without silently reusing them for a different meaning.

The downstream reconciliation includes `openspec/specs/calendar/spec.md`, `openspec/specs/web-app/spec.md`, `openspec/specs/telegram/spec.md` where the approved channel decisions require it, the household member description in `docs/architecture/03-context-and-scope/README.md`, and the Calendar and Family claims in `docs/architecture/11-risks-and-technical-debt/README.md`. Assess the server query handlers `GetWeeklyGrid`, `GetHouseholdTimeline`, `GetMemberAgenda` and `GetExternalCalendarEntry`, the Agenda web callers and caches, and the corresponding API, handler and browser tests. Document and test actual behaviour; do not mark a current citation as proof that its meaning matches product intent. The draft validation reports ProductShape relationship-impact warnings (PRODUCT029); review each applicable impact before approval rather than treating a zero-error result as acceptance. A broad OpenSpec scan also reports existing stale citations (PRODUCT061) in archived changes; distinguish historical evidence from current specifications and do not rewrite archives merely to silence a warning.

## Open Questions

- Which fields and audiences do a member’s reduced-detail choices affect, beyond the shared Agenda examples?
- What can parents and other household members see of a child's imported entries, and how is the child's access or disclosure explained?
- For a private conversation, the family group, other conversations and scheduled summaries, which calendar entries and details may be used or sent to each audience? Is busy-only ever desired?
- How do selected feeds and a later change or withdrawal of sharing affect each surface?
- How are already imported events handled while provider privacy is unknown, preserving existing calendar data and avoiding disclosure until the privacy decision is established? Microsoft Graph delta returns changes after the initial synchronization, so existing unmodified events need an explicit metadata backfill; see [event delta](https://learn.microsoft.com/graph/api/event-delta).

## Owner Decisions

On 28 December 2026 the owner approved choosing a sharing-detail default per connected calendar with individual-event overrides. An event shown with reduced detail may display “Work” and its time without disclosing its original title or other sensitive details. Events marked private by Outlook are represented as “Busy” and their time. These choices do not modify the provider event. The interface and the audiences beyond the shared Agenda remain to be resolved.

## Product Acceptance

- A reviewer can tell from the product rules and concrete examples what an adult, a child and a household manager can see in the shared and individual Agenda without relying on code or a legacy specification.
- Household and Member views in Day, Week and Month retain the family coordination experience and consistently reflect the approved visibility decisions.
- Calendar defaults and event overrides persist across provider synchronization. Rollout preserves existing imported data and establishes a safe treatment for provider privacy that has not yet been imported.
- The definition distinguishes read access, visibility of event details, connection management and provider write access.
- The definition states what each conversational or scheduled audience can receive, or records that decision as unresolved; it does not silently transfer web visibility to another audience.
- A traceable follow-up reconciles the owning OpenSpec scenarios, architecture statements, affected handlers and API/UI callers, and tests positive and negative access cases against the accepted rules.
- Issue #563 is reassessed against the accepted rules; its current exclusion is not treated as an implementation instruction.

## Out of Scope

This draft does not itself apply the proposed definition, implement or deploy it, change the existing Agenda views or source calendars, or approve disclosure rules. Reconciliation of handlers, callers, specifications and tests is required delivery work after product decisions are accepted.
