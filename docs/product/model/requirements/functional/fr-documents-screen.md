---
id: FR-DOCUMENTS-SCREEN
type: functional-requirement
title: "Show what DomusMind knows"
status: draft
derived-from:
  - UC-DOCUMENTS-CHOOSE-FOLDERS
  - BR-DOCUMENT-WHO-MAY-ASK
verification:
  - scenario: "A member searches by name and opens the file in Nextcloud."
  - scenario: "A blurred photo appears as could not be read, with the reason."
  - scenario: "Two members open the screen; each sees only files that they can open."
  - scenario: "Nextcloud does not answer; the screen says so and shows since when."
uses-terms:
  - TERM-DOCUMENT
  - TERM-DOCUMENT-READINESS
---

## Requirement

The web app MUST have one simple Documents screen. It lists the documents that this member can open, finds them by name or by what they are about, shows their description and readiness and links to the file in Nextcloud. It is also where known folders are chosen.

It MUST NOT upload, order, share or delete files. Those are done in Nextcloud or by asking the bot.

## Rationale

When the bot says that it found nothing, the family needs to see whether it knew the file at all.
