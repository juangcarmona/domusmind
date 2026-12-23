---
id: FR-TELEGRAM-IMPORT-DOCUMENT
type: functional-requirement
title: "Save a document from the group on its sender's decision"
status: draft
derived-from:
  - UC-TELEGRAM-IMPORT-DOCUMENT
  - BR-DOCUMENT-SAVE-FROM-GROUP
verification:
  - scenario-ref: SB-DOCUMENT-FROM-GROUP-NOT-SAVED
  - scenario: "A sender confirms a forwarded PDF; one family document exists after Telegram delivers the message and the answer twice."
  - scenario: "A caption asks for a private save but is incomplete; nothing is saved for the family."
  - scenario: "Another member answers the question; nothing is saved."
  - scenario: "The sender loses access between the answer and the save; no document becomes available."
uses-terms:
  - TERM-DOCUMENT
---

## Requirement

A linked member MUST be able to save a PDF they send or forward to a Telegram conversation with one decision, for the people in that conversation or as a private document. The product MUST follow BR-DOCUMENT-SAVE-FROM-GROUP. A saved document has the same access policy, processing and deletion as one uploaded on the web.

## Rationale

Menus, invitations and school letters arrive in the chat. Downloading and uploading them again is the work this product should remove.
