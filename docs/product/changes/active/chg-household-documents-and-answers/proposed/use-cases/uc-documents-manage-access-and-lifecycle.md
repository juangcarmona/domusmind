---
id: UC-DOCUMENTS-MANAGE-ACCESS-AND-LIFECYCLE
type: use-case
title: Change document access, version or lifecycle deliberately
status: draft
primary-actor: ACT-HOUSEHOLD-MEMBER
bounded-context: BC-HOUSEHOLD-DOCUMENTS
governed-by:
  - BR-DOCUMENT-ACCESS-INTERSECTION
  - BR-DOCUMENT-REPLACEMENT-PRESERVES-HISTORY
  - BR-DOCUMENT-EXPIRY-DOES-NOT-CREATE-WORK
uses-terms:
  - TERM-DOCUMENT
  - TERM-DOCUMENT-VERSION
  - TERM-DOCUMENT-ACCESS-POLICY
---

## Goal

Keep documents current and let an existing family administrator control family sharing, revocation and deletion.

## Trigger

An administrator changes readers, replaces a family PDF or deletes an unwanted document.

## Preconditions

The actor is an active Adult manager of this household for family documents; legacy private documents retain their existing owner policy. No new household role is introduced.

## Main Flow

1. The actor chooses whole-family sharing, an explicit restricted reader set, replacement or deletion.
2. The system revalidates identity/role and the expected document version. Reader selection distinguishes the acting administrator from the uploader.
3. A restriction immediately removes future disclosure and is retained for recovery. A positive grant is not authoritative until committed; current database authorization always remains necessary.
4. Replacement preserves immutable bytes internally and automatically queues the current family revision for indexing; old citations do not silently open different bytes.
5. Delete immediately removes the document from application discovery, originals, contextual links and future agent evidence. The system durably retries permanent index retirement and original-file cleanup.

## Alternative Flows

A repeated deletion or an uncertain original-upload retry cannot resurrect the document. An unavailable search service leaves retirement pending while the application continues denying access. The user keeps their own separate copy if needed.

## Failure Conditions

Inactive/unauthorized actor, invalid readers or a conflicting version prevents mutation. Recovery must retain/replay newer deletion and restriction records before opening reads.

## Postconditions

Sharing and future answers reflect current authority. Documents have no archive or user restoration workflow. Physical backup expiry is operational policy, not a prerequisite for deleting a document from the application.
