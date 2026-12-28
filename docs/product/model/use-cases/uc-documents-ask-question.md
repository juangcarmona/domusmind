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
  - BR-DOCUMENT-WHO-MAY-ASK
  - BR-TELEGRAM-CLOSED-AUDIENCE
  - BR-CHAT-MEMBER-ACCESS
uses-terms:
  - TERM-DOCUMENT
  - TERM-EVIDENCE-CITATION
  - TERM-DOCUMENT-READINESS
---

## Goal

Get a fact from the paperwork without looking for the file, and be able to check it.

## Trigger

A linked member asks in one of the household's Telegram conversations or in Chats.

## Preconditions

The file is in a known folder, and everybody in the conversation can open it.

## Main Flow

1. The member asks in their own words, for example what the children eat on Tuesday.
2. DomusMind resolves the day in the household's time zone and searches only documents that everybody there can open.
3. It answers with the facts and the page of each one.
4. The member opens the file through DomusMind from the citation.

## Alternative Flows

- Two documents could answer: it asks which one, or gives both with their dates.
- Part of a document could not be read: the answer says which part.
- Only some parts of the question have evidence: the answer separates them.

## Failure Conditions

- The document is still being read, could not be read, or the service is unavailable: the answer says which. The file can still be opened.
- Nothing matches: it says that it found nothing in what it can read.
- The file changed, was deleted or stopped being shared before the answer was sent: no answer is sent.

## Postconditions

The member can check every fact. Asking changed no file, permission or household record.
