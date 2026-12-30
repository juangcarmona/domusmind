---
id: CHG-TELEGRAM-EXPLICIT-DIRECT-READS
type: product-change
title: 'Use explicit Telegram controls for direct reads'
status: applied
base-revision: '41b0ec1cadaa41ace14d64a668c5979e63dcebe8'
operations:
  add: []
  modify:
    - BR-DIRECT-READS-WITHOUT-AGENTS
    - UC-TELEGRAM-ASK
  remove: []
unaffected:
  - id: BC-CALENDAR
    cause: BR-DIRECT-READS-WITHOUT-AGENTS
    relationship: applies-to
    digest: sha256:283eda1802d647a654aa32336b7acad606ba5a94348bacee13854d3b0b3e48bb
    cause-digest: sha256:916f9dbf2e903d77dec5ef2886272f04166bde59cd82ceb8c716b65e622fb3d7
    reason: "The guarantee stays. Only the way to open the reads in Telegram is made explicit."
  - id: BC-CHATS
    cause: BR-DIRECT-READS-WITHOUT-AGENTS
    relationship: applies-to
    digest: sha256:56a79a7a76080762e20f98d9c47790bc67f39b07f176df4bcdadb89f287b0f19
    cause-digest: sha256:916f9dbf2e903d77dec5ef2886272f04166bde59cd82ceb8c716b65e622fb3d7
    reason: "The guarantee stays. Only the way to open the reads in Telegram is made explicit."
  - id: BC-LISTS
    cause: BR-DIRECT-READS-WITHOUT-AGENTS
    relationship: applies-to
    digest: sha256:bd0f492e6188f760d1ffe0a07797473807864bda3812a8208e1945b1b14a88ec
    cause-digest: sha256:916f9dbf2e903d77dec5ef2886272f04166bde59cd82ceb8c716b65e622fb3d7
    reason: "The guarantee stays. Only the way to open the reads in Telegram is made explicit."
  - id: QR-ASSISTANT-PROVIDER-PRIVACY
    cause: UC-TELEGRAM-ASK
    relationship: applies-to
    digest: sha256:53c54e57872a7a64589fc061ad86f73f462ff8e234652657ed0b76d068c86b1d
    cause-digest: sha256:954ba201a63ea776f9e1673c58105809e26dc28ecfbf647c740bd4e5e534b83f
    reason: "Only the outage case is added to the failure conditions. The rest of the use case stays."
  - id: QR-FAMILY-REQUEST-RELIABILITY
    cause: UC-TELEGRAM-ASK
    relationship: applies-to
    digest: sha256:8ba67fa29bb0708cd466f62f5a097462e3a1620566fcaf424f8f989eacbc6ab4
    cause-digest: sha256:954ba201a63ea776f9e1673c58105809e26dc28ecfbf647c740bd4e5e534b83f
    reason: "Only the outage case is added to the failure conditions. The rest of the use case stays."
  - id: QR-TELEGRAM-PRIVACY
    cause: UC-TELEGRAM-ASK
    relationship: applies-to
    digest: sha256:a75b2ee0864b6cf41458e839aa4792ab3934ef986311effa85c3120727ba2dba
    cause-digest: sha256:954ba201a63ea776f9e1673c58105809e26dc28ecfbf647c740bd4e5e534b83f
    reason: "Only the outage case is added to the failure conditions. The rest of the use case stays."
  - id: FR-TELEGRAM-REPLY
    cause: UC-TELEGRAM-ASK
    relationship: derived-from
    digest: sha256:95e93fa6941b7360e9d9d7232f54cddd44476d10f0768067aaed58b5a406de73
    cause-digest: sha256:954ba201a63ea776f9e1673c58105809e26dc28ecfbf647c740bd4e5e534b83f
    reason: "Only the outage case is added to the failure conditions. The rest of the use case stays."
  - id: FR-TELEGRAM-RESUME-AFTER-OUTAGE
    cause: UC-TELEGRAM-ASK
    relationship: derived-from
    digest: sha256:76628546d6bd284cc189ec2edb5462f762b4852c3c973ec10d19b2fefc7096f6
    cause-digest: sha256:954ba201a63ea776f9e1673c58105809e26dc28ecfbf647c740bd4e5e534b83f
    reason: "Only the outage case is added to the failure conditions. The rest of the use case stays."
  - id: SB-AGENT-LOOKS-BACK
    cause: UC-TELEGRAM-ASK
    relationship: illustrates
    digest: sha256:c512a364afa29de4c00bae8498db91d88352ac0b841a1b5bc5435d16f3170f93
    cause-digest: sha256:954ba201a63ea776f9e1673c58105809e26dc28ecfbf647c740bd4e5e534b83f
    reason: "Only the outage case is added to the failure conditions. The rest of the use case stays."
  - id: SB-TELEGRAM-ACTION-TO-INBOX
    cause: UC-TELEGRAM-ASK
    relationship: illustrates
    digest: sha256:0e597f4ff74f248446f30da58e00fedb23b5ee573c6b1ccf6e367b2464a148b8
    cause-digest: sha256:954ba201a63ea776f9e1673c58105809e26dc28ecfbf647c740bd4e5e534b83f
    reason: "Only the outage case is added to the failure conditions. The rest of the use case stays."
  - id: SB-TELEGRAM-CHANGED-AUDIENCE-STAYS-PAUSED
    cause: UC-TELEGRAM-ASK
    relationship: illustrates
    digest: sha256:7e2af18072243362657dab7b8046e6ee8153cf5f8ab4cd97bf5c45f40a61d056
    cause-digest: sha256:954ba201a63ea776f9e1673c58105809e26dc28ecfbf647c740bd4e5e534b83f
    reason: "Only the outage case is added to the failure conditions. The rest of the use case stays."
  - id: SB-TELEGRAM-GROUP-READ
    cause: UC-TELEGRAM-ASK
    relationship: illustrates
    digest: sha256:0af9f082160a532a6f9c009584f1c877b08cb84d97d823ec6eb5e4c2bd628b4a
    cause-digest: sha256:954ba201a63ea776f9e1673c58105809e26dc28ecfbf647c740bd4e5e534b83f
    reason: "Only the outage case is added to the failure conditions. The rest of the use case stays."
  - id: SB-TELEGRAM-ORDINARY-MESSAGE
    cause: UC-TELEGRAM-ASK
    relationship: illustrates
    digest: sha256:9d1541cecda8115f30022ac911281e6b00b12c4cee8422fed4248dca937ad20c
    cause-digest: sha256:954ba201a63ea776f9e1673c58105809e26dc28ecfbf647c740bd4e5e534b83f
    reason: "Only the outage case is added to the failure conditions. The rest of the use case stays."
  - id: SB-TELEGRAM-RESUMES-AFTER-OUTAGE
    cause: UC-TELEGRAM-ASK
    relationship: illustrates
    digest: sha256:0c951878c24ff49fc5731bb315e1f1be32c531cf0911fa1997ed3a7677fcc853
    cause-digest: sha256:954ba201a63ea776f9e1673c58105809e26dc28ecfbf647c740bd4e5e534b83f
    reason: "Only the outage case is added to the failure conditions. The rest of the use case stays."
  - id: JRN-FAMILY-SHOP-FROM-THE-GROUP
    cause: UC-TELEGRAM-ASK
    relationship: steps[].use-case
    digest: sha256:a91b2146c9285db65918b221477d36fc2e8f4a7942e83d47e1539c87c305ae60
    cause-digest: sha256:954ba201a63ea776f9e1673c58105809e26dc28ecfbf647c740bd4e5e534b83f
    reason: "Only the outage case is added to the failure conditions. The rest of the use case stays."
  - id: JRN-RECOVER-AFTER-POWER-CUT
    cause: UC-TELEGRAM-ASK
    relationship: steps[].use-case
    digest: sha256:d5e67632193bfb91d2e7eb78082733dee869b407289382d5e57f4d0a0ffe2f7e
    cause-digest: sha256:954ba201a63ea776f9e1673c58105809e26dc28ecfbf647c740bd4e5e534b83f
    reason: "Only the outage case is added to the failure conditions. The rest of the use case stays."
---

## Problem

The Telegram outage example promises to interpret a natural-language request even when its interpreter is unavailable.

## Intended Product Outcome

Members can open today's Agenda, tomorrow's Agenda and shared lists from explicit Telegram commands or buttons without agents, search or models. For free text requiring interpretation, Telegram states that interpretation is unavailable and shows the direct controls. It applies the same verified group scope and permissions to either route.

## Rationale

Explicit controls preserve access during an outage without interpreting free text.

## Affected Product Areas

Telegram conversations and direct Agenda and shared-list reads.

## Open Questions

None. The owner approved the commands and buttons on 30 December 2026 and rejected a proposed change to the calendars that a member sees in a group: the existing rule stays.

## Product Acceptance

- With the model unavailable, today's Agenda opens from its command or button, and a free-text request displays the direct controls and explains the outage.

## Out of Scope

The calendars shown when a member asks about their own day, web Agenda visibility, calendar connections, grant lifetime, Telegram receiver ownership and release.
