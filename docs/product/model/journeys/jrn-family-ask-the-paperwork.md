---
id: JRN-FAMILY-ASK-THE-PAPERWORK
type: journey
title: "Keep a paper once and ask about it later"
status: draft
primary-actor: ACT-HOUSEHOLD-MEMBER
steps:
  - use-case: UC-DOCUMENTS-CHOOSE-FOLDERS
  - use-case: UC-TELEGRAM-IMPORT-DOCUMENT
  - use-case: UC-DOCUMENTS-ASK-QUESTION
---

## Intended Outcome

The family finds what a paper says in the conversation where the question comes up, and nobody has to file it twice.

## Entry Conditions

The family has configured local file storage, and a manager has chosen the family folders that DomusMind may read.

## Journey Narrative

1. Ana forwards the school menu to the family group and says yes. The bot answers that it is in School/Menus.
2. On Monday evening Juan asks what the children eat tomorrow. The bot gives Tuesday's dishes, the page and a link to the file.
3. One day the bot says that the car insurance expires on 3 March, from a contract that Juan had put in the car folder. Ana accepts a Plan.

## Variants and Branches

- A photo of a school letter is too blurred: the bot says that it could not read it.
- A contract that only the parents can open: they ask in their own conversation. The group learns nothing about it.
- Somebody replaces the menu in the configured family storage: the next answer uses the new one.

## Completion Conditions

The member knows the answer and where it comes from, or knows why there is none.
