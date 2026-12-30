---
id: CHG-CALENDAR-DECISIONS
type: product-change
title: Apply the Calendar decisions and add its missing examples
status: applied
base-revision: '095da9e1fbee39b68aedd9a8d81552d9ac48b521'
operations:
  add:
    - UC-CALENDAR-ADD-DATED-NOTE
    - FR-CALENDAR-ADD-DATED-NOTE
    - SB-CALENDAR-DATED-NOTE
    - SB-CALENDAR-CHILD-OWN-PLANS
    - SB-CALENDAR-CHILD-READS-OTHER-PLANS
    - SB-CALENDAR-EDIT-PLAN-DETAILS
    - SB-CALENDAR-EDIT-CANCELLED-PLAN
    - SB-CALENDAR-SYNC-ALL-CALENDARS
    - SB-CALENDAR-MANAGER-SEES-STATUS
    - SB-CALENDAR-REFRESH-FAILURE-ISOLATED
    - SB-CALENDAR-NEW-ENTRIES-KEEP-ARRIVING
    - SB-CALENDAR-SUBSCRIPTION-OWNER-WITHOUT-ACCESS
  modify:
    - BR-CALENDAR-WHO-PLANS-FOR-WHOM
    - BR-CALENDAR-ONE-CONNECTION-PER-ACCOUNT
    - SB-CALENDAR-CONNECT-DUPLICATE-ACCOUNT
    - LC-EXTERNAL-CALENDAR-CONNECTION
    - UC-CALENDAR-CONNECT-OUTLOOK
    - FR-CALENDAR-CONNECT-OUTLOOK
    - JRN-CALENDAR-BRING-OUTLOOK-INTO-AGENDA
    - BR-AGENDA-PROJECTION-READ-ONLY
    - BR-CALENDAR-DEFAULT-REFRESH-HOURLY
    - SB-CALENDAR-REFRESH-STALE
    - UC-CALENDAR-REFRESH-EXTERNAL-CALENDARS
    - UC-AGENDA-VIEW-MEMBER-AGENDA
    - FR-CALENDAR-BACKGROUND-REFRESH
    - CON-CALENDAR-OUTLOOK-PULL-ONLY
    - TERM-EXTERNAL-CALENDAR-SYNC
    - BC-CALENDAR
    - BR-CALENDAR-SUBSCRIPTION-ACCESS
    - UC-CALENDAR-READ-SUBSCRIPTION-FEED
    - FR-CALENDAR-SERVE-SUBSCRIPTION-FEED
    - FR-CALENDAR-EDIT-PLAN-DETAILS
    - FR-CALENDAR-SCHEDULE-PLAN
    - FR-CALENDAR-CANCEL-PLAN
    - FR-CALENDAR-RESCHEDULE-PLAN
    - FR-CALENDAR-MANAGE-PLAN-PARTICIPANTS
    - FR-CALENDAR-MANAGE-PLAN-REMINDERS
    - FR-CALENDAR-SYNC-ALL-MY-CALENDARS
    - FR-CALENDAR-MANAGER-CONNECTION-SUMMARY
  remove:
    - SB-CALENDAR-CATCH-UP-ON-AGENDA-OPEN
