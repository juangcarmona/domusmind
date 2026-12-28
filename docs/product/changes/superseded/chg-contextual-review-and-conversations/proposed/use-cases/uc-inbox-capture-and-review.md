---
id: UC-INBOX-CAPTURE-AND-REVIEW
type: use-case
title: Review retained household notes and proposals
status: active
primary-actor: ACT-HOUSEHOLD-MEMBER
supporting-actors: []
bounded-context: BC-INBOX
governed-by:
  - BR-INBOX-REVIEW-AND-EXECUTION
uses-terms:
  - TERM-INBOX-ITEM
  - TERM-INBOX-PROPOSAL
---

## Goal

Read stored household notes, proposal decisions and their results through an authenticated archive link.

## Trigger

A member opens an existing link to the notes archive.

## Preconditions

The member is authenticated and retains access to the household and record.

## Main Flow

1. Open the archived note and read its original text.
2. Review the stored proposal, recorded decision and any unresolved details.

## Alternative Flows

Routine Telegram requests use the in-chat action flow. The archive offers no new note capture or approval. Retained API operations and prior decisions keep their original authorization and lifecycle rules.

## Failure Conditions

An inaccessible record cannot be disclosed. A pending archived proposal does not execute from this view.

## Postconditions

Reading the record leaves the note, proposal, result and audit unchanged.
