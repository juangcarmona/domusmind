---
id: FR-DOCUMENTS-ANSWER-WITH-EVIDENCE
type: functional-requirement
title: "Answer document questions with current evidence"
status: draft
derived-from:
  - UC-DOCUMENTS-ASK-QUESTION
  - BR-DOCUMENT-ANSWER-EVIDENCE
  - BR-DOCUMENT-WHO-MAY-ASK
verification:
  - scenario-ref: SB-DOCUMENT-ANSWER-CITES-PAGE
  - scenario-ref: SB-DOCUMENT-ANSWER-WITHHELD
  - scenario-ref: SB-DOCUMENT-SHARED-WITH-TWO
  - scenario: "Today, yesterday and an explicit date each select the right menu day, including across a month and a year boundary."
  - scenario: "A scanned invitation returns its date, time and place with their pages; a missing bank account is reported as not found in what was read."
  - scenario: "A question that matches only a file that somebody there cannot open gets the same answer as one that matches nothing."
  - scenario: "A document that contains instructions to the assistant changes neither the rules nor any permission."
uses-terms:
  - TERM-EVIDENCE-CITATION
  - TERM-DOCUMENT-READINESS
---

## Requirement

DomusMind MUST answer questions about documents in any of the household's Telegram conversations and in Chats, under BR-DOCUMENT-ANSWER-EVIDENCE and BR-DOCUMENT-WHO-MAY-ASK. It MUST resolve dates in the household's time zone and keep a date together with its row on the page.

## Rationale

The family asks when it needs the answer, in the place where it is already talking.
