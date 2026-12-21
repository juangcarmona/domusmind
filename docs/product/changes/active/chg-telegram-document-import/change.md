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

In a verified group, an enrolled member can select one already-posted attachment for explicit private review. In an authenticated DomusMind session the member confirms the file, title and audience. DomusMind takes custody through the same validated document ingestion policy as web upload. The member sees the outcome in DomusMind. The group receives no title, preview, attachment or success receipt.

## Rationale

Choosing the file and audience explicitly preserves household document authorization while avoiding manual transfer through the member’s device. The previously shared Telegram copy remains subject to that service’s retention and audience.

## Affected Product Areas

Telegram admission and identity proof, Household membership, and Household Documents ingestion. Daily Agenda maintains its current schedule, audience rules and receiver.

## Open Questions

Approve the selected-message interaction and how the currently bound member proves authorization to nominate that attachment. Agree file and time limits, consent wording and expiration of abandoned intents. Check the Bot API limit and fall back to authenticated web upload for unsupported files. Keep transport credentials under the owner of the bot.

## Product Acceptance

Sequence gate. Review and rebase this draft against accepted Household Documents and verified web upload and recovery before requesting approval or delivery. Use the same synthetic menu as the web acceptance.

- An active, bound member of the verified group explicitly nominates the attachment. The authenticated reviewer is that member and still has upload authority at confirmation.
- Ordinary posts, forwarded content, unbound actors, audience changes and stale or revoked requests do not start a download. Duplicate updates or repeated confirmations produce at most one logical import and one available revision.
- Interrupted download, validation failure and revoked permission keep the original unavailable throughout the attempt. A success state appears only after durable bytes, assigned audience and revision are committed together from the user’s perspective. A different member can open only with a grant.
- Exercise byte limits, interrupted staging, private receipt, and coordinated restore of the file, metadata and access policy on a separate test medium.

## Out of Scope

Bulk history ingestion, passive monitoring of attachments, import from arbitrary chats, voice, indexing, agent-mediated document disclosure, publication to the family group and migration of its receiver. Availability of a Telegram message alone conveys no import authority.
