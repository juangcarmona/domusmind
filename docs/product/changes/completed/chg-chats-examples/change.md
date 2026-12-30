---
id: CHG-CHATS-EXAMPLES
type: product-change
title: Complete the examples of Chats
status: applied
base-revision: '6a40f66e'
operations:
  add:
    - SB-CHAT-CONTINUE-CONVERSATION
    - SB-CHAT-MODEL-IN-USE
  modify: []
  remove: []
---

## Problem

The private conversations of Chats have two examples. Returning to one, and knowing which model answers, have none.

## Intended Product Outcome

Each has an example with a test.

## Rationale

Examples replace the scenarios of the Chats spec, which described another product.

## Affected Product Areas

Chats and Settings.

## Open Questions

None.

## Product Acceptance

- Each example is cited by a test.

## Out of Scope

Deleting a conversation, which is not built and has its own issue.
