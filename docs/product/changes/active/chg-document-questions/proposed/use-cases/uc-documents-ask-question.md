---
id: UC-DOCUMENTS-ASK-QUESTION
type: use-case
title: Ask a question about a household document
status: draft
primary-actor: ACT-HOUSEHOLD-MEMBER
supporting-actors: []
governed-by: []
uses-terms: []
---

## Goal

Get a short answer to a question about a household document and open the exact supporting page.

## Trigger

An authenticated member asks from a PDF or the Documents library. If separately enabled, a linked member makes an explicit document request to the household bot in a verified group.

## Preconditions

The current PDF has searchable text. The question and supporting passages are within the current reader's permissions. Group delivery additionally requires permission to share the revision with every current recipient and the current processing consent.

## Main Flow

1. The member asks a question about the selected document or their readable library.
2. DomusMind finds relevant passages in current, authorized revisions.
3. DomusMind shows a brief answer if the evidence supports it. Each factual statement points to its supporting page and revision.
4. The member follows a citation and DomusMind checks access again before opening the original.

## Alternative Flows

- If the question is underspecified or sources conflict, ask the member to identify the relevant document or detail.
- If the evidence does not establish an answer, explain what is missing and offer available authorized passages.
- If the member can read an image-only PDF, explain why content questions are unavailable and offer the original.
- If composition is unavailable, show current authorized passages when available. If retrieval is unavailable, give the member a route back to Documents.

## Failure Conditions

If permission, roster, revision or consent changes before delivery, DomusMind suppresses stale evidence and any answer based on it. If the member cannot access a document, the response avoids revealing its existence or metadata. Unverifiable citations cannot accompany an answer.

## Postconditions

The member can verify the response against a readable current revision. The question and answer leave household records unchanged.
