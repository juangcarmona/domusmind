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

Ask across current authorized family evidence in Telegram and inspect the exact supporting pages.

## Trigger

A linked member explicitly addresses Herd or replies to an eligible document conversation.

## Preconditions

The family audience and document-question policy are current. DomusMind determines eligible revisions and the household civil date.

## Main Flow

1. Resolve the question, target and date or clarify in the same chat.
2. Distinguish processing readiness from retrieval with no match.
3. Retrieve current eligible evidence and compose through admitted Herd work.
4. Return a grounded answer with authenticated revision/page citations after a fresh audience/access check.

## Alternative Flows

Explain pending, failed, partial or unreadable processing. Clarify conflicting variants or documents. State missing facts rather than guessing.

## Failure Conditions

Revision replacement, restriction, deletion or audience change suppresses stale answers and citations. Dependency failure preserves original-file access.

## Postconditions

The member can verify each supported fact against a currently readable original. Asking does not change domain data or document permissions.
