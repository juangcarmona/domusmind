---
id: UC-INBOX-CAPTURE-AND-REVIEW
type: use-case
title: "Read retained household notes and proposals"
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

Read an earlier household note, its proposals, the decision recorded for each one and its result.

## Trigger

A member opens the notes archive from Settings or an existing link.

## Preconditions

The member is authenticated and belongs to the household.

## Main Flow

1. The member opens an archived note and reads its original text.
2. They see each proposal, its recorded state and, when it was applied, a link to the resulting record.

## Alternative Flows

- A proposal that was never decided is shown as pending and cannot be approved. The member makes the change in its own area or asks in the family group.

## Failure Conditions

- A person without household access cannot read the archive.
- A linked record that was deleted or is now private is reported as unavailable, without its details.

## Postconditions

Reading the archive changes no note, proposal, decision or household record.
