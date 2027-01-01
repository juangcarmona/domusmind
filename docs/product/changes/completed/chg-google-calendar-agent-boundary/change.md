---
id: CHG-GOOGLE-CALENDAR-AGENT-BOUNDARY
type: product-change
title: Keep Google Calendar imports out of agent context
status: applied
base-revision: 'a9a49d38500b3371791ae68c47f561fef5eb1540'
operations:
  add:
    - FR-GOOGLE-CALENDAR-AGENT-ACCESS
    - SB-GOOGLE-CALENDAR-AGENT-EXCLUSION
  modify:
    - BR-CALENDAR-SHARED-EXTERNAL-ENTRIES
    - SB-TELEGRAM-DAY-WITH-CALENDARS
  remove: []
unaffected:
  - id: FR-AGENDA-EXTERNAL-ENTRY-PRESENTATION
    digest: sha256:007078bbe84f23b70f3937b7642d11f84ce881127f76b10651ff7ecd18c174d6
    cause: BR-CALENDAR-SHARED-EXTERNAL-ENTRIES
    relationship: derived-from
    cause-digest: sha256:f7a7865ecbf3f768eae8ea2e9996c50437819c5fe56c228e6e846137d17e4c5a
    reason: Google entries retain their current read-only labels and provider information in the web Agenda.
  - id: FR-AGENDA-HOUSEHOLD-TIMELINE
    digest: sha256:63d42626b1ae5adb59517418d3f3cf0f0d0092cf9a56602c1922256eafa2917b
    cause: BR-CALENDAR-SHARED-EXTERNAL-ENTRIES
    relationship: derived-from
    cause-digest: sha256:f7a7865ecbf3f768eae8ea2e9996c50437819c5fe56c228e6e846137d17e4c5a
    reason: Shared web Agenda behavior is unchanged.
  - id: FR-AGENDA-MEMBER-AGENDA
    digest: sha256:e38a286704259f281f9568b19b7e821dee83a4e2912049819d4fe9fc1fa1baac
    cause: BR-CALENDAR-SHARED-EXTERNAL-ENTRIES
    relationship: derived-from
    cause-digest: sha256:f7a7865ecbf3f768eae8ea2e9996c50437819c5fe56c228e6e846137d17e4c5a
    reason: Personal web Agenda behavior is unchanged, including imported Google entries.
  - id: FR-CALENDAR-CONFIGURE-EXTERNAL-CALENDAR
    digest: sha256:c7bab64d6c89114f67398182dca9e7d891664362f42a58f2647232dd7d5da9cb
    cause: BR-CALENDAR-SHARED-EXTERNAL-ENTRIES
    relationship: derived-from
    cause-digest: sha256:f7a7865ecbf3f768eae8ea2e9996c50437819c5fe56c228e6e846137d17e4c5a
    reason: Calendar selection, sharing and sync horizon are unchanged.
  - id: SB-AGENDA-CALENDAR-DEFAULT-OVERRIDE
    digest: sha256:d489f23cc7e3334ad31f414f51c3f1c416534b051631b7e4f92978aa09106d62
    cause: BR-CALENDAR-SHARED-EXTERNAL-ENTRIES
    relationship: illustrates
    cause-digest: sha256:f7a7865ecbf3f768eae8ea2e9996c50437819c5fe56c228e6e846137d17e4c5a
    reason: Calendar owners keep the same default and event detail controls in the web Agenda.
  - id: SB-AGENDA-CONNECTED-ENTRY-HOUSEHOLD-TIME
    digest: sha256:74791d5371d1fa1b9292ce039c02bdd2609b54538374747b42791048f879c9ae
    cause: BR-CALENDAR-SHARED-EXTERNAL-ENTRIES
    relationship: illustrates
    cause-digest: sha256:f7a7865ecbf3f768eae8ea2e9996c50437819c5fe56c228e6e846137d17e4c5a
    reason: Household timezone formatting of web Agenda entries is unchanged.
  - id: SB-AGENDA-EXTERNAL-SHOWN-AS-BUSY
    digest: sha256:480d9117f5ac6ec5bd77905cd36f2cb1df6acd4dcf0452aa34fecb7bbedc0faf
    cause: BR-CALENDAR-SHARED-EXTERNAL-ENTRIES
    relationship: illustrates
    cause-digest: sha256:f7a7865ecbf3f768eae8ea2e9996c50437819c5fe56c228e6e846137d17e4c5a
    reason: This draft concerns Outlook calendars, whose current Telegram disclosure is unchanged.
  - id: SB-AGENDA-HOUSEHOLD-SHARED-EXTERNAL
    digest: sha256:edf5cf022f776fe490d8569af6c94313a24bc2d0d71470de566addc232f369a6
    cause: BR-CALENDAR-SHARED-EXTERNAL-ENTRIES
    relationship: illustrates
    cause-digest: sha256:f7a7865ecbf3f768eae8ea2e9996c50437819c5fe56c228e6e846137d17e4c5a
    reason: Shared external entries continue to appear in the web household Agenda as before.
  - id: SB-AGENDA-OUTLOOK-PRIVATE-BUSY
    digest: sha256:f6dfcceb0fb72b340d8b88b2b188d4cac7e8a9da0ee03a031fd9b47eec4824a4
    cause: BR-CALENDAR-SHARED-EXTERNAL-ENTRIES
    relationship: illustrates
    cause-digest: sha256:f7a7865ecbf3f768eae8ea2e9996c50437819c5fe56c228e6e846137d17e4c5a
    reason: Provider-private Outlook entries keep their existing Busy representation.
  - id: SB-AGENDA-REDUCED-WORK-ENTRY
    digest: sha256:f8285714c683e8641cfb591a597be2d3127dd2beecc12b52ffc5a6ac32b1b0d5
    cause: BR-CALENDAR-SHARED-EXTERNAL-ENTRIES
    relationship: illustrates
    cause-digest: sha256:f7a7865ecbf3f768eae8ea2e9996c50437819c5fe56c228e6e846137d17e4c5a
    reason: Reduced-detail web Agenda entries keep the same provider privacy and display rules.
  - id: UC-AGENDA-VIEW-HOUSEHOLD-AGENDA
    digest: sha256:48ba472a1b3007a05e546fc9409b20a6f48bc4c9da1ef0b62c69ccb243751f82
    cause: BR-CALENDAR-SHARED-EXTERNAL-ENTRIES
    relationship: governed-by
    cause-digest: sha256:f7a7865ecbf3f768eae8ea2e9996c50437819c5fe56c228e6e846137d17e4c5a
    reason: The household web Agenda remains available with the same external calendar sharing behavior.
  - id: UC-AGENDA-VIEW-MEMBER-AGENDA
    digest: sha256:984efc4f0800ef9ef9c21e8614f8619b4be4bf894ddedfdd2da956cbd60bb627
    cause: BR-CALENDAR-SHARED-EXTERNAL-ENTRIES
    relationship: governed-by
    cause-digest: sha256:f7a7865ecbf3f768eae8ea2e9996c50437819c5fe56c228e6e846137d17e4c5a
    reason: Personal web Agenda behavior and external event disclosure are unchanged.
  - id: UC-CALENDAR-CONFIGURE-EXTERNAL-CALENDAR
    digest: sha256:d1e688537fb0feec11003a261d1e57e433120735b141cd837ffab79ccc7e0cc2
    cause: BR-CALENDAR-SHARED-EXTERNAL-ENTRIES
    relationship: governed-by
    cause-digest: sha256:f7a7865ecbf3f768eae8ea2e9996c50437819c5fe56c228e6e846137d17e4c5a
    reason: Configuration choices retain their existing meaning for web Agenda display.
  - id: UC-CALENDAR-CONNECT-OUTLOOK
    digest: sha256:cbcecc48209ed6e78e1220347a72e5b163158f016d775df9e27bd0d6071bd121
    cause: BR-CALENDAR-SHARED-EXTERNAL-ENTRIES
    relationship: governed-by
    cause-digest: sha256:f7a7865ecbf3f768eae8ea2e9996c50437819c5fe56c228e6e846137d17e4c5a
    reason: Outlook connection and conversational behavior are unchanged.
