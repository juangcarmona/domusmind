---
id: UC-TELEGRAM-IMPORT-DOCUMENT
type: use-case
title: "Save a file from a conversation"
status: draft
primary-actor: ACT-HOUSEHOLD-MEMBER
supporting-actors:
  - ACT-TELEGRAM-BOT
bounded-context: BC-HOUSEHOLD-DOCUMENTS
governed-by:
  - BR-DOCUMENT-SAVE-FROM-GROUP
  - BR-DOCUMENT-WHO-MAY-ASK
  - BR-TELEGRAM-CLOSED-AUDIENCE
  - BR-TELEGRAM-DELIVERY
uses-terms:
  - TERM-HOUSEHOLD-FILES
---

## Goal

Keep a file that arrived in a conversation without downloading and uploading it.

## Trigger

A linked member sends or forwards a file to one of the household's Telegram conversations.

## Preconditions

Everybody in the conversation is a known, linked member.

## Main Flow

1. The bot asks the sender whether to save it. A caption that mentions the bot and says to save it skips the question.
2. The sender says yes.
3. The file is checked for malware and saved in a folder shared with the people in that conversation.
4. The bot says where it is and links to it.

## Alternative Flows

- The sender declines or does not answer: nothing is saved.
- The sender wants another folder: they say so, and the bot moves it after a yes.
- Telegram does not let the bot download a file of that size: the bot says so, and the member can upload it to DomusMind.

## Failure Conditions

- The sender is not linked, their access changed or the people present are uncertain: nothing is saved.
- The file is infected or cannot be saved: nothing is kept, and the sender is told.

## Postconditions

One normal file exists in the configured family storage, or none.
