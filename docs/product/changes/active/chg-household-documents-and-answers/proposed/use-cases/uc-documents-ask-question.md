---
id: UC-DOCUMENTS-ASK-QUESTION
type: use-case
title: "Ask a question about household documents"
status: draft
primary-actor: ACT-HOUSEHOLD-MEMBER
supporting-actors:
  - ACT-TELEGRAM-BOT
bounded-context: BC-HOUSEHOLD-DOCUMENTS
governed-by:
  - BR-DOCUMENT-ANSWER-EVIDENCE
  - BR-DOCUMENT-ACCESS-INTERSECTION
  - BR-TELEGRAM-CLOSED-AUDIENCE
  - BR-CHAT-MEMBER-ACCESS
uses-terms:
  - TERM-DOCUMENT
  - TERM-EVIDENCE-CITATION
  - TERM-DOCUMENT-READINESS
---

## Goal

Get a fact from the household's paperwork without searching for the file, and check it on the page.

## Trigger

A linked member mentions the bot in the family group with a question, or a member asks the agents in a private conversation in Chats.

## Preconditions

In the group, the audience is verified and a manager has allowed document answers there. In Chats, the member may read the document.

## Main Flow

1. The member asks in their own words, for example "¿qué comen el martes?".
2. The product resolves the day in the household's time zone and finds the documents that may contribute.
3. It answers with the facts and the page that supports each one.
4. The member opens the page from the citation.

## Alternative Flows

- Two documents could answer: the product asks which one, or shows both with their dates.
- Some pages are not covered: the answer says so and names them.
- The question has several parts and only some have evidence: the answer separates them.

## Failure Conditions

- The document is still being processed, could not be read, failed to process, or the service is unavailable: the product says which, and the original can still be opened.
- Nothing matches: the product says it found nothing in the pages it can read.
- The document changed, was restricted or deleted, or the audience changed before delivery: no answer is sent.
- The matching document is restricted: the group is not told that it exists.

## Postconditions

The member can verify every stated fact. Asking changed no document, permission or household record.
