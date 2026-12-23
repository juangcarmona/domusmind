---
id: JRN-FAMILY-ASK-THE-PAPERWORK
type: journey
title: "Find out what a household document says"
status: draft
primary-actor: ACT-HOUSEHOLD-MEMBER
steps:
  - use-case: UC-TELEGRAM-IMPORT-DOCUMENT
  - use-case: UC-DOCUMENTS-ASK-QUESTION
  - use-case: UC-DOCUMENTS-FIND-AND-RETRIEVE
---

## Intended Outcome

The family gets a checked answer from a menu, an invitation or a contract in the conversation where the question comes up.

## Entry Conditions

A manager has allowed saving documents and answering about them in the group.

## Journey Narrative

1. Ana forwards the school menu and taps to keep it for the family.
2. The document shows that it is being processed, then that it is ready.
3. On Monday evening Luis asks "@bot ¿qué comen mañana?". The bot answers with Tuesday's dishes and a link to the page.
4. He opens the page and sees the same row.

## Variants and Branches

- A scanned wedding invitation: the bot gives date, time and place with their page and says that no gift account appears.
- He asks what they ate yesterday: the bot gives the planned dishes and says that it is the plan.
- Someone replaces the menu: the next answer uses only the new one.
- A contract that only the parents may read: the group learns nothing about it. They ask in their own Telegram conversation or in Chats.
- The question comes before processing ends: the bot says so, and the original can be opened.

## Completion Conditions

The member knows the answer and where it comes from, or knows exactly why there is none.
