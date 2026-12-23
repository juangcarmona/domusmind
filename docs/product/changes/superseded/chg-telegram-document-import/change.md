---
id: CHG-TELEGRAM-DOCUMENT-IMPORT
type: product-change
title: Import a selected Telegram attachment into Household Documents
status: superseded
base-revision: a3a7b3004c65b05cb65a1ec3fe7f17ec418e86a7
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

In the verified family group, an enrolled member addresses the configured bot with a real Telegram mention in the caption of their original PDF. The caption records the sender’s authorization and the document title.

| Caption after the real bot mention | Authorization |
| --- | --- |
| `guarda para la familia: Menú enero` | Store the original and grant access to the exact human roster currently attested for this group. |
| `guarda en privado: Contrato` | Store the original for the sender. |
| `guarda y permite buscar para la familia: Menú enero` | Store the original for that same roster and opt in to content indexing and group search for this exact revision, pairing and generation. |

DomusMind retrieves one attachment after checking active group and sender authority. It uses the web PDF validation and private custody policy. The explicit readers and first revision are committed together with the original's availability. The bot can acknowledge the stored PDF with a generic success message and an authenticated DomusMind link. It rechecks group and sender immediately before delivery. The message conveys storage status and an opaque locator. Documents shows the sender’s import history.

## Rationale

The caption selects the file and the consented audience in the same interaction. Group access is captured as individual document grants for the current roster. The previously shared Telegram copy remains subject to that service’s retention and audience.

## Affected Product Areas

Telegram admission and identity proof, household membership, and Household Documents ingestion. The existing receiver handles the eligible update. Group verification and the actor's current binding authorize selection and confirmation. The Agenda consent is for Agenda.

## Open Questions

Review the real caption interaction, the 15-minute processing window, and the wording of the generic group receipt. The isolated candidate uses the web PDF limit of 10 MiB. Telegram's cloud API has a 20 MB file download limit and uses UTF-16 for caption entity offsets. Offer authenticated web upload when the candidate's file or provenance rules prevent import. [Telegram file transport](https://core.telegram.org/bots/api#getfile) · [Caption entity positions](https://core.telegram.org/bots/api#messageentity)

Keep Telegram intake and Telegram group search as distinct deployment opt-ins pending operational qualification. Confirm credentials, operating conditions, scanning or quarantine, and recovery alongside the web upload decisions. Keep transport credentials under the owner of the bot.

## Product Acceptance

The existing Household Documents proposal remains the authority for custody and access. Use its synthetic menu in an isolated environment with a simulated Bot API. A supervised operational trial needs separate approval.

- A bound sender uses the caption on a synthetic PDF. Qualify family save, private save and the separate search consent. The PDF and grants are durable even when search is unavailable. The receipt distinguishes a queued operation, a failure with a retry in Documents, and a PDF with no extractable text. Documents checks existing pending index operations in bounded batches independently of the Telegram receipt and its expiry; an initial publish failure does not schedule another submission.
- Ordinary posts, forwarded documents, unbound senders and captions lacking a genuine mention yield zero attachment downloads. Revalidate complete group evidence and all relevant bindings before downloading, then revalidate group and actor before availability.
- Repeat an update and inject an interrupted download, failed database commit, lost commit response and uncertain receipt. One available revision corresponds to one intent. The result remains recoverable from the member’s Documents session. At most one outbound receipt attempt follows a captured send claim.
- The received link resolves on an authenticated session. A later member and a revoked reader cannot open it. On an index opt-in, a replacement revision requires new consent before it can enter Telegram search.

## Isolated deployment

Enable the Documents synthetic pilot and opt in with `Telegram__DocumentImportEnabled=true` on the existing receiver. Configure its established application base URL for authenticated links. Set `Telegram__DocumentGroupSearchEnabled=true` only for an authorized restricted Yaker pilot that may serve explicitly opted-in revisions in this group. A failed or pending index operation leaves the original and its permissions available in Documents.

Use the same private original volume and coherent PostgreSQL backup as web upload. The encrypted attachment selector expires after 15 minutes and its process-local key is destroyed once the import is stored or terminal. Keep the opaque activity record for up to 90 days. A failed or ambiguous save returns through the existing bounded worker and reconciles the exact creation request before retry. A captured receipt attempt survives in PostgreSQL and can end as uncertain. The authenticated Documents history gives the sender the outcome independently of receipt delivery.

The schema change adds the import activity and Telegram consent fields to PostgreSQL. Revert by disabling the two Telegram options while preserving original files, read grants, and activity. The group linking and receiver deployment remain under their existing operational ownership.

## Out of Scope

Bulk history ingestion, passive monitoring of attachments, import from arbitrary chats, voice, general document disclosure, publication of originals to the family group and migration of its receiver. Availability of a Telegram message alone conveys no import authority.


## Tracking

<https://github.com/juangcarmona/domusmind/issues/438>

## Consolidated planning

The owner selected one DomusMind platform and monorepo in [#442](https://github.com/juangcarmona/domusmind/issues/442). CHG-PLATFORM-CONSOLIDATION and its source map preserve and refine this proposal. Supersession does not mean every historical idea is accepted, implemented or removed from the current product.
