---
id: FR-TELEGRAM-IMPORT-DOCUMENT
type: functional-requirement
title: "Save a file from a conversation when a member decides"
status: draft
derived-from:
  - UC-TELEGRAM-IMPORT-DOCUMENT
  - BR-DOCUMENT-SAVE-FROM-GROUP
verification:
  - scenario-ref: SB-DOCUMENT-FROM-GROUP-NOT-SAVED
  - scenario: "A sender confirms a forwarded PDF; one file exists in the configured family storage after Telegram delivers the message and the answer twice."
  - scenario: "A file saved from the parents' conversation lands in a folder that only they can open."
  - scenario: "No folder is shared with exactly the people in the conversation; the bot asks where to put the file."
  - scenario: "Another member answers the question; nothing is saved."
uses-terms:
  - TERM-HOUSEHOLD-FILES
---

## Requirement

A linked member MUST be able to save a file that they send or forward to a Telegram conversation with one decision. The result MUST be a normal file in the configured family storage. The product MUST follow BR-DOCUMENT-SAVE-FROM-GROUP.

## Rationale

Menus, invitations and invoices arrive in the chat.
