---
id: FR-TELEGRAM-IMPORT-DOCUMENT
type: functional-requirement
title: Save one attachment from an explicitly authorized Telegram caption
status: active
derived-from: [UC-TELEGRAM-IMPORT-DOCUMENT]
verification:
  - scenario: "The active member’s confirmed import creates one available revision across duplicate updates and confirmations."
  - scenario: "Revoked linking, an unknown audience, an unbound member or interruption prevents an available document and a group receipt."
---

## Requirement

The sender’s real Telegram mention, explicit audience phrase and document title authorize one original PDF import. DomusMind checks the verified group and sender before retrieving bytes and before making the first revision available. It commits the document with the owner and selected reader grants together. A generic receipt carries an authenticated link after commit and current audience revalidation.

Only a caption that explicitly allows search can add group-search consent for the exact saved revision, pairing and roster generation. The owner can revoke that consent in DomusMind. Document access and current group authorization remain required at the point of disclosure.

## Rationale

The caption authorizes transfer. Durable validation and commit establish its outcome. The accepted web journey determines when the original and its audience are available.