---

## Problem

The accepted Calendar definition allows Google entries to appear in an Agenda read path shared by web screens and agents. Google Workspace's AI tools terms require the official MCP when Google Calendar data is collected for an AI to consult. The current REST import is suitable for the web Agenda but does not meet that requirement for agent access.

## Intended Product Outcome

People continue to see imported Google Calendar entries in their personal web Agenda and in household web Agenda views when they choose to share them. No Google Calendar entry or Google connection freshness information reaches agent context or answers. Any future agent access to Google Calendar data uses Google's official Calendar MCP and receives a separate product decision. Outlook's current behavior remains unchanged.

## Rationale

This keeps the existing web integration while ensuring that the REST import is not used to supply Google Calendar data to an AI. Self-hosting does not change the provider's stated terms.

## Affected Product Areas

- Google Calendar connection and Agenda display.
- Agent access to personal and household Agenda information.
- Calendar provider privacy and audience boundaries.

## Open Questions

None. This change excludes Google Calendar data from agent context until a separate MCP-based product decision is accepted.

## Product Acceptance

- The web Agenda continues to show eligible imported Google entries with existing sharing and privacy behavior.
- MCP, Telegram and other agent context paths do not include imported Google entries or their refresh failures.
- Existing Outlook agent behavior is unchanged.
- The definition says that future Google Calendar agent access requires the official MCP and its own product decision.

## Out of Scope

Implementing Google Calendar MCP, changing the web REST import, changing Outlook, changing Google OAuth grants, or changing Agenda layouts.
