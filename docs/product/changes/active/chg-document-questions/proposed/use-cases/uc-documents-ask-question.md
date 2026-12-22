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

Ask across the readable, indexed household library and open the exact pages supporting a short answer. A member can also ask about one PDF.

## Trigger

An authenticated member asks from a PDF or the Documents library. If separately enabled, a linked member makes an explicit document request to the household bot in a verified group.

## Preconditions

Local processing must be permitted. Eligible current revisions must have searchable text and be readable by the member. For Telegram, the verified group must already have the document question capability enabled, and evidence must come from revisions actually shared with its current audience.

## Main Flow

1. In web, the member sees which sources can be consulted and how local processing works. Submitting the question while signed in authorizes one attempt. In Telegram, the member explicitly invokes the capability already enabled for the group.
2. DomusMind searches the eligible library, narrowing to a selected document if the member chose one.
3. DomusMind shows a brief answer if the evidence supports it. Each factual statement points to its supporting page and revision.
4. The member follows a citation and DomusMind checks access again before opening the original.

## Alternative Flows

- If the question is underspecified or sources conflict, ask the member to identify the relevant document or detail.
- If the evidence does not establish an answer, explain what is missing and offer available authorized passages.
- If the member can read an image-only PDF, explain why content questions are unavailable and offer the original.
- If local composition is unavailable, report it and offer search results separately when authorized retrieval succeeds. If retrieval is unavailable, give the member a route back to Documents.

## Failure Conditions

If permission, roster, revision or consent changes before delivery, DomusMind suppresses stale evidence and any answer based on it. If the member cannot access a document, the response avoids revealing its existence or metadata. Unverifiable citations cannot accompany an answer.

## Postconditions

The member can verify the response against a readable current revision. The question and answer leave household records unchanged.
