---
id: CHG-TELEGRAM-DOCUMENT-IMPORT
type: product-change
title: Import a selected Telegram attachment into Household Documents
status: draft
base-revision: 'a3a7b3004c65b05cb65a1ec3fe7f17ec418e86a7'
operations:
  add:
    - UC-TELEGRAM-IMPORT-DOCUMENT
    - FR-TELEGRAM-IMPORT-DOCUMENT
  modify: []
  remove: []
---

## Problem

A person with an attachment already shared in the family Telegram group must currently save it on their device before uploading it in the web journey. The accepted Telegram flow carries eligible text and scheduled Agenda.

## Intended Product Outcome

In the verified family group, an enrolled member addresses the configured bot with a real Telegram mention in the caption of their original PDF. For example, `@<bot> importar: Menú del colegio`. The words after `importar:` suggest the document title. The original sender reviews the suggestion in their own authenticated Documents session and explicitly confirms a private import. The ordinary document permissions apply if they later select readers.

DomusMind retrieves the selected attachment only after confirmation and uses the web upload policy for validation, private custody and the first revision. The member receives the result in Documents. A caption cannot itself grant access to other members or trigger a search or publication.

## Rationale

Choosing the file and audience explicitly preserves household document authorization while avoiding manual transfer through the member’s device. The previously shared Telegram copy remains subject to that service’s retention and audience.

## Affected Product Areas

Telegram admission and identity proof, household membership, and Household Documents ingestion. The existing receiver handles the eligible update. Group verification and the actor's current binding authorize selection and confirmation. The Agenda consent is for Agenda.

## Open Questions

Review the real caption interaction, the 15-minute confirmation window, and the wording of the private import step. The isolated candidate uses the web PDF limit of 10 MiB. Telegram's cloud API has a 20 MB file download limit and uses UTF-16 for caption entity offsets. Offer authenticated web upload when the candidate's file or provenance rules prevent import. [Telegram file transport](https://core.telegram.org/bots/api#getfile) · [Caption entity positions](https://core.telegram.org/bots/api#messageentity)

Keep the optional feature disabled until approval and operational qualification. Confirm credentials, operating conditions, scanning or quarantine, and recovery alongside the web upload decisions. Keep transport credentials under the owner of the bot.

## Product Acceptance

The existing Household Documents proposal remains the authority for custody and access. Use its synthetic menu in an isolated environment with a simulated Bot API. A supervised operational trial needs separate approval.

- An active, bound member sends a PDF under the caption invocation and sees the title proposal only in their Documents session. The correct actor reviews and confirms the PDF and the private destination. Another member cannot see or confirm the intent.
- Verify ordinary and forwarded posts, other bots, caption text without a mention entity, unknown audience and an unbound sender. Confirm that expired and revoked intents leave downloads at zero. Repeat one update and confirmation and check a single available revision.
- Interrupt the download and revoke group or binding during transfer. An available document requires durable validated bytes and a committed revision. Another member can open it with an explicit document grant.
- Exercise byte limits, interrupted staging, the private result and a coordinated restore of file, metadata and access policy. The outward group message count stays at zero.

## Out of Scope

Bulk history ingestion, passive monitoring of attachments, import from arbitrary chats, voice, indexing, agent-mediated document disclosure, publication to the family group and migration of its receiver. Availability of a Telegram message alone conveys no import authority.
