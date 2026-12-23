---
id: FR-DOCUMENTS-ANSWER-WITH-EVIDENCE
type: functional-requirement
title: "Answer document questions with current evidence"
status: draft
derived-from:
  - UC-DOCUMENTS-ASK-QUESTION
  - BR-DOCUMENT-ANSWER-EVIDENCE
verification:
  - scenario-ref: SB-DOCUMENT-ANSWER-CITES-PAGE
  - scenario-ref: SB-DOCUMENT-ANSWER-WITHHELD
  - scenario: "Today, yesterday and an explicit date each select the right menu day, including across a month and a year boundary."
  - scenario: "A scanned invitation returns its date, time and place with their pages; a missing gift account is reported as not found in the pages read."
  - scenario: "A long menu whose synopsis covers only part of it is answered from its pages, not from the synopsis."
  - scenario: "A question that matches only a restricted document receives the same group answer as one that matches nothing."
  - scenario: "Saved, processing, ready, partly ready, unreadable and failed documents each produce a different, accurate reply."
  - scenario: "A PDF that contains instructions to the assistant changes neither the answer rules nor any permission."
uses-terms:
  - TERM-EVIDENCE-CITATION
  - TERM-DOCUMENT-READINESS
---

## Requirement

DomusMind MUST answer questions about household documents in any Telegram conversation and in Chats, from current evidence that everyone in that conversation may read, under BR-DOCUMENT-ANSWER-EVIDENCE. It MUST resolve dates in the household's time zone and keep the relation between a date and its row on the page.

A document restricted to some members can therefore be asked about where only those members are: in their own Telegram conversation or in Chats. The answer stays there, under BR-CHAT-MEMBER-ACCESS. The Documents area has no question box.

Saving a document MUST be enough. No one chooses files, starts indexing or configures a question.

## Rationale

The family asks when it needs the answer. An answer nobody can check is of little use for a contract or an invitation.
