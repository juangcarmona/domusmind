---
id: BR-DOCUMENT-SAVE-FROM-GROUP
type: business-rule
title: "A file sent to the group is saved only when its sender decides"
status: draft
applies-to:
  - BC-HOUSEHOLD-DOCUMENTS
uses-terms:
  - TERM-DOCUMENT
  - TERM-TELEGRAM-FAMILY-GROUP
---

## Rule

- When a linked member sends or forwards a PDF, the bot may ask that member whether to save it. The question uses only the fact that a PDF arrived. The bot asks here without having been mentioned.
- A PDF sent to a Telegram conversation MUST NOT be downloaded, saved or processed until the linked member who sent it decides to save it. They decide in the caption, or by answering the bot's question.
- The decision includes the audience. By default it is the people in that conversation: the whole family in the family group, and only those people elsewhere. If the member asks for a private save and it cannot be completed as private, nothing is saved.
- The sender's identity, the group and their access MUST be checked before the file is requested and again before it becomes available.
- Repeating the message or the answer creates one document.
- The receipt in the group does not reveal the title or content of a private document.

## Rationale

People also share files in the group that the household does not need to keep. One question costs less than finding out later that a private file was stored and searchable.

## Examples

- Ana forwards the school menu. The bot asks whether to keep it for the family; she taps once.
- Marcos forwards a payslip by mistake and ignores the question. Nothing is stored.

## Exceptions

None. The owner chose this on 23 December 2026. The current code saves every eligible PDF once a manager enables automatic intake.
