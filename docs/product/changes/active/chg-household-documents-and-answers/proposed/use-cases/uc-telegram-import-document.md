---
id: UC-TELEGRAM-IMPORT-DOCUMENT
type: use-case
title: "Save a PDF from the family group"
status: draft
primary-actor: ACT-HOUSEHOLD-MEMBER
supporting-actors:
  - ACT-TELEGRAM-BOT
bounded-context: BC-HOUSEHOLD-DOCUMENTS
governed-by:
  - BR-DOCUMENT-SAVE-FROM-GROUP
  - BR-DOCUMENT-ACCESS-INTERSECTION
  - BR-TELEGRAM-CLOSED-AUDIENCE
  - BR-TELEGRAM-DELIVERY
uses-terms:
  - TERM-DOCUMENT
  - TERM-DOCUMENT-ACCESS-POLICY
---

## Goal

Keep a document that arrived in the family group without downloading and uploading it.

## Trigger

A linked member sends or forwards a PDF to the verified group.

## Preconditions

The audience is verified and a manager has allowed saving documents from the group.

## Main Flow

1. The bot asks the sender whether to keep the PDF for the family. A caption that mentions the bot and says to save it skips this question.
2. The sender taps to save. They may give a title or ask to keep it private.
3. The product checks the sender and the file, saves the original and starts processing it.
4. The bot replies with a receipt and a link.

## Alternative Flows

- The sender declines or does not answer: nothing is saved.
- The file is larger than the group allows: the bot links to the upload page.

## Failure Conditions

- The sender is not linked, their access changed, or the audience is uncertain: nothing is saved.
- The file is invalid or the download fails: nothing becomes available, and the sender is told.
- The receipt may not have arrived: the document appears once in Documents.

## Postconditions

One household document exists with the audience its sender chose, or none does.