unaffected:
  - id: BR-AGENDA-ANSWER
    cause: BC-CALENDAR
    relationship: applies-to
    digest: sha256:7e9128888cbcd196f7d50716110d78ab7e083d38a2afa12d97f73ea88ecb8afb
    cause-digest: sha256:283eda1802d647a654aa32336b7acad606ba5a94348bacee13854d3b0b3e48bb
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: BR-AREAS-ARCHIVED-LEAVES-WORK
    cause: BC-CALENDAR
    relationship: applies-to
    digest: sha256:a27c89d38a0bcdf511c4c7148eb56a4d9bbbc71b4798caa29748cf8a5e49ea66
    cause-digest: sha256:283eda1802d647a654aa32336b7acad606ba5a94348bacee13854d3b0b3e48bb
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: BR-CALENDAR-EXTERNAL-ENTRIES-NEVER-BECOME-PLANS
    cause: BC-CALENDAR
    relationship: applies-to
    digest: sha256:f538589cc3d3dd54bfc8539b59e38f13f87b49547cf25e651e8ce2906810583e
    cause-digest: sha256:283eda1802d647a654aa32336b7acad606ba5a94348bacee13854d3b0b3e48bb
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: BR-CALENDAR-EXTERNAL-ENTRIES-READ-ONLY
    cause: BC-CALENDAR
    relationship: applies-to
    digest: sha256:d130b6af857c8505fbba73b93c59e9059fe9c40f96f0f4ec3c5cab572f654f20
    cause-digest: sha256:283eda1802d647a654aa32336b7acad606ba5a94348bacee13854d3b0b3e48bb
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: BR-CALENDAR-PLAN-BELONGS-TO-ONE-HOUSEHOLD
    cause: BC-CALENDAR
    relationship: applies-to
    digest: sha256:49a257891acf96132d3b06683a506f5d8bc0967daddbbbcb8e992dd9049d000f
    cause-digest: sha256:283eda1802d647a654aa32336b7acad606ba5a94348bacee13854d3b0b3e48bb
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: BR-DIRECT-READS-WITHOUT-AGENTS
    cause: BC-CALENDAR
    relationship: applies-to
    digest: sha256:a124370a89f73ff092d68fceb5482c7b289b968b47470dbaf138b7062122e726
    cause-digest: sha256:283eda1802d647a654aa32336b7acad606ba5a94348bacee13854d3b0b3e48bb
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: BR-PRODUCT-HOUSEHOLD-LANGUAGE
    cause: BC-CALENDAR
    relationship: applies-to
    digest: sha256:4cd49287d1f3497a9d6c1d3bbeed577f7bc501645133e490326fe48cacf6f7ef
    cause-digest: sha256:283eda1802d647a654aa32336b7acad606ba5a94348bacee13854d3b0b3e48bb
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: BR-REMINDER-DELIVERY
    cause: BC-CALENDAR
    relationship: applies-to
    digest: sha256:2501bef37723e57ffb0a0b010c0c45378463edb6dc7b4f6c72b43b481e9064d6
    cause-digest: sha256:283eda1802d647a654aa32336b7acad606ba5a94348bacee13854d3b0b3e48bb
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: CON-PRODUCT-HOUSEHOLD-ASSETS-BOUNDARIES
    cause: BC-CALENDAR
    relationship: applies-to
    digest: sha256:cdc3766e60717f042d2a1c5b99f93b4e62ec710bfaa9fa7c4b7fe798d661a659
    cause-digest: sha256:283eda1802d647a654aa32336b7acad606ba5a94348bacee13854d3b0b3e48bb
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: CON-PRODUCT-HOUSEHOLD-FIRST
    cause: BC-CALENDAR
    relationship: applies-to
    digest: sha256:40c8628e2f44fba175c52ed382f24022d58756b9784aeb6d53fc21b0348a2792
    cause-digest: sha256:283eda1802d647a654aa32336b7acad606ba5a94348bacee13854d3b0b3e48bb
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: CON-PRODUCT-NO-MAGIC-AUTOMATION
    cause: BC-CALENDAR
    relationship: applies-to
    digest: sha256:0921973adcf71492802dde1b34abab7b538624f599682fc2512d4ddabbb1f22a
    cause-digest: sha256:283eda1802d647a654aa32336b7acad606ba5a94348bacee13854d3b0b3e48bb
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: CON-PRODUCT-SEPARATE-AXES
    cause: BC-CALENDAR
    relationship: applies-to
    digest: sha256:f0adb53673dfbfd7051791182578f9ee2f44e0a37b7699c16258854579342a13
    cause-digest: sha256:283eda1802d647a654aa32336b7acad606ba5a94348bacee13854d3b0b3e48bb
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: UC-CALENDAR-SYNC-EXTERNAL-CALENDAR
    cause: CON-CALENDAR-OUTLOOK-PULL-ONLY
    relationship: applies-to
    digest: sha256:f746aca62b90d3d0aae89897c14887090dc6c05b5e944f4c03de96d17fa0c2f1
    cause-digest: sha256:40409af1356ed5c373b88263278b045e34cb851f417140d60eeaa5f221cc9fea
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: QR-AGENDA-MOBILE-PARITY
    cause: UC-AGENDA-VIEW-MEMBER-AGENDA
    relationship: applies-to
    digest: sha256:7096274135e4808dfaec9a30523645cebc0e11bfad842b073078f08052633187
    cause-digest: sha256:984efc4f0800ef9ef9c21e8614f8619b4be4bf894ddedfdd2da956cbd60bb627
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: QR-CALENDAR-SUBSCRIPTION-SECURITY
    cause: UC-CALENDAR-READ-SUBSCRIPTION-FEED
    relationship: applies-to
    digest: sha256:e7404164d86baa68d2cc524cdb77da384d83aa22a4449f5cf94b4bf8caa02147
    cause-digest: sha256:fc4358be16ccbfa6e64d244d9268b545063c25b9c3225badcb4cf86f27f5daba
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: UC-AGENDA-CREATE-FROM-AGENDA
    cause: BC-CALENDAR
    relationship: bounded-context
    digest: sha256:8ba43cd0368e061374030bf6734f72e9c821a527aeb70bd817ff17560f3a9f86
    cause-digest: sha256:283eda1802d647a654aa32336b7acad606ba5a94348bacee13854d3b0b3e48bb
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: UC-AGENDA-INSPECT-ENTRY
    cause: BC-CALENDAR
    relationship: bounded-context
    digest: sha256:ac92a3c8cfc37de00f124952aba4d839dfa0b8a4b1b3f39a9ffcd7e7344724e2
    cause-digest: sha256:283eda1802d647a654aa32336b7acad606ba5a94348bacee13854d3b0b3e48bb
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: UC-AGENDA-NAVIGATE
    cause: BC-CALENDAR
    relationship: bounded-context
    digest: sha256:27b7f4ebd25e3ca6b1236b8dc8caf2400a60011a10cdfe7873317a63228b970e
    cause-digest: sha256:283eda1802d647a654aa32336b7acad606ba5a94348bacee13854d3b0b3e48bb
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: UC-AGENDA-VIEW-HOUSEHOLD-AGENDA
    cause: BC-CALENDAR
    relationship: bounded-context
    digest: sha256:48ba472a1b3007a05e546fc9409b20a6f48bc4c9da1ef0b62c69ccb243751f82
    cause-digest: sha256:283eda1802d647a654aa32336b7acad606ba5a94348bacee13854d3b0b3e48bb
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: UC-CALENDAR-CANCEL-PLAN
    cause: BC-CALENDAR
    relationship: bounded-context
    digest: sha256:8a289622c9baf49e172796a21809e638e83d1772fb8bdd0090d2005dc33aca4c
    cause-digest: sha256:283eda1802d647a654aa32336b7acad606ba5a94348bacee13854d3b0b3e48bb
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: UC-CALENDAR-CONFIGURE-EXTERNAL-CALENDAR
    cause: BC-CALENDAR
    relationship: bounded-context
    digest: sha256:a0babda5944e4b90fa9162e4aff282d0fe7e800540aa5ffcdc8094730680831d
    cause-digest: sha256:283eda1802d647a654aa32336b7acad606ba5a94348bacee13854d3b0b3e48bb
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: UC-CALENDAR-DISCONNECT-EXTERNAL-CALENDAR
    cause: BC-CALENDAR
    relationship: bounded-context
    digest: sha256:3a3e5fa7533474185fbda7d556bb496ff71feb16302a5e219ff587eba5a386bc
    cause-digest: sha256:283eda1802d647a654aa32336b7acad606ba5a94348bacee13854d3b0b3e48bb
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: UC-CALENDAR-EDIT-PLAN-DETAILS
    cause: BC-CALENDAR
    relationship: bounded-context
    digest: sha256:720ea4a65f794b9cc1b7700c96547f7ad8c88dbfa9dd90c61caa668b1fd619c4
    cause-digest: sha256:283eda1802d647a654aa32336b7acad606ba5a94348bacee13854d3b0b3e48bb
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: UC-CALENDAR-MANAGE-PLAN-PARTICIPANTS
    cause: BC-CALENDAR
    relationship: bounded-context
    digest: sha256:c43784ff07de595c417768030d8d857dbaff95ca32aa2125626048e27d082e22
    cause-digest: sha256:283eda1802d647a654aa32336b7acad606ba5a94348bacee13854d3b0b3e48bb
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: UC-CALENDAR-MANAGE-PLAN-REMINDERS
    cause: BC-CALENDAR
    relationship: bounded-context
    digest: sha256:a18c706609245afb9e80b31a9d7a4784cab0a0490daa724bdd4c9185328335b9
    cause-digest: sha256:283eda1802d647a654aa32336b7acad606ba5a94348bacee13854d3b0b3e48bb
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: UC-CALENDAR-MANAGE-SUBSCRIPTIONS
    cause: BC-CALENDAR
    relationship: bounded-context
    digest: sha256:168807f8eae8f0db7c05701e52809b736b80e8e6278a6c9154bbb83cae719517
    cause-digest: sha256:283eda1802d647a654aa32336b7acad606ba5a94348bacee13854d3b0b3e48bb
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: UC-CALENDAR-RESCHEDULE-PLAN
    cause: BC-CALENDAR
    relationship: bounded-context
    digest: sha256:777bf61d1c1cbaddb516b1ecd3d74db18e6f6b028017803cc4c25753624b1918
    cause-digest: sha256:283eda1802d647a654aa32336b7acad606ba5a94348bacee13854d3b0b3e48bb
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: UC-CALENDAR-REVIEW-HOUSEHOLD-CONNECTION-STATUS
    cause: BC-CALENDAR
    relationship: bounded-context
    digest: sha256:4d576c74aa6e503f069c0d2ad310b84cd7493c660e23e9b8aaa0bcfd56b0aa89
    cause-digest: sha256:283eda1802d647a654aa32336b7acad606ba5a94348bacee13854d3b0b3e48bb
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: UC-CALENDAR-SCHEDULE-PLAN
    cause: BC-CALENDAR
    relationship: bounded-context
    digest: sha256:49424b92fd90f39819f0a4cb4637214cb34741972c3990484a2ee8bede16ba17
    cause-digest: sha256:283eda1802d647a654aa32336b7acad606ba5a94348bacee13854d3b0b3e48bb
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: UC-CALENDAR-SYNC-EXTERNAL-CALENDAR
    cause: BC-CALENDAR
    relationship: bounded-context
    digest: sha256:f746aca62b90d3d0aae89897c14887090dc6c05b5e944f4c03de96d17fa0c2f1
    cause-digest: sha256:283eda1802d647a654aa32336b7acad606ba5a94348bacee13854d3b0b3e48bb
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: UC-CALENDAR-VIEW-EXTERNAL-CALENDAR-CONNECTIONS
    cause: BC-CALENDAR
    relationship: bounded-context
    digest: sha256:221ca53d592fd471ed20cb7de71e34f68dbe3d69d4e8190e4f6f3f4bc715a293
    cause-digest: sha256:283eda1802d647a654aa32336b7acad606ba5a94348bacee13854d3b0b3e48bb
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: SB-CALENDAR-AUTH-EXPIRED
    cause: LC-EXTERNAL-CALENDAR-CONNECTION
    relationship: covers-transition.lifecycle
    digest: sha256:a22faad8c9b776b655d2a9815f86f0c48acfaa62ae32b42013b195e70a3c3b62
    cause-digest: sha256:44f552b7714e4a1c00e4eb5885af3c51b1fb9c87e81688712946e7d9525243ca
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: SB-CALENDAR-DISCONNECT
    cause: LC-EXTERNAL-CALENDAR-CONNECTION
    relationship: covers-transition.lifecycle
    digest: sha256:08ccad7fc87478aee53ebac67db39444dd69f4badb02aff22d6b89e14f8b8e06
    cause-digest: sha256:44f552b7714e4a1c00e4eb5885af3c51b1fb9c87e81688712946e7d9525243ca
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: SB-CALENDAR-START-SYNC
    cause: LC-EXTERNAL-CALENDAR-CONNECTION
    relationship: covers-transition.lifecycle
    digest: sha256:996e89b990dfbdefd982d6780bbf9852fe2974ee74b4182695f7be51bc974cb3
    cause-digest: sha256:44f552b7714e4a1c00e4eb5885af3c51b1fb9c87e81688712946e7d9525243ca
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: SB-CALENDAR-SYNC-FAILURE
    cause: LC-EXTERNAL-CALENDAR-CONNECTION
    relationship: covers-transition.lifecycle
    digest: sha256:419948259d4b694c298500f74d7182ac0626ed6fd3f87af7f3059b1e36141e95
    cause-digest: sha256:44f552b7714e4a1c00e4eb5885af3c51b1fb9c87e81688712946e7d9525243ca
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: SB-CALENDAR-SYNC-PARTIAL-FAILURE
    cause: LC-EXTERNAL-CALENDAR-CONNECTION
    relationship: covers-transition.lifecycle
    digest: sha256:b881b21e26358be7d645b83ee3908403d9a02d0ff581ee2a073eb07e16383d10
    cause-digest: sha256:44f552b7714e4a1c00e4eb5885af3c51b1fb9c87e81688712946e7d9525243ca
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: SB-CALENDAR-SYNC-SUCCESS
    cause: LC-EXTERNAL-CALENDAR-CONNECTION
    relationship: covers-transition.lifecycle
    digest: sha256:cbbd36431def80c650c335aa667b2744301dbd0bf3d4ab7fc337faffd251f50e
    cause-digest: sha256:44f552b7714e4a1c00e4eb5885af3c51b1fb9c87e81688712946e7d9525243ca
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: SB-WEB-CONFIRM-DISCONNECT
    cause: LC-EXTERNAL-CALENDAR-CONNECTION
    relationship: covers-transition.lifecycle
    digest: sha256:538194d0e6a28b3756af7560f8ed6ed72894fba8c75be6989ea7d0f38cfded60
    cause-digest: sha256:44f552b7714e4a1c00e4eb5885af3c51b1fb9c87e81688712946e7d9525243ca
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: TERM-AGENDA
    cause: BC-CALENDAR
    relationship: defined-in
    digest: sha256:33774c64622b00c9f63f756eb629bc119e67acc557bbc446555a6111cf790976
    cause-digest: sha256:283eda1802d647a654aa32336b7acad606ba5a94348bacee13854d3b0b3e48bb
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: TERM-AGENDA-MODE
    cause: BC-CALENDAR
    relationship: defined-in
    digest: sha256:c6b80ef7bcb2266ea8b3c50eb6c9954d594714d921a8102973bca252ca48e2ac
    cause-digest: sha256:283eda1802d647a654aa32336b7acad606ba5a94348bacee13854d3b0b3e48bb
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: TERM-AGENDA-SCOPE
    cause: BC-CALENDAR
    relationship: defined-in
    digest: sha256:ceeec597aea248359259463b13030ebd9226083ab75cbc8db1103b1d119e77b7
    cause-digest: sha256:283eda1802d647a654aa32336b7acad606ba5a94348bacee13854d3b0b3e48bb
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: TERM-CALENDAR-SUBSCRIPTION
    cause: BC-CALENDAR
    relationship: defined-in
    digest: sha256:cedc0b1c2b89b20e16f3332e222c5db3aedd6c2ad530cb30a74e665f0ef72c83
    cause-digest: sha256:283eda1802d647a654aa32336b7acad606ba5a94348bacee13854d3b0b3e48bb
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: TERM-EXTERNAL-CALENDAR-CONNECTION
    cause: BC-CALENDAR
    relationship: defined-in
    digest: sha256:71fd7f91ddaeb838b698bee045adaad8e95f3790cd3637633ab0fb9ff4af6671
    cause-digest: sha256:283eda1802d647a654aa32336b7acad606ba5a94348bacee13854d3b0b3e48bb
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: TERM-EXTERNAL-CALENDAR-ENTRY
    cause: BC-CALENDAR
    relationship: defined-in
    digest: sha256:1591f204cb6607d62de4a20fcd43b8d8ed490627b564bd7c571e356299fd85fa
    cause-digest: sha256:283eda1802d647a654aa32336b7acad606ba5a94348bacee13854d3b0b3e48bb
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: TERM-EXTERNAL-CALENDAR-FEED
    cause: BC-CALENDAR
    relationship: defined-in
    digest: sha256:772d12e882f0dacbf4f924ec49feafbeb981292391ec93648456b5b9413a9792
    cause-digest: sha256:283eda1802d647a654aa32336b7acad606ba5a94348bacee13854d3b0b3e48bb
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: TERM-HOUSEHOLD-TIMELINE
    cause: BC-CALENDAR
    relationship: defined-in
    digest: sha256:36a5f8f4457d08ce2acd207c69aaba66f247b8fa7b1084d8330850d8af3b0331
    cause-digest: sha256:283eda1802d647a654aa32336b7acad606ba5a94348bacee13854d3b0b3e48bb
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: TERM-PLAN
    cause: BC-CALENDAR
    relationship: defined-in
    digest: sha256:a1ff0f3de21aac20325b367ed1898b3eb3688f97d6c3e0b60b798c724025b07b
    cause-digest: sha256:283eda1802d647a654aa32336b7acad606ba5a94348bacee13854d3b0b3e48bb
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: TERM-PLAN-PARTICIPANT
    cause: BC-CALENDAR
    relationship: defined-in
    digest: sha256:d26d0159e743bf71f303e354e9c99b328c0601388d7378c6e2fb1ea03d6126b4
    cause-digest: sha256:283eda1802d647a654aa32336b7acad606ba5a94348bacee13854d3b0b3e48bb
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: TERM-REMINDER
    cause: BC-CALENDAR
    relationship: defined-in
    digest: sha256:b38b1c576bee0732b7aea54f6f1216c03fe33cc574b7b8919307fbd87b8972e1
    cause-digest: sha256:283eda1802d647a654aa32336b7acad606ba5a94348bacee13854d3b0b3e48bb
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: TERM-SYNC-HORIZON
    cause: BC-CALENDAR
    relationship: defined-in
    digest: sha256:d5e8c5b396642312a552935a31f6134a752040f75fb821ceb329e545f6aac81f
    cause-digest: sha256:283eda1802d647a654aa32336b7acad606ba5a94348bacee13854d3b0b3e48bb
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: FR-AGENDA-ENTRY-TYPES-DISTINGUISHABLE
    cause: BR-AGENDA-PROJECTION-READ-ONLY
    relationship: derived-from
    digest: sha256:153e467b9bce79cc6090ee57380de4fb8ddeb255069088d495aff8cb73080757
    cause-digest: sha256:2015362ad94c475610325e274559cae42a373f28c1165969a7d599896a319e07
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: FR-AGENDA-HOUSEHOLD-TIMELINE
    cause: BR-AGENDA-PROJECTION-READ-ONLY
    relationship: derived-from
    digest: sha256:63d42626b1ae5adb59517418d3f3cf0f0d0092cf9a56602c1922256eafa2917b
    cause-digest: sha256:2015362ad94c475610325e274559cae42a373f28c1165969a7d599896a319e07
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: FR-AGENDA-INSPECT-ENTRY
    cause: BR-AGENDA-PROJECTION-READ-ONLY
    relationship: derived-from
    digest: sha256:76f1d832eb08954b47c519182328382ef205d3a765ed026103d93b68dfb0f7d4
    cause-digest: sha256:2015362ad94c475610325e274559cae42a373f28c1165969a7d599896a319e07
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: FR-AGENDA-MEMBER-AGENDA
    cause: BR-AGENDA-PROJECTION-READ-ONLY
    relationship: derived-from
    digest: sha256:e38a286704259f281f9568b19b7e821dee83a4e2912049819d4fe9fc1fa1baac
    cause-digest: sha256:2015362ad94c475610325e274559cae42a373f28c1165969a7d599896a319e07
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: FR-LISTS-AGENDA-PROJECTION
    cause: BR-AGENDA-PROJECTION-READ-ONLY
    relationship: derived-from
    digest: sha256:4c95e0e60cde03eab0f903bb319831787675fa025f70b2d0a1a1c13db2648b54
    cause-digest: sha256:2015362ad94c475610325e274559cae42a373f28c1165969a7d599896a319e07
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: FR-LISTS-OPEN-IN-LISTS-FROM-AGENDA
    cause: BR-AGENDA-PROJECTION-READ-ONLY
    relationship: derived-from
    digest: sha256:00be8afe37f9e04582406454abf5e6bb4f394de32de4fa37962be492af0e6d72
    cause-digest: sha256:2015362ad94c475610325e274559cae42a373f28c1165969a7d599896a319e07
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: FR-MEALS-AGENDA-PROJECTION
    cause: BR-AGENDA-PROJECTION-READ-ONLY
    relationship: derived-from
    digest: sha256:c647b93ceb2e80493b6ea0d5df2ab49ac174e5623a111df1a57cf0e03633561c
    cause-digest: sha256:2015362ad94c475610325e274559cae42a373f28c1165969a7d599896a319e07
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: FR-TASKS-AGENDA-PROJECTION
    cause: BR-AGENDA-PROJECTION-READ-ONLY
    relationship: derived-from
    digest: sha256:8572917c3b3370cc4d0a38f4d81fd8c6c8e96a7ea010934d28491fb5afcb19cd
    cause-digest: sha256:2015362ad94c475610325e274559cae42a373f28c1165969a7d599896a319e07
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: FR-CALENDAR-MANAGE-SUBSCRIPTIONS
    cause: BR-CALENDAR-SUBSCRIPTION-ACCESS
    relationship: derived-from
    digest: sha256:d6628e5804a8e959841593a3a5b86044b264a42b170ee6b1233c7e6e9ebd6f61
    cause-digest: sha256:88354afae1087ec2658ae95baf3e350869c90fb49f4c09bbba5b3ac1b6d69ded
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: FR-AGENDA-ENTRY-TYPES-DISTINGUISHABLE
    cause: UC-AGENDA-VIEW-MEMBER-AGENDA
    relationship: derived-from
    digest: sha256:153e467b9bce79cc6090ee57380de4fb8ddeb255069088d495aff8cb73080757
    cause-digest: sha256:984efc4f0800ef9ef9c21e8614f8619b4be4bf894ddedfdd2da956cbd60bb627
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: FR-AGENDA-EXTERNAL-ENTRY-PRESENTATION
    cause: UC-AGENDA-VIEW-MEMBER-AGENDA
    relationship: derived-from
    digest: sha256:060d11ac798e94460644c913764285392da4c308d70038f7a72968c4b90b0cea
    cause-digest: sha256:984efc4f0800ef9ef9c21e8614f8619b4be4bf894ddedfdd2da956cbd60bb627
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: FR-AGENDA-MEMBER-AGENDA
    cause: UC-AGENDA-VIEW-MEMBER-AGENDA
    relationship: derived-from
    digest: sha256:e38a286704259f281f9568b19b7e821dee83a4e2912049819d4fe9fc1fa1baac
    cause-digest: sha256:984efc4f0800ef9ef9c21e8614f8619b4be4bf894ddedfdd2da956cbd60bb627
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: FR-AGENDA-MEMBER-DAY-TIMELINE
    cause: UC-AGENDA-VIEW-MEMBER-AGENDA
    relationship: derived-from
    digest: sha256:f7dc50f8cd0dd6d566eb2b8e10e6af85b9fc992a13c9e8b49c8e52e76f440a68
    cause-digest: sha256:984efc4f0800ef9ef9c21e8614f8619b4be4bf894ddedfdd2da956cbd60bb627
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: FR-AGENDA-WEEK-VIEW
    cause: UC-AGENDA-VIEW-MEMBER-AGENDA
    relationship: derived-from
    digest: sha256:93137432e37e14ebbe982a9bc48d723e311862ae395149ca5892c5bd42205857
    cause-digest: sha256:984efc4f0800ef9ef9c21e8614f8619b4be4bf894ddedfdd2da956cbd60bb627
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: FR-LISTS-PLAN-LIST-CUE
    cause: UC-AGENDA-VIEW-MEMBER-AGENDA
    relationship: derived-from
    digest: sha256:206adffe5c4190a441fd78734262ee179c6b67e9590700bc5e126845f63d3341
    cause-digest: sha256:984efc4f0800ef9ef9c21e8614f8619b4be4bf894ddedfdd2da956cbd60bb627
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: FR-WEB-CALENDAR-CONNECTIONS-SECTION
    cause: UC-CALENDAR-CONNECT-OUTLOOK
    relationship: derived-from
    digest: sha256:c69cbd0258828d66f56a91eed04da82c525778bd26e6ee95f41a0efbe379d990
    cause-digest: sha256:cbcecc48209ed6e78e1220347a72e5b163158f016d775df9e27bd0d6071bd121
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: UC-AGENDA-INSPECT-ENTRY
    cause: BR-AGENDA-PROJECTION-READ-ONLY
    relationship: governed-by
    digest: sha256:ac92a3c8cfc37de00f124952aba4d839dfa0b8a4b1b3f39a9ffcd7e7344724e2
    cause-digest: sha256:2015362ad94c475610325e274559cae42a373f28c1165969a7d599896a319e07
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: UC-AGENDA-VIEW-HOUSEHOLD-AGENDA
    cause: BR-AGENDA-PROJECTION-READ-ONLY
    relationship: governed-by
    digest: sha256:48ba472a1b3007a05e546fc9409b20a6f48bc4c9da1ef0b62c69ccb243751f82
    cause-digest: sha256:2015362ad94c475610325e274559cae42a373f28c1165969a7d599896a319e07
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: UC-LISTS-SEE-ITEMS-IN-AGENDA
    cause: BR-AGENDA-PROJECTION-READ-ONLY
    relationship: governed-by
    digest: sha256:4a2b8670dfefa2357828395c285d15f925eb46b6d539b601c2ed2788fc8bac85
    cause-digest: sha256:2015362ad94c475610325e274559cae42a373f28c1165969a7d599896a319e07
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: UC-MEALS-SEE-MEALS-IN-AGENDA
    cause: BR-AGENDA-PROJECTION-READ-ONLY
    relationship: governed-by
    digest: sha256:08bdb9e168b619bde9e0966da74899d2f183db8ae80f1ee965546224c112d3d9
    cause-digest: sha256:2015362ad94c475610325e274559cae42a373f28c1165969a7d599896a319e07
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: UC-TASKS-SEE-WORK-IN-AGENDA
    cause: BR-AGENDA-PROJECTION-READ-ONLY
    relationship: governed-by
    digest: sha256:f5569fbce071d60c16a1a0215d73ca800128b163b02db4723e93e7a3de549a89
    cause-digest: sha256:2015362ad94c475610325e274559cae42a373f28c1165969a7d599896a319e07
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: UC-CALENDAR-CONFIGURE-EXTERNAL-CALENDAR
    cause: BR-CALENDAR-DEFAULT-REFRESH-HOURLY
    relationship: governed-by
    digest: sha256:a0babda5944e4b90fa9162e4aff282d0fe7e800540aa5ffcdc8094730680831d
    cause-digest: sha256:1a2ef7dcd7e4e61cfb39b265ef286f123b780d7341ab8ceb3745c24f30868b64
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: UC-CALENDAR-MANAGE-SUBSCRIPTIONS
    cause: BR-CALENDAR-SUBSCRIPTION-ACCESS
    relationship: governed-by
    digest: sha256:168807f8eae8f0db7c05701e52809b736b80e8e6278a6c9154bbb83cae719517
    cause-digest: sha256:88354afae1087ec2658ae95baf3e350869c90fb49f4c09bbba5b3ac1b6d69ded
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: UC-TELEGRAM-REQUEST-HOUSEHOLD-ACTION
    cause: BR-CALENDAR-WHO-PLANS-FOR-WHOM
    relationship: governed-by
    digest: sha256:630e6e9418eba9eec0e854b75a4c2c9921a6f3c6bdd01833ae2a2fc99ee427b2
    cause-digest: sha256:6947f51e95e1fbacb010e3c918fbaebca9047543d8866372441b1b618e4897db
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: SB-AGENDA-HOUSEHOLD-ALL-SOURCES
    cause: BR-AGENDA-PROJECTION-READ-ONLY
    relationship: illustrates
    digest: sha256:6cc0744da108b831d0721c583bd408eed23fe39d4c6c4a62496104e98de52b5c
    cause-digest: sha256:2015362ad94c475610325e274559cae42a373f28c1165969a7d599896a319e07
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: SB-AGENDA-MEMBER-LIST-ITEMS-READ-ONLY
    cause: BR-AGENDA-PROJECTION-READ-ONLY
    relationship: illustrates
    digest: sha256:8231ad3d04776f037c212779854491d81a971d0eca1fd320e617a373d65c93df
    cause-digest: sha256:2015362ad94c475610325e274559cae42a373f28c1165969a7d599896a319e07
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: SB-LISTS-OPEN-FROM-AGENDA
    cause: BR-AGENDA-PROJECTION-READ-ONLY
    relationship: illustrates
    digest: sha256:2f8cb66e8c8f01b6ed3a8c9b8060e5fb60ef8533561b32e76e8a98eeaa2a89ca
    cause-digest: sha256:2015362ad94c475610325e274559cae42a373f28c1165969a7d599896a319e07
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: SB-CALENDAR-CREATE-SECURE-SUBSCRIPTION
    cause: BR-CALENDAR-SUBSCRIPTION-ACCESS
    relationship: illustrates
    digest: sha256:e25bad9235f15f89340a763b1e1d8d17c326d1002a174d8b095280594cf39253
    cause-digest: sha256:88354afae1087ec2658ae95baf3e350869c90fb49f4c09bbba5b3ac1b6d69ded
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: SB-CALENDAR-READ-SUBSCRIPTION-FEED
    cause: BR-CALENDAR-SUBSCRIPTION-ACCESS
    relationship: illustrates
    digest: sha256:a5e36b23cc338376014454cda09004c208fbb27fac99c523fd736fef98efe3fb
    cause-digest: sha256:88354afae1087ec2658ae95baf3e350869c90fb49f4c09bbba5b3ac1b6d69ded
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: SB-CALENDAR-REVOKE-SECURE-SUBSCRIPTION
    cause: BR-CALENDAR-SUBSCRIPTION-ACCESS
    relationship: illustrates
    digest: sha256:089361aa142145f7056095e6f423fadcb93d2f6f1406a56707e61c650031971c
    cause-digest: sha256:88354afae1087ec2658ae95baf3e350869c90fb49f4c09bbba5b3ac1b6d69ded
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: SB-CHILD-CANNOT-CANCEL-PARENTS-PLAN
    cause: BR-CALENDAR-WHO-PLANS-FOR-WHOM
    relationship: illustrates
    digest: sha256:7329a00460bb9ae475fde7780c1a3ef0537e5fe9a9f197ea369985823d033c83
    cause-digest: sha256:6947f51e95e1fbacb010e3c918fbaebca9047543d8866372441b1b618e4897db
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: SB-PLAN-FOR-SOMEONE-ELSE
    cause: BR-CALENDAR-WHO-PLANS-FOR-WHOM
    relationship: illustrates
    digest: sha256:69f6aac9314789627339cdf7efc90bef8c44f7e3399f3860b3636974c06a6f73
    cause-digest: sha256:6947f51e95e1fbacb010e3c918fbaebca9047543d8866372441b1b618e4897db
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: SB-AGENDA-MEMBER-HOUSEHOLD-PLAN-WITHOUT-PARTICIPANTS
    cause: UC-AGENDA-VIEW-MEMBER-AGENDA
    relationship: illustrates
    digest: sha256:d8d590d90b5ca72952ef0cb73e71e4fe022c50e4fe547cf21da0150a1eb8af53
    cause-digest: sha256:984efc4f0800ef9ef9c21e8614f8619b4be4bf894ddedfdd2da956cbd60bb627
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: SB-AGENDA-MEMBER-INCLUDES-IMPORTED
    cause: UC-AGENDA-VIEW-MEMBER-AGENDA
    relationship: illustrates
    digest: sha256:d931b63fe9991cc51625409b252c881ba5eb6336922881ca915b8aaa642bcd02
    cause-digest: sha256:984efc4f0800ef9ef9c21e8614f8619b4be4bf894ddedfdd2da956cbd60bb627
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: SB-AGENDA-MEMBER-LIST-ITEMS-READ-ONLY
    cause: UC-AGENDA-VIEW-MEMBER-AGENDA
    relationship: illustrates
    digest: sha256:8231ad3d04776f037c212779854491d81a971d0eca1fd320e617a373d65c93df
    cause-digest: sha256:984efc4f0800ef9ef9c21e8614f8619b4be4bf894ddedfdd2da956cbd60bb627
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: SB-CALENDAR-CONNECT-MISSING-ACCESS
    cause: UC-CALENDAR-CONNECT-OUTLOOK
    relationship: illustrates
    digest: sha256:736cc5226870fe1cda9a6cc175028c4642e3be9205a3e9a6da387857b4f20a3b
    cause-digest: sha256:cbcecc48209ed6e78e1220347a72e5b163158f016d775df9e27bd0d6071bd121
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: SB-CALENDAR-CONNECT-OUTLOOK
    cause: UC-CALENDAR-CONNECT-OUTLOOK
    relationship: illustrates
    digest: sha256:ccc495aab7a5f152ae5cd027a6c82491bfe64c0d8ad8e0938ffd10aff893d732
    cause-digest: sha256:cbcecc48209ed6e78e1220347a72e5b163158f016d775df9e27bd0d6071bd121
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: SB-CALENDAR-READ-SUBSCRIPTION-FEED
    cause: UC-CALENDAR-READ-SUBSCRIPTION-FEED
    relationship: illustrates
    digest: sha256:a5e36b23cc338376014454cda09004c208fbb27fac99c523fd736fef98efe3fb
    cause-digest: sha256:fc4358be16ccbfa6e64d244d9268b545063c25b9c3225badcb4cf86f27f5daba
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: SB-CALENDAR-PRIVACY-BACKFILL
    cause: UC-CALENDAR-REFRESH-EXTERNAL-CALENDARS
    relationship: illustrates
    digest: sha256:9a7a826021c7cc0245fe16d43469482b590ecfbf15eaf61d13accce8a39bcd92
    cause-digest: sha256:dc2dec865dd54db65c10e3c2826c8f4e9bef08c7d722102d2c1869db0af6bab3
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: SB-CALENDAR-REFRESH-SKIP-FRESH
    cause: UC-CALENDAR-REFRESH-EXTERNAL-CALENDARS
    relationship: illustrates
    digest: sha256:eb3552e4ea5c9042198cf32f5b7e9890e59edbc52a77a94050bb16d18a703eac
    cause-digest: sha256:dc2dec865dd54db65c10e3c2826c8f4e9bef08c7d722102d2c1869db0af6bab3
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: JRN-FAMILY-PLAN-FROM-THE-GROUP
    cause: UC-AGENDA-VIEW-MEMBER-AGENDA
    relationship: steps[].use-case
    digest: sha256:83d578f5bb9dbc99f30b52c4470d2828e18ab92215350a50bb9781fb9e6e88fc
    cause-digest: sha256:984efc4f0800ef9ef9c21e8614f8619b4be4bf894ddedfdd2da956cbd60bb627
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: JRN-PRODUCT-WHAT-MATTERS-TODAY
    cause: UC-AGENDA-VIEW-MEMBER-AGENDA
    relationship: steps[].use-case
    digest: sha256:0141c11a6de8436467e7c0007acec5cd3b70927d7eae149b31b82f7cb685ad7f
    cause-digest: sha256:984efc4f0800ef9ef9c21e8614f8619b4be4bf894ddedfdd2da956cbd60bb627
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: BR-CALENDAR-HORIZON-CHANGE-RELOADS
    cause: TERM-EXTERNAL-CALENDAR-SYNC
    relationship: uses-terms
    digest: sha256:527642b201f7aacf2cdfc8441a3bda28fad89badfc903e904535019f900d22bb
    cause-digest: sha256:a3d9b8e095f0b364908432a848de286a36b92d06f1188d33d37aa353fcb9cfb4
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: BR-CALENDAR-NO-CONCURRENT-SYNC
    cause: TERM-EXTERNAL-CALENDAR-SYNC
    relationship: uses-terms
    digest: sha256:cb91537c8a00c86ee5a8efeb0ae78ae4d5c94f112a9f7445c4792e78295b0d78
    cause-digest: sha256:a3d9b8e095f0b364908432a848de286a36b92d06f1188d33d37aa353fcb9cfb4
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: BR-CALENDAR-PRIVACY-METADATA-BACKFILL
    cause: TERM-EXTERNAL-CALENDAR-SYNC
    relationship: uses-terms
    digest: sha256:8d6dcb68459176e84cfd6896be54149e5457454a64a56d893b5ab17f0a9575ca
    cause-digest: sha256:a3d9b8e095f0b364908432a848de286a36b92d06f1188d33d37aa353fcb9cfb4
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: BR-CALENDAR-REFRESH-FAILURES-ISOLATED
    cause: TERM-EXTERNAL-CALENDAR-SYNC
    relationship: uses-terms
    digest: sha256:5b87e85948d6eb058eacf38cc24a2ee1a5b8afe75104318de9d208a7878366fe
    cause-digest: sha256:a3d9b8e095f0b364908432a848de286a36b92d06f1188d33d37aa353fcb9cfb4
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: FR-CALENDAR-SYNC-EXTERNAL-CALENDAR
    cause: TERM-EXTERNAL-CALENDAR-SYNC
    relationship: uses-terms
    digest: sha256:f16504c1d6cf6675d7c6c69c42341df2bbd3bbf0bb34fafbdf436295cfe0d04b
    cause-digest: sha256:a3d9b8e095f0b364908432a848de286a36b92d06f1188d33d37aa353fcb9cfb4
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: FR-WEB-CALENDAR-CONNECTIONS-SECTION
    cause: TERM-EXTERNAL-CALENDAR-SYNC
    relationship: uses-terms
    digest: sha256:c69cbd0258828d66f56a91eed04da82c525778bd26e6ee95f41a0efbe379d990
    cause-digest: sha256:a3d9b8e095f0b364908432a848de286a36b92d06f1188d33d37aa353fcb9cfb4
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: SB-CALENDAR-FULL-RELOAD-STAYS-SYNCING
    cause: TERM-EXTERNAL-CALENDAR-SYNC
    relationship: uses-terms
    digest: sha256:5c47b53b4138ee73b15324084013653997f70ab972d86903c35951afd4bb76e6
    cause-digest: sha256:a3d9b8e095f0b364908432a848de286a36b92d06f1188d33d37aa353fcb9cfb4
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: SB-CALENDAR-HORIZON-CHANGE-RELOADS
    cause: TERM-EXTERNAL-CALENDAR-SYNC
    relationship: uses-terms
    digest: sha256:32a934be9368ab2a4f217b0efdb3b31f5a6c73abbdc43ef10da1da29a3cbf5d4
    cause-digest: sha256:a3d9b8e095f0b364908432a848de286a36b92d06f1188d33d37aa353fcb9cfb4
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: SB-CALENDAR-MANUAL-SYNC
    cause: TERM-EXTERNAL-CALENDAR-SYNC
    relationship: uses-terms
    digest: sha256:d2bb53909bbecb5dff7cfdc073dbd4f73fda69653322c0044b6785aadd914c3e
    cause-digest: sha256:a3d9b8e095f0b364908432a848de286a36b92d06f1188d33d37aa353fcb9cfb4
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: SB-CALENDAR-PRIVACY-BACKFILL
    cause: TERM-EXTERNAL-CALENDAR-SYNC
    relationship: uses-terms
    digest: sha256:9a7a826021c7cc0245fe16d43469482b590ecfbf15eaf61d13accce8a39bcd92
    cause-digest: sha256:a3d9b8e095f0b364908432a848de286a36b92d06f1188d33d37aa353fcb9cfb4
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: SB-CALENDAR-REFRESH-SKIP-FRESH
    cause: TERM-EXTERNAL-CALENDAR-SYNC
    relationship: uses-terms
    digest: sha256:eb3552e4ea5c9042198cf32f5b7e9890e59edbc52a77a94050bb16d18a703eac
    cause-digest: sha256:a3d9b8e095f0b364908432a848de286a36b92d06f1188d33d37aa353fcb9cfb4
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: SB-CALENDAR-SYNC-CONCURRENT
    cause: TERM-EXTERNAL-CALENDAR-SYNC
    relationship: uses-terms
    digest: sha256:f008c597906fc26b4326b2c9d9fdfe0f441b312037e758cb88068188187e362b
    cause-digest: sha256:a3d9b8e095f0b364908432a848de286a36b92d06f1188d33d37aa353fcb9cfb4
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: SB-CALENDAR-SYNC-INVALID-STATE
    cause: TERM-EXTERNAL-CALENDAR-SYNC
    relationship: uses-terms
    digest: sha256:370dca1d13b48e90d8162c7abac63a757345f12b1e1fde3cb798614476dde235
    cause-digest: sha256:a3d9b8e095f0b364908432a848de286a36b92d06f1188d33d37aa353fcb9cfb4
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: SB-CALENDAR-SYNC-NO-FEEDS
    cause: TERM-EXTERNAL-CALENDAR-SYNC
    relationship: uses-terms
    digest: sha256:48bc3d8c7c4a4c71c9c2b94a5752f6dc987819b03b1bdb85c39083dee5dd94e9
    cause-digest: sha256:a3d9b8e095f0b364908432a848de286a36b92d06f1188d33d37aa353fcb9cfb4
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
  - id: UC-CALENDAR-SYNC-EXTERNAL-CALENDAR
    cause: TERM-EXTERNAL-CALENDAR-SYNC
    relationship: uses-terms
    digest: sha256:f746aca62b90d3d0aae89897c14887090dc6c05b5e944f4c03de96d17fa0c2f1
    cause-digest: sha256:a3d9b8e095f0b364908432a848de286a36b92d06f1188d33d37aa353fcb9cfb4
    reason: "It does not depend on what changes here: who changes a plan of unknown origin, reconnecting an account, the sync when the Agenda opens, or the link of somebody without access."
---

## Problem

The model says that connecting an Outlook account again is rejected, but that is how a person recovers an expired one. It asks for a sync when the Agenda opens, which was never built and which the hourly refresh makes unnecessary. It does not say who may change a plan of unknown origin, or what happens with the private link of somebody who loses access. Several requirements have only plain scenarios.

## Intended Product Outcome

A child changes only the plans that they created for themselves. Connecting an account again recovers its connection. The background refresh is the only automatic sync. A private link stops when its owner loses access. Every requirement of Calendar that the product meets has an example.

## Rationale

The owner approved each point on 30 December 2026, while the specification of Calendar was being retired (#612). A plan now records who created it. For older plans that is unknown, and the owner chose that only an adult changes them. Continued access to Outlook is asked for and not checked yet (#670).

## Affected Product Areas

Calendar and the Agenda.

## Open Questions

None.

## Product Acceptance

- The examples that this change adds or modifies are cited by tests that pass.
- The specification of Calendar can be removed without losing a rule.

## Out of Scope

Reminders in the web app and their delivery (#462), plans made from the family group (#459, #460) and the check of continued access to Outlook (#670).
