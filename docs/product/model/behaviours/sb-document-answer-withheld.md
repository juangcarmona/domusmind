---
id: SB-DOCUMENT-ANSWER-WITHHELD
type: structured-behaviour
title: "A file that stops being shared stops the answer"
status: draft
illustrates:
  - UC-DOCUMENTS-ASK-QUESTION
  - BR-DOCUMENT-WHO-MAY-ASK
given:
  - An answer about a family contract is being prepared for the family group
when: Ana removes the children from the contract’s readers before the answer is sent
then:
  - No answer or citation from the contract is sent to the group
uses-terms:
  - TERM-DOCUMENT
---

## Intent

Apply a change to document permissions to work that has already started.

## Boundaries

Messages already sent to Telegram cannot be recalled.
