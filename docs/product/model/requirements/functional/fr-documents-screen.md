---
id: FR-DOCUMENTS-SCREEN
type: functional-requirement
title: "Show what DomusMind knows"
status: draft
derived-from:
  - UC-DOCUMENTS-CHOOSE-FOLDERS
  - BR-DOCUMENT-WHO-MAY-ASK
verification:
  - scenario: "A member searches by name and opens the file in the configured family storage."
  - scenario: "A blurred photo appears as could not be read, with the reason."
  - scenario: "Two members open the screen; each sees only files that they can open."
  - scenario: "The configured filesystem is unavailable; the screen says so and shows since when."
uses-terms:
  - TERM-DOCUMENT
  - TERM-DOCUMENT-READINESS
---

## Requirement

The web app MUST have one simple Documents screen. It lists the documents that this member can open, finds them by name or by what they are about, shows their description and readiness and links to the file through DomusMind. It is also where known folders are chosen.

The Documents screen may manage the existing document operations. A general-purpose family file manager is a separate capability.

## Rationale

When the bot says that it found nothing, the family needs to see whether it knew the file at all.
