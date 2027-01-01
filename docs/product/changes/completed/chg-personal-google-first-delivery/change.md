---
id: CHG-PERSONAL-GOOGLE-FIRST-DELIVERY
type: product-change
title: 'Share new Google calendars and deliver Gmail on web first'
status: applied
base-revision: 'b9ab1e50901cff4824d4ed48b321f761d388f80e'
operations:
  add: []
  modify:
    - FR-CALENDAR-CONNECT-GOOGLE
    - BR-CALENDAR-SHARED-EXTERNAL-ENTRIES
    - FR-PERSONAL-GMAIL-REVIEW
    - UC-PERSONAL-GMAIL-REVIEW
    - SB-PERSONAL-GMAIL-DEDICATED-CHAT
  remove: []
unaffected:
  - id: FR-AGENDA-EXTERNAL-ENTRY-PRESENTATION
    digest: sha256:007078bbe84f23b70f3937b7642d11f84ce881127f76b10651ff7ecd18c174d6
    cause: BR-CALENDAR-SHARED-EXTERNAL-ENTRIES
    relationship: derived-from
    cause-digest: sha256:677ea8dc8b65c87f7abe0e20253409ec600a13585ff8eedbe880670267234e2d
    reason: Web Agenda presentation, owner-selected audiences and provider privacy remain unchanged. Google data remains excluded from agent context.
  - id: FR-AGENDA-HOUSEHOLD-TIMELINE
    digest: sha256:63d42626b1ae5adb59517418d3f3cf0f0d0092cf9a56602c1922256eafa2917b
    cause: BR-CALENDAR-SHARED-EXTERNAL-ENTRIES
    relationship: derived-from
    cause-digest: sha256:677ea8dc8b65c87f7abe0e20253409ec600a13585ff8eedbe880670267234e2d
    reason: Web Agenda presentation, owner-selected audiences and provider privacy remain unchanged. Google data remains excluded from agent context.
  - id: FR-AGENDA-MEMBER-AGENDA
    digest: sha256:e38a286704259f281f9568b19b7e821dee83a4e2912049819d4fe9fc1fa1baac
    cause: BR-CALENDAR-SHARED-EXTERNAL-ENTRIES
    relationship: derived-from
    cause-digest: sha256:677ea8dc8b65c87f7abe0e20253409ec600a13585ff8eedbe880670267234e2d
    reason: Web Agenda presentation, owner-selected audiences and provider privacy remain unchanged. Google data remains excluded from agent context.
  - id: FR-CALENDAR-CONFIGURE-EXTERNAL-CALENDAR
    digest: sha256:c7bab64d6c89114f67398182dca9e7d891664362f42a58f2647232dd7d5da9cb
    cause: BR-CALENDAR-SHARED-EXTERNAL-ENTRIES
    relationship: derived-from
    cause-digest: sha256:677ea8dc8b65c87f7abe0e20253409ec600a13585ff8eedbe880670267234e2d
    reason: Web Agenda presentation, owner-selected audiences and provider privacy remain unchanged. Google data remains excluded from agent context.
  - id: FR-GOOGLE-CALENDAR-AGENT-ACCESS
    digest: sha256:30f3890a09fef3d90caed2bef54596e831cf01a6b3ce530b411e66b8b0dd6e98
    cause: BR-CALENDAR-SHARED-EXTERNAL-ENTRIES
    relationship: derived-from
    cause-digest: sha256:677ea8dc8b65c87f7abe0e20253409ec600a13585ff8eedbe880670267234e2d
    reason: Web Agenda presentation, owner-selected audiences and provider privacy remain unchanged. Google data remains excluded from agent context.
  - id: UC-AGENDA-VIEW-HOUSEHOLD-AGENDA
    digest: sha256:48ba472a1b3007a05e546fc9409b20a6f48bc4c9da1ef0b62c69ccb243751f82
    cause: BR-CALENDAR-SHARED-EXTERNAL-ENTRIES
    relationship: governed-by
    cause-digest: sha256:677ea8dc8b65c87f7abe0e20253409ec600a13585ff8eedbe880670267234e2d
    reason: Web Agenda presentation, owner-selected audiences and provider privacy remain unchanged. Google data remains excluded from agent context.
  - id: UC-AGENDA-VIEW-MEMBER-AGENDA
    digest: sha256:984efc4f0800ef9ef9c21e8614f8619b4be4bf894ddedfdd2da956cbd60bb627
    cause: BR-CALENDAR-SHARED-EXTERNAL-ENTRIES
    relationship: governed-by
    cause-digest: sha256:677ea8dc8b65c87f7abe0e20253409ec600a13585ff8eedbe880670267234e2d
    reason: Web Agenda presentation, owner-selected audiences and provider privacy remain unchanged. Google data remains excluded from agent context.
  - id: UC-CALENDAR-CONFIGURE-EXTERNAL-CALENDAR
    digest: sha256:d1e688537fb0feec11003a261d1e57e433120735b141cd837ffab79ccc7e0cc2
    cause: BR-CALENDAR-SHARED-EXTERNAL-ENTRIES
    relationship: governed-by
    cause-digest: sha256:677ea8dc8b65c87f7abe0e20253409ec600a13585ff8eedbe880670267234e2d
    reason: Web Agenda presentation, owner-selected audiences and provider privacy remain unchanged. Google data remains excluded from agent context.
  - id: UC-CALENDAR-CONNECT-OUTLOOK
    digest: sha256:cbcecc48209ed6e78e1220347a72e5b163158f016d775df9e27bd0d6071bd121
    cause: BR-CALENDAR-SHARED-EXTERNAL-ENTRIES
    relationship: governed-by
    cause-digest: sha256:677ea8dc8b65c87f7abe0e20253409ec600a13585ff8eedbe880670267234e2d
    reason: Web Agenda presentation, owner-selected audiences and provider privacy remain unchanged. Google data remains excluded from agent context.
  - id: SB-AGENDA-CALENDAR-DEFAULT-OVERRIDE
    digest: sha256:d489f23cc7e3334ad31f414f51c3f1c416534b051631b7e4f92978aa09106d62
    cause: BR-CALENDAR-SHARED-EXTERNAL-ENTRIES
    relationship: illustrates
    cause-digest: sha256:677ea8dc8b65c87f7abe0e20253409ec600a13585ff8eedbe880670267234e2d
    reason: Web Agenda presentation, owner-selected audiences and provider privacy remain unchanged. Google data remains excluded from agent context.
  - id: SB-AGENDA-CONNECTED-ENTRY-HOUSEHOLD-TIME
    digest: sha256:74791d5371d1fa1b9292ce039c02bdd2609b54538374747b42791048f879c9ae
    cause: BR-CALENDAR-SHARED-EXTERNAL-ENTRIES
    relationship: illustrates
    cause-digest: sha256:677ea8dc8b65c87f7abe0e20253409ec600a13585ff8eedbe880670267234e2d
    reason: Web Agenda presentation, owner-selected audiences and provider privacy remain unchanged. Google data remains excluded from agent context.
  - id: SB-AGENDA-EXTERNAL-SHOWN-AS-BUSY
    digest: sha256:480d9117f5ac6ec5bd77905cd36f2cb1df6acd4dcf0452aa34fecb7bbedc0faf
    cause: BR-CALENDAR-SHARED-EXTERNAL-ENTRIES
    relationship: illustrates
    cause-digest: sha256:677ea8dc8b65c87f7abe0e20253409ec600a13585ff8eedbe880670267234e2d
    reason: Web Agenda presentation, owner-selected audiences and provider privacy remain unchanged. Google data remains excluded from agent context.
  - id: SB-AGENDA-HOUSEHOLD-SHARED-EXTERNAL
    digest: sha256:edf5cf022f776fe490d8569af6c94313a24bc2d0d71470de566addc232f369a6
    cause: BR-CALENDAR-SHARED-EXTERNAL-ENTRIES
    relationship: illustrates
    cause-digest: sha256:677ea8dc8b65c87f7abe0e20253409ec600a13585ff8eedbe880670267234e2d
    reason: Web Agenda presentation, owner-selected audiences and provider privacy remain unchanged. Google data remains excluded from agent context.
  - id: SB-AGENDA-OUTLOOK-PRIVATE-BUSY
    digest: sha256:f6dfcceb0fb72b340d8b88b2b188d4cac7e8a9da0ee03a031fd9b47eec4824a4
    cause: BR-CALENDAR-SHARED-EXTERNAL-ENTRIES
    relationship: illustrates
    cause-digest: sha256:677ea8dc8b65c87f7abe0e20253409ec600a13585ff8eedbe880670267234e2d
    reason: Web Agenda presentation, owner-selected audiences and provider privacy remain unchanged. Google data remains excluded from agent context.
  - id: SB-AGENDA-REDUCED-WORK-ENTRY
    digest: sha256:f8285714c683e8641cfb591a597be2d3127dd2beecc12b52ffc5a6ac32b1b0d5
    cause: BR-CALENDAR-SHARED-EXTERNAL-ENTRIES
    relationship: illustrates
    cause-digest: sha256:677ea8dc8b65c87f7abe0e20253409ec600a13585ff8eedbe880670267234e2d
    reason: Web Agenda presentation, owner-selected audiences and provider privacy remain unchanged. Google data remains excluded from agent context.
  - id: SB-GOOGLE-CALENDAR-AGENT-EXCLUSION
    digest: sha256:306b264ad29d0b77f8f295d9a5845ecff05b2aceb0a6f8a1ddbe9b14ed3a30b7
    cause: BR-CALENDAR-SHARED-EXTERNAL-ENTRIES
    relationship: illustrates
    cause-digest: sha256:677ea8dc8b65c87f7abe0e20253409ec600a13585ff8eedbe880670267234e2d
    reason: Web Agenda presentation, owner-selected audiences and provider privacy remain unchanged. Google data remains excluded from agent context.
  - id: SB-TELEGRAM-DAY-WITH-CALENDARS
    digest: sha256:f08ad468f5920348e0e70af8317ede3787df0b167861c64d473265b9bc4385ab
    cause: BR-CALENDAR-SHARED-EXTERNAL-ENTRIES
    relationship: illustrates
    cause-digest: sha256:677ea8dc8b65c87f7abe0e20253409ec600a13585ff8eedbe880670267234e2d
    reason: Web Agenda presentation, owner-selected audiences and provider privacy remain unchanged. Google data remains excluded from agent context.
  - id: SB-PERSONAL-GMAIL-MULTIPLE-ACCOUNTS
    digest: sha256:4a6a20477fc3b94046175eb75b62d4e9624eddd05528fa37c1f9eeef7d24ef15
    cause: UC-PERSONAL-GMAIL-REVIEW
    relationship: illustrates
    cause-digest: sha256:8e991c4c7ef0f08d5f6a32f96419e182d788a44c94d1a45095574429d50ed187
    reason: Mailbox ownership, coverage and read-only search remain unchanged in the first web delivery.
  - id: SB-PERSONAL-GMAIL-PRIVATE-ACCESS
    digest: sha256:50ee70cbca91df0653660e5cf6be364af735a173aac0fdf13089b4b5218ddd02
    cause: UC-PERSONAL-GMAIL-REVIEW
    relationship: illustrates
    cause-digest: sha256:8e991c4c7ef0f08d5f6a32f96419e182d788a44c94d1a45095574429d50ed187
    reason: Mailbox ownership, coverage and read-only search remain unchanged in the first web delivery.
  - id: SB-PERSONAL-GMAIL-SENDER-FREQUENCY
    digest: sha256:b3096524d951c179a14f19ddebd2bdf3886aa83c0b973c737186741901d7eda2
    cause: UC-PERSONAL-GMAIL-REVIEW
    relationship: illustrates
    cause-digest: sha256:8e991c4c7ef0f08d5f6a32f96419e182d788a44c94d1a45095574429d50ed187
    reason: Mailbox ownership, coverage and read-only search remain unchanged in the first web delivery.
---

## Problem

Google and Outlook calendars start with different audiences, and the current mail definition requires Telegram in the first delivery.

## Intended Product Outcome

New Google calendars start shared with the household, while existing audience choices are preserved. The first Gmail delivery supports dedicated private web chat. Telegram mail review is deferred.

## Rationale

On 1 January 2027 the owner approved both calendars shared by default and a first web delivery. Calendar import remains excluded from agent context under FR-GOOGLE-CALENDAR-AGENT-ACCESS.

## Affected Product Areas

Connected calendars and personal Gmail review.

## Open Questions

None.

## Product Acceptance

A new selected Google calendar is shared with the household by default. The owner can restrict it and that choice survives reconfiguration. Gmail review can be delivered on web without enabling Telegram mail intake.

## Out of Scope

Calendar agent access, Telegram mail implementation, changes to existing sharing choices, merging and deployment.
